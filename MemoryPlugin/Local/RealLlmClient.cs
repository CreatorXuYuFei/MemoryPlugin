using System.Net.Http.Json;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using Microsoft.Extensions.Options;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 真实大模型客户端骨架（OpenAI兼容 /v1/chat/completions）。
    /// 仅在 UseRealLlm=true 且 Endpoint/Model 配置齐全时由路由调用；失败由路由回退本地规则Mock。
    /// </summary>
    public class RealLlmClient : ILLMClient
    {
        private readonly HttpClient _http;
        private readonly string _endpoint;
        private readonly string _model;
        private readonly string? _apiKey;

        public RealLlmClient(HttpClient http, IOptions<MemoryConfig> opt)
        {
            var c = opt.Value;
            _http = http;
            _endpoint = c.LlmEndpoint!.TrimEnd('/');
            _model = c.LlmModel!;
            _apiKey = c.LlmApiKey;
        }

        public async Task<string> ChatAsync(string prompt)
        {
            var payload = new
            {
                model = _model,
                messages = new[] { new { role = "user", content = prompt } },
                temperature = 0.3
            };
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_endpoint}/chat/completions")
            {
                Content = JsonContent.Create(payload)
            };
            if (!string.IsNullOrWhiteSpace(_apiKey))
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {_apiKey}");

            var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            var doc = await resp.Content.ReadFromJsonAsync<ChatResponse>();
            return doc?.Choices?.FirstOrDefault()?.Message?.Content ?? "";
        }

        private class ChatResponse
        {
            public List<Choice> Choices { get; set; } = new();
            public class Choice { public Msg Message { get; set; } = new(); }
            public class Msg { public string Content { get; set; } = ""; }
        }
    }

    /// <summary>LLM 路由：开关+配置齐全走真实，否则/异常回退本地规则 Mock。</summary>
    public class LlmRouter : ILLMClient
    {
        private readonly ILLMClient _mock;
        private readonly ILLMClient? _real;
        private readonly bool _useReal;

        public LlmRouter(MockLlmClient mock, RealLlmClient? real, IOptions<MemoryConfig> opt)
        {
            _mock = mock;
            _real = real;
            _useReal = opt.Value.UseRealLlm
                       && !string.IsNullOrWhiteSpace(opt.Value.LlmEndpoint)
                       && !string.IsNullOrWhiteSpace(opt.Value.LlmModel);
        }

        public async Task<string> ChatAsync(string prompt)
        {
            if (_useReal && _real != null)
            {
                try { return await _real.ChatAsync(prompt); }
                catch { /* 回退本地Mock */ }
            }
            return await _mock.ChatAsync(prompt);
        }
    }
}
