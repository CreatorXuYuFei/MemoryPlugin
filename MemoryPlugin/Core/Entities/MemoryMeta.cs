using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Entities
{
    /// <summary>全局元记忆：所有记忆统一附属元数据</summary>
    public class MemoryMeta
    {
        public long Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string? TaskId { get; set; }
        public MemoryCategory Category { get; set; }
        /// <summary>重要性 0~10</summary>
        public int Score { get; set; }
        /// <summary>累计访问次数</summary>
        public int VisitCount { get; set; }
        public DateTime CreateTime { get; set; } = DateTime.Now;
        public DateTime LastVisitTime { get; set; } = DateTime.Now;
        /// <summary>事件真实发生时间（用户交互/任务发生时间）</summary>
        public DateTime EventTime { get; set; } = DateTime.Now;
        /// <summary>记忆入库落库时间（固定不可改）</summary>
        public DateTime StoreTime { get; set; } = DateTime.Now;
        public MemoryMetaStatus Status { get; set; } = MemoryMetaStatus.Valid;
        /// <summary>自定义标签逗号分隔</summary>
        public string Tags { get; set; } = string.Empty;
        /// <summary>向量库索引ID</summary>
        public string? VectorIndexId { get; set; }
        /// <summary>全用户可共享</summary>
        public int IsGlobal { get; set; }
    }
}
