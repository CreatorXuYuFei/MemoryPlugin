using ChromaDB.Client;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class ChromaVectorStorage : IVectorStorage
    {
        private readonly ChromaClient _chromaClient;
        private readonly ChromaCollectionClient _collectionClient;
        private const string CollName = "memory_vector_coll";

        public ChromaVectorStorage(string baseUrl = "http://localhost:8000/api/v1/", HttpClient? httpClient = null)
        {
            var cfg = new ChromaConfigurationOptions(baseUrl);
            httpClient ??= new HttpClient();
            _chromaClient = new ChromaClient(cfg, httpClient);
            // 获取或创建集合
            var coll = _chromaClient.GetOrCreateCollection(CollName).Result;
            _collectionClient = new ChromaCollectionClient(coll, cfg, httpClient);
        }

        /// <summary>存入单条向量，返回向量ID</summary>
        public async Task<string> InsertVectorAsync(float[] vec, string payloadJson)
        {
            string vecId = Guid.NewGuid().ToString("N");
            // 组装元数据
            var meta = new Dictionary<string, object>()
            {
                ["payload"] = payloadJson
            };
            // float[] → ReadOnlyMemory<float>
            var memVec = new ReadOnlyMemory<float>(vec);

            await _collectionClient.Add(
                ids: [vecId],
                embeddings: [memVec],
                metadatas: [meta]
            );
            return vecId;
        }

        /// <summary>向量检索，返回匹配id列表</summary>
        public async Task<List<string>> SearchVectorAsync(float[] queryVec, int topK)
        {
            var memQuery = new ReadOnlyMemory<float>(queryVec);
            // 【关键修复】去掉ChromaQueryInclude.Ids，该枚举不存在，Query天然自带ID返回
            var resultList = await _collectionClient.Query(
                queryEmbeddings: memQuery ,
                nResults: topK
            );

            if (resultList == null || resultList.Count == 0)
                return [];

            return resultList.Select(p => p.Id).ToList();
        }
    }
}
