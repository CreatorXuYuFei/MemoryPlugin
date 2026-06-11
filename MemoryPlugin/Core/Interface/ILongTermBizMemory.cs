using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>3.常规长期记忆</summary>
    public interface ILongTermBizMemory
    {
        Task SaveAsync(MemoryMeta meta, LongTermBizMemory data);
        Task<List<LongTermBizMemory>> SearchAsync(string userId, string query, int topK);
        Task MarkInvalidAsync(long metaId);
    }
}
