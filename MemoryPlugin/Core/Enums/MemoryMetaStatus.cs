namespace MemoryPlugin.Core.Enums
{
    /// <summary>记忆状态（元记忆）</summary>
    public enum MemoryMetaStatus
    {
        Valid,      // 有效
        Invalid,    // 失效(纠错废弃)
        Archive,    // 归档冷数据
        Delete      // 待删除
    }

}
