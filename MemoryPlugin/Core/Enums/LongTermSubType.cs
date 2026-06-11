namespace MemoryPlugin.Core.Enums
{
    /// <summary>长期记忆细分：情景/语义/程序</summary>
    public enum LongTermSubType
    {
        Episode,    // 情景记忆：历史事件对话
        Semantic,   // 语义记忆：知识、偏好、实体
        Procedure   // 程序记忆：流程、工具模板
    }
}
