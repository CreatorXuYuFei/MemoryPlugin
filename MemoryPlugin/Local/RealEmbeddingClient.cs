using System.Net.Http.Json;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using Microsoft.Extensions.Options;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 真实嵌入客户端骨架（OpenAI兼容 /v1/embeddings）。
    /// 仅在 UseRealEmbedding=true 且 Endpoint/Model 配置齐全时由路由调用；
    /// 网络/解析失败由路由回退本地向量。生产环境可在此完善重试与批量。
    /// </summary>
    public class RealEmbeddingClient : IEmbeddingClient
    {
        private readonly HttpClient _http;
        private readonly string _endpoint;
        private readonly string _model;
        private readonly string? _apiKey;

        public RealEmbeddingClient(HttpClient http, IOptions<MemoryConfig> opt)
        {
            var c = opt.Value;
            _http = http;
            _endpoint = c.EmbeddingEndpoint!.TrimEnd('/');
            _model = c.EmbeddingModel!;
            _apiKey = c.EmbeddingApiKey;
        }

        public float[] Encode(string text)
        {
            // OpenAI 兼容请求体
            var payload = new { model = _model, input = text };
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_endpoint}/embeddings")
            {
                Content = JsonContent.Create(payload)
            };
            if (!string.IsNullOrWhiteSpace(_apiKey))
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {_apiKey}");

            // 骨架：同步等待（接口为同步签名）；生产建议将 IEmbeddingClient 改为异步
            var resp = _http.SendAsync(req).GetAwaiter().GetResult();
            resp.EnsureSuccessStatusCode();
            var doc = resp.Content.ReadFromJsonAsync<EmbeddingResponse>().GetAwaiter().GetResult();
            return doc?.Data?.FirstOrDefault()?.Embedding ?? LocalEmbedding.Encode(text);
        }

        private class EmbeddingResponse
        {
            public List<Item> Data { get; set; } = new();
            public class Item { public float[] Embedding { get; set; } = System.Array.Empty<float>(); }
        }
    }

    /// <summary>嵌入路由：开关+配置齐全走真实，否则/异常回退本地确定性向量。</summary>
    public class EmbeddingRouter : IEmbeddingClient
    {
        private readonly IEmbeddingClient _local;
        private readonly IEmbeddingClient? _real;
        private readonly bool _useReal;

        public EmbeddingRouter(LocalEmbeddingClient local, RealEmbeddingClient? real, IOptions<MemoryConfig> opt)
        {
            _local = local;
            _real = real;
            _useReal = opt.Value.UseRealEmbedding
                       && !string.IsNullOrWhiteSpace(opt.Value.EmbeddingEndpoint)
                       && !string.IsNullOrWhiteSpace(opt.Value.EmbeddingModel);
        }

        public float[] Encode(string text)
        {
            if (_useReal && _real != null)
            {
                try { return _real.Encode(text); }
                catch { /* 回退本地 */ }
            }
            return _local.Encode(text);
        }
    }
}
