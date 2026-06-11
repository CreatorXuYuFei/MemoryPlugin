using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;
using NewLife.Model;

namespace MemoryPlugin.Implement
{
    /// <summary>独立后台定时任务：遗忘、归档、批量反思合并</summary>
    public class MemoryMaintainerJob(IMysqlStorage mysql, IReflectionMemory refMem, IOptions<MemoryConfig> opt, ILLMClient llm, IMemoryWriter writer) : BackgroundService, IMemoryMaintainer
    {
        private readonly IMysqlStorage _mysql = mysql;
        private readonly IReflectionMemory _refMem = refMem;
        private readonly MemoryConfig _opt = opt.Value;
        private readonly ILLMClient _llm = llm;
        private readonly IMemoryWriter _writer = writer;
        private static readonly string[] separator = ["\r\n", "\n"];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunForgetJobAsync();
                    await MergeDuplicateMemoryAsync();
                    Console.WriteLine($"[定时维护]已执行遗忘+合并 {DateTime.Now:HH:mm:ss}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"维护任务异常:{ex.Message}");
                }
                //配置间隔休眠
                await Task.Delay(TimeSpan.FromMinutes(_opt.MaintainJobIntervalMin), stoppingToken);
            }
        }

        /// <summary>遗忘：低分+长期未访问冷记忆标记归档</summary>
        public async Task RunForgetJobAsync()
        {
            var coldDate = DateTime.Now.AddDays(-_opt.ForgetColdDay);
            //1.分数低于阈值 或 长期未访问 → 归档
            await _mysql.ArchiveLowScoreOrColdData(_opt.ForgetMinScore, coldDate);
        }

        /// <summary>批量相似记忆合并（常规+反思）</summary>
        public async Task MergeDuplicateMemoryAsync()
        {
            //批量反思合并
            await _mysql.BatchMergeSameReflection();
            //常规业务记忆合并
            await _mysql.BatchMergeBizMemory();
        }

        #region 全局梦境反思核心逻辑
        /// <summary>每日全局梦境：汇总当日数据，提炼通用全局经验</summary>
        private async Task RunDreamReflectAsync(DateTime day)
        {
            // 1. 拉取今日全量有效记忆
            var todayBiz = await _mysql.GetDayBizAsync(day);
            var todayRef = await _mysql.GetDayRefAsync(day);

            if (todayBiz.Count == 0 && todayRef.Count == 0)
                return;

            // 2. 按用户分组，逐一生成全局反思
            var userGroups = todayBiz.GroupBy(m => m.Meta.UserId);
            foreach (var group in userGroups)
            {
                string userId = group.Key;
                // 拼接当日所有内容
                var allContent = string.Join("\n【当日内容】", group.Select(x => x.Summary));
                var refContent = string.Join("\n【历史反思】", todayRef.Where(r => r.Meta.UserId == userId).Select(r => r.ContextSummary));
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
                if (reflectData == null) continue;

                // 5. 构造全局元记忆（IsGlobal=1 全用户共享）
                var meta = new MemoryMeta
                {
                    UserId = userId,
                    SessionId = "GLOBAL_DREAM",
                    TaskId = "DREAM_TASK",
                    Category = MemoryCategory.Reflection,
                    Score = 9, // 全局经验高分优先召回
                    VisitCount = 0,
                    EventTime = DateTime.Now,
                    StoreTime = DateTime.Now,
                    LastVisitTime = DateTime.Now,
                    Status = MemoryMetaStatus.Valid,
                    Tags = reflectData.Tags,
                    IsGlobal = 1, // 全局共享标记
                    VectorIndexId = null
                };

                reflectData.Meta = meta;
                reflectData.MetaId = 0;
                reflectData.UserId = userId;
                reflectData.SessionId = "GLOBAL_DREAM";
                reflectData.TaskId = "DREAM_TASK";
                reflectData.TriggerType = ReflectTriggerType.CronGlobal;
                reflectData.ReuseStatus = ReflectionReuseStatus.UnUsed;

                // 6. 落地全局反思
                await _writer.AutoPersistAsync(userId, "GLOBAL_DREAM", "", "DREAM_TASK", true, reflectData);
            }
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
