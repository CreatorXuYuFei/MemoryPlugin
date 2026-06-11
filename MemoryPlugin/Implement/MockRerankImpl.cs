using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.Implement
{
    public class MockRerankImpl : IRerank
    {
        public async Task<(List<LongTermBizMemory> biz, List<ReflectionMemory> reflect)> RerankAsync(string query,
            List<LongTermBizMemory> bizList, List<ReflectionMemory> reflectList, int bizTop, int refTop)
        {
            await Task.Delay(10);
            //模拟：关键词命中靠前，按标签/摘要相似度简易打分
            var bizSort = bizList.OrderByDescending(x =>
                (x.Summary.Contains(query) ? 10 : 0) + x.Meta.Score).Take(bizTop).ToList();

            var refSort = reflectList.OrderByDescending(x =>
                (x.ContextSummary.Contains(query) ? 10 : 0) + x.Meta.Score).Take(refTop).ToList();
            return (bizSort, refSort);
        }
    }
}
