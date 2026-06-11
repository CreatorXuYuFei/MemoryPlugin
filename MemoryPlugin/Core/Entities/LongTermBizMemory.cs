using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Entities
{
    /// <summary>业务长期记忆</summary>
    public class LongTermBizMemory
    {
        public long Id { get; set; }
        public long MetaId { get; set; }
        public LongTermSubType SubType { get; set; }
        public string SourceRawText { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string ChunkContent { get; set; } = string.Empty;
        /// <summary>抽取实体JSON</summary>
        public string EntityJson { get; set; } = "[]";

        /// <summary>【新增导航：关联元记忆】</summary>
        public MemoryMeta Meta { get; set; } = null!;
    }
}
