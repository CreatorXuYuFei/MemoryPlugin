namespace MemoryPlugin.Core.Entities
{
    /// <summary>会话消息模型（工作记忆存储）</summary>
    public class ChatMessage
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime Time { get; set; } = DateTime.Now;
    }
}
