using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MemoryPlugin.Core.Entities
{
    /// <summary>程序记忆：工具步骤、自动化流程、任务执行模板（独立存储）</summary>
    public class ProcedureMemory
    {
        public long ProcId { get; set; }
        public long MetaId { get; set; }
        public MemoryMeta Meta { get; set; } = null!;

        /// <summary>任务流程名称</summary>
        public string ProcName { get; set; } = string.Empty;
        /// <summary>分步执行内容</summary>
        public string StepContent { get; set; } = string.Empty;
        /// <summary>适用场景标签</summary>
        public string SceneTag { get; set; } = string.Empty;
        /// <summary>调用次数</summary>
        public int UsedCount { get; set; }
    }
}
