using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Entities
{
    /// <summary>【核心】独立反思记忆实体</summary>
    public class ReflectionMemory
    {
        public long RefId { get; set; }
        public long MetaId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string? TaskId { get; set; }
        public ReflectTriggerType TriggerType { get; set; }
        /// <summary>复盘上下文摘要</summary>
        public string ContextSummary { get; set; } = string.Empty;
        /// <summary>成功经验</summary>
        public string SuccessExp { get; set; } = string.Empty;
        /// <summary>问题原因</summary>
        public string ProblemReason { get; set; } = string.Empty;
        /// <summary>优化方案</summary>
        public string OptimizePlan { get; set; } = string.Empty;
        public string Tags { get; set; } = string.Empty;
        public ReflectionReuseStatus ReuseStatus { get; set; } = ReflectionReuseStatus.UnUsed;
        public DateTime UpdateTime { get; set; } = DateTime.Now;

        /// <summary>【新增导航：关联元记忆】</summary>
        public MemoryMeta Meta { get; set; } = null!;
    }
}
