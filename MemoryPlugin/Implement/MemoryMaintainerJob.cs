using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    /// <summary>
    /// 记忆维护：遗忘归档、相似合并、全局梦境复盘。
    /// 不绑定 BackgroundService（避免主项目强依赖 Hosting 包）；
    /// 需要常驻后台时，宿主可用 HostedService 包装本类并周期调用 RunForgetJobAsync/MergeDuplicateMemoryAsync。
    /// </summary>
    public class MemoryMaintainerJob(IMysqlStorage mysql, IReflectionMemory refMem, IOptions<MemoryConfig> opt, ILLMClient llm, IMemoryWriter writer) : IMemoryMaintainer
    {
        private readonly IMysqlStorage _mysql = mysql;
        private readonly IReflectionMemory _refMem = refMem;
        private readonly MemoryConfig _opt = opt.Value;
        private readonly ILLMClient _llm = llm;
        private readonly IMemoryWriter _writer = writer;
        private static readonly string[] separator = ["\r\n", "\n"];
        private DateTime _lastDreamDate = DateTime.MinValue;

        /// <summary>遗忘：低分+长期未访问冷记忆标记归档</summary>
        public async Task RunForgetJobAsync()
        {
            var coldDate = DateTime.Now.AddDays(-_opt.ForgetColdDay);
            await _mysql.ArchiveLowScoreOrColdData(_opt.ForgetMinScore, coldDate);
        }

        /// <summary>批量相似记忆合并（常规+反思）</summary>
        public async Task MergeDuplicateMemoryAsync()
        {
            await _mysql.BatchMergeSameReflection();
            await _mysql.BatchMergeBizMemory();
        }

        /// <summary>供宿主/Demo 手动触发当日全局梦境复盘（不等凌晨调度）</summary>
        public Task RunDreamNowAsync(DateTime? day = null)
        {
            _lastDreamDate = DateTime.Today;
            return RunDreamReflectAsync(day ?? DateTime.Today);
        }

        /// <summary>到达配置小时且今天未跑过，由宿主周期调用时判断是否执行梦境</summary>
        public async Task TickAsync()
        {
            await RunForgetJobAsync();
            await MergeDuplicateMemoryAsync();
            if (DateTime.Now.Hour == _opt.DreamRunHour && _lastDreamDate.Date != DateTime.Today)
            {
                await RunDreamReflectAsync(DateTime.Today);
                _lastDreamDate = DateTime.Today;
            }
        }

        #region 全局梦境反思核心逻辑
        /// <summary>每日全局梦境：汇总当日全量数据，提炼一条跨用户通用全局经验（IsGlobal=1）</summary>
        private async Task RunDreamReflectAsync(DateTime day)
        {
            // 1. 拉取今日全量有效记忆
            var todayBiz = await _mysql.GetDayBizAsync(day);
            var todayRef = await _mysql.GetDayRefAsync(day);

            if (todayBiz.Count == 0 && todayRef.Count == 0)
            {
                Console.WriteLine("[梦境]当日无有效记忆，跳过复盘");
                return;
            }

            // 2. 汇总当日全部内容（全局共享，不再按用户拆分）
            var allContent = string.Join("\n【当日内容】", todayBiz.Select(x => x.Summary));
            var refContent = string.Join("\n【历史反思】", todayRef.Select(r => r.ContextSummary));
            var totalText = $"{allContent}\n{refContent}";

            // 3. LLM 提炼全局通用经验
            string dreamPrompt = $"""
            请根据以下全天交互与复盘内容，提炼**通用优化经验、标准流程、避坑要点**，
            严格按照格式输出：
            1.本次总结目标：
            2.通用成功经验：
            3.共性问题：
            4.统一优化方案：
            5.场景标签(逗号分隔)：

            原始内容：
            {totalText}
            """;
            var llmResult = await _llm.ChatAsync(dreamPrompt);

            // 4. 解析LLM结果，生成全局反思记忆
            var reflectData = ParseDreamResult(llmResult);
            if (reflectData == null) return;

            // 5. 构造全局元记忆（IsGlobal=1 全用户共享，UserId 统一 GLOBAL，避免按真实用户查不到）
            var meta = new MemoryMeta
            {
                UserId = "GLOBAL",
                SessionId = "GLOBAL_DREAM",
                TaskId = "DREAM_TASK",
                Category = MemoryCategory.Reflection,
                Score = 9,
                VisitCount = 0,
                EventTime = DateTime.Now,
                StoreTime = DateTime.Now,
                LastVisitTime = DateTime.Now,
                Status = MemoryMetaStatus.Valid,
                Tags = reflectData.Tags,
                IsGlobal = 1
            };

            reflectData.Meta = meta;
            reflectData.UserId = "GLOBAL";
            reflectData.SessionId = "GLOBAL_DREAM";
            reflectData.TaskId = "DREAM_TASK";
            reflectData.TriggerType = ReflectTriggerType.CronGlobal;
            reflectData.ReuseStatus = ReflectionReuseStatus.UnUsed;

            // 6. 落地全局反思（meta 透传，保留 IsGlobal=1）
            await _writer.AutoPersistAsync("GLOBAL", "GLOBAL_DREAM", "", "DREAM_TASK", true, reflectData);
            Console.WriteLine("[梦境]已生成全局共享复盘经验");
        }

        /// <summary>解析梦境LLM返回文本 → 反射实体</summary>
        private ReflectionMemory? ParseDreamResult(string llmText)
        {
            if (string.IsNullOrWhiteSpace(llmText)) return null;
            var lines = llmText.Split(separator, StringSplitOptions.RemoveEmptyEntries);

            var reflect = new ReflectionMemory();
            foreach (var line in lines)
            {
                if (line.StartsWith("1.本次总结目标："))
                    reflect.ContextSummary = line.Replace("1.本次总结目标：", "").Trim();
                else if (line.StartsWith("2.通用成功经验："))
                    reflect.SuccessExp = line.Replace("2.通用成功经验：", "").Trim();
                else if (line.StartsWith("3.共性问题："))
                    reflect.ProblemReason = line.Replace("3.共性问题：", "").Trim();
                else if (line.StartsWith("4.统一优化方案："))
                    reflect.OptimizePlan = line.Replace("4.统一优化方案：", "").Trim();
                else if (line.StartsWith("5.场景标签(逗号分隔)："))
                    reflect.Tags = line.Replace("5.场景标签(逗号分隔)：", "").Trim();
            }
            return reflect;
        }
        #endregion
    }
}
