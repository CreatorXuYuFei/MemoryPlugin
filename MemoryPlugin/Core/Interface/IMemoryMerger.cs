using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>记忆融合：按优先级拼装上下文</summary>
    public interface IMemoryMerger
    {
        /// <summary>优先级：工作记忆>反思>长期普通记忆</summary>
        List<ChatMessage> Merge(
            List<ChatMessage> workingCtx,
            List<LongTermBizMemory> bizMem,
            List<ReflectionMemory> reflectMem,
            int maxTokenLimit);
    }
}
