namespace MemoryPlugin.Core.Enums
{
    /// <summary>反思触发类型</summary>
    public enum ReflectTriggerType
    {
        Instant,    // 单轮即时反思
        TaskFinish, // 任务结束复盘
        Exception,  // 异常触发
        CronGlobal  // 后台定时全局复盘
    }
}
