namespace MemoryPlugin.Core.Interface
{
    /// <summary>后台维护：遗忘、合并、归档</summary>
    public interface IMemoryMaintainer
    {
        /// <summary>定时淘汰低分+过期冷记忆</summary>
        Task RunForgetJobAsync();
        /// <summary>相似记忆合并</summary>
        Task MergeDuplicateMemoryAsync();
    }
}
