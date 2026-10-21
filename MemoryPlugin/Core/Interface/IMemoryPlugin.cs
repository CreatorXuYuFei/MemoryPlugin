using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>对外统一记忆插件接口（Agent接入层）</summary>
    public interface IMemoryPlugin
    {
        /// <summary>新增一轮对话/交互</summary>
        Task AddMessageAsync(string userId, string sessionId, string role, string content, string? taskId = null);

        /// <summary>获取拼接完成的上下文：工作记忆+召回长期+反思经验+程序SOP</summary>
        Task<List<ChatMessage>> GetMergeContextAsync(string userId, string sessionId, string query);

        /// <summary>清空会话记忆</summary>
        Task ClearSessionAsync(string userId, string sessionId);

        /// <summary>手动触发反思</summary>
        Task<ReflectionMemory> TriggerReflectionAsync(string userId, string sessionId, string? taskId, ReflectTriggerType type);

        /// <summary>检索相关反思经验</summary>
        Task<List<ReflectionMemory>> SearchReflectionAsync(string query, string userId, int topK = 3);

        /// <summary>保存一条标准化操作流程（程序记忆/SOP），后续按场景标签召回</summary>
        Task<ProcedureMemory> SaveProcedureAsync(string userId, string procName, string stepContent, string sceneTag);
    }
}
