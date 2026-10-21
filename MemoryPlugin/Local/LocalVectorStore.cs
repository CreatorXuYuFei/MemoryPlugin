using System.Text.Json;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 本地内存向量库（零依赖）：确定性向量 + 余弦相似度。
    /// 关键修复：以 payload 中的 MetaId 作为向量主键，检索直接返回 MetaId，
    /// 不再把向量库自身 ID 当作 memory_meta.id，修复主键断链。
    /// </summary>
    public class LocalVectorStore : IVectorStorage
    {
        private readonly object _lock = new();
        private readonly Dictionary<string, (float[] Vec, string Payload)> _store = new();

        public Task<string> InsertVectorAsync(float[] vec, string payloadJson)
        {
            // 从 payload 解析 MetaId 作为稳定主键
            string metaId = ExtractMetaId(payloadJson);
            lock (_lock)
            {
                _store[metaId] = (vec, payloadJson);
            }
            return Task.FromResult(metaId);
        }

        public Task<List<string>> SearchVectorAsync(float[] queryVec, int topK)
        {
            var scored = new List<(string MetaId, double Score)>();
            lock (_lock)
            {
                foreach (var kv in _store)
                {
                    double s = LocalEmbedding.Cosine(queryVec, kv.Value.Vec);
                    scored.Add((kv.Key, s));
                }
            }

            var result = scored
                .OrderByDescending(x => x.Score)
                .Take(topK)
                .Select(x => x.MetaId)
                .ToList();
            return Task.FromResult(result);
        }

        private static string ExtractMetaId(string payloadJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(payloadJson);
                if (doc.RootElement.TryGetProperty("MetaId", out var v))
                {
                    if (v.ValueKind == JsonValueKind.Number) return v.GetInt64().ToString();
                    return v.GetString() ?? Guid.NewGuid().ToString("N");
                }
            }
            catch { /* 忽略，退回随机ID */ }
            return Guid.NewGuid().ToString("N");
        }
    }
}
