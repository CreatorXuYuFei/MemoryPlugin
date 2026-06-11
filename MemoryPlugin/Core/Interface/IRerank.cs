using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    public interface IRerank
    {
        /// <summary>对召回结果重排，过滤低相关</summary>
        Task<(List<LongTermBizMemory> biz, List<ReflectionMemory> reflect)> RerankAsync(string query,
            List<LongTermBizMemory> bizList,
            List<ReflectionMemory> reflectList,
            int bizTop, int refTop);
    }
}
