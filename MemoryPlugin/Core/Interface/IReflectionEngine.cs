using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Interface
{
    public interface IReflectionEngine
    {
        /// <summary>拉取会话全量上下文+调用LLM生成结构化反思</summary>
        Task<ReflectionMemory> BuildReflectionAsync(string userId, string sessionId, string? taskId, ReflectTriggerType triggerType);
    }
}
