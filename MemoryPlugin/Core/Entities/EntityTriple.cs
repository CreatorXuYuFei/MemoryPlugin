using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MemoryPlugin.Core.Entities
{
    ///实体三元组：A-关系-B  机械狗-搭载-锂电池
    public class EntityTriple
    {
        public long Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Head { get; set; } = string.Empty;
        public string Relation { get; set; } = string.Empty;
        public string Tail { get; set; } = string.Empty;
        public DateTime CreateTime { get; set; } = DateTime.Now;
    }
}
