namespace MemoryPlugin.Core.Interface
{
    /// <summary>1.瞬时感知记忆</summary>
    public interface ISensoryMemory
    {
        void Push(string rawInput);
        List<string> GetValidData();
        void Clear();
    }
}
