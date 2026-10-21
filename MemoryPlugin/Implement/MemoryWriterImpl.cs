using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;

namespace MemoryPlugin.Implement
{
    public class MemoryWriterImpl : IMemoryWriter
    {
        private readonly ILongTermBizMemory _longBizMem;
        private readonly IReflectionMemory _reflectMem;
        private readonly IMemoryEncoder _encoder;
        private readonly MemoryConfig _config;
        private static readonly string[] keywords = ["注意", "故障", "错误", "优化", "计划", "方案"];

        public MemoryWriterImpl(
            ILongTermBizMemory longBizMem,
            IReflectionMemory reflectMem,
            IMemoryEncoder encoder,
            IOptions<MemoryConfig> config)
        {
            _longBizMem = longBizMem;
            _reflectMem = reflectMem;
            _encoder = encoder;
            _config = config.Value;
        }

        /// <summary>
        /// 自动持久化入口：
        /// isReflect=false：普通对话 → 常规长期业务记忆
        /// isReflect=true：反思内容 → 独立反思记忆
        /// </summary>
        public async Task AutoPersistAsync(string userId, string sessionId, string rawContent, string? taskId, bool isReflect = false, ReflectionMemory? reflectData = null)
        {
            //分支1：当前是【反思记忆落地】
            if (isReflect && reflectData != null)
            {
                //1.构造元记忆；若调用方已透传 Meta（如全局梦境 IsGlobal=1）则直接复用，避免覆盖全局标记
                var meta = reflectData.Meta;
                if (meta == null)
                {
                    meta = new MemoryMeta
                    {
                        UserId = userId,
                        SessionId = sessionId,
                        TaskId = taskId,
                        Category = MemoryCategory.Reflection,
                        EventTime = DateTime.Now,
                        StoreTime = DateTime.Now,
                        CreateTime = DateTime.Now,
                        LastVisitTime = DateTime.Now,
                        Status = MemoryMetaStatus.Valid,
                        Tags = reflectData.Tags,
                        Score = _encoder.CalcScore(reflectData.ContextSummary)
                    };
                    reflectData.Meta = meta;
                }
                await _reflectMem.SaveAsync(meta, reflectData);

                // 反思内容抽取实体三元组
                await _encoder.ExtractEntityTripleAsync(reflectData.ContextSummary, userId);
                return;
            }

            //分支2：普通对话内容，先做入库过滤：太短内容不落地长期，减少无效存储
            string content = rawContent.Trim();
            //过滤规则：字符<20 且不含关键信息，跳过持久化
            if (content.Length < 20 && !Core.Extension.StringExtensions.Contains(content, keywords))
                return;

            // ===== 原有冲突检测 =====
            await _encoder.CheckConflictAsync(content, userId);

            // 普通文本抽取实体三元组并自动入库 =====
            await _encoder.ExtractEntityTripleAsync(content, userId);

            //1.内容编码（摘要、切块、实体、向量）
            var encodeResult = await _encoder.EncodeAsync(content);
            //2.生成元数据+自动打分
            int score = _encoder.CalcScore(content);
            var metaItem = new MemoryMeta
            {
                UserId = userId,
                SessionId = sessionId,
                TaskId = taskId,
                Category = MemoryCategory.LongTermBiz,
                Score = score,
                VisitCount = 1,
                EventTime = DateTime.Now, //交互发生时间
                StoreTime = DateTime.Now, //落库时间，入库固定
                CreateTime = DateTime.Now,
                LastVisitTime = DateTime.Now,
                Status = MemoryMetaStatus.Valid,
                Tags = AutoGenTag(content) //简易自动标签
            };

            //3.组装常规长期记忆实体
            var bizMem = new LongTermBizMemory
            {
                SubType = LongTermSubType.Episode, //默认对话为情景记忆
                SourceRawText = content,
                Summary = encodeResult.summary,
                ChunkContent = encodeResult.chunk,
                EntityJson = encodeResult.entityJson,
                Meta = metaItem
            };

            //4.写入长期记忆
            await _longBizMem.SaveAsync(metaItem, bizMem);
        }

        /// <summary>简易自动生成标签，可后续扩展NLP打标</summary>
        private static string AutoGenTag(string text)
        {
            List<string> tagList = new();
            if (text.Contains("机械狗") || text.Contains("巡检")) tagList.Add("机械狗_巡检");
            if (text.Contains("故障") || text.Contains("翻车") || text.Contains("异常")) tagList.Add("故障复盘");
            if (text.Contains("方案") || text.Contains("优化")) tagList.Add("优化方案");
            return string.Join(",", tagList);
        }
    }
}
