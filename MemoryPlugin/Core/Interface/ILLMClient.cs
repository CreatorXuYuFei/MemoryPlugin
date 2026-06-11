namespace MemoryPlugin.Core.Interface
{
    //LLM抽象层，后续自由切换模型
    public interface ILLMClient
    {
        Task<string> ChatAsync(string prompt);
    }
}
