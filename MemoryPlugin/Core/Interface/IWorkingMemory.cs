using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>2.工作记忆（Redis会话上下文）</summary>
    public interface IWorkingMemory
    {
        Task AppendMsgAsync(string userId, string sessionId, ChatMessage msg);
        Task<List<ChatMessage>> GetAllMsgAsync(string userId, string sessionId);
        /// <summary>上下文裁剪（滑动窗口+摘要）</summary>
        Task TrimContextAsync(string userId, string sessionId, int maxKeepRound);
        Task ClearAsync(string userId, string sessionId);
    }
}
