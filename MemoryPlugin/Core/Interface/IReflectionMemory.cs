using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>4.独立反思记忆</summary>
    public interface IReflectionMemory
    {
        Task SaveAsync(MemoryMeta meta, ReflectionMemory reflectData);
        Task<List<ReflectionMemory>> SearchAsync(string userId, string query, int topK);
        Task UpdateReuseStatus(long refId, ReflectionReuseStatus status);
    }
}
