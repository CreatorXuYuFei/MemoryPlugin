using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>多路召回引擎：常规记忆+反思分开召回</summary>
    public interface IMemoryRetriever
    {
        /// <summary>多路召回：精确+语义+时间加权+反思经验</summary>
        Task<(List<LongTermBizMemory> bizList, List<ReflectionMemory> reflectList)> MultiRetrieveAsync(string userId, string query, int bizTopK = 5, int reflectTopK = 3);
    }
}
