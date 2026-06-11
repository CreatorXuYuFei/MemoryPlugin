using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>记忆写入分发</summary>
    public interface IMemoryWriter
    {
        /// <summary>异步判定是否需要落地长期记忆，落地常规/反思</summary>
        Task AutoPersistAsync(string userId, string sessionId, string rawContent, string? taskId, bool isReflect = false, ReflectionMemory? reflectData = null);
    }
}
