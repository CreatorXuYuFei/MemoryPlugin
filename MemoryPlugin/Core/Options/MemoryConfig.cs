namespace MemoryPlugin.Core.Options
{
    /// <summary>全局记忆配置，appsettings.json注入，控制向量/纯SQL模式与真实模型开关</summary>
    public class MemoryConfig
    {
        /// <summary>true=向量库+MySQL双存储；false=纯MySQL无向量（轻量化部署）</summary>
        public bool IsEnableVectorStorage { get; set; } = true;

        /// <summary>工作记忆最大保留对话轮次（滑动窗口）</summary>
        public int WorkingMaxKeepRound { get; set; } = 12;

        /// <summary>常规记忆召回TOP</summary>
        public int BizRetrieveTopK { get; set; } = 5;

        /// <summary>反思经验召回TOP</summary>
        public int ReflectRetrieveTopK { get; set; } = 3;

        /// <summary>记忆遗忘：超过N天未访问判定冷数据</summary>
        public int ForgetColdDay { get; set; } = 90;

        /// <summary>低于该分数自动淘汰 0~10</summary>
        public int ForgetMinScore { get; set; } = 3;

        /// <summary>后台维护任务执行周期(分钟)</summary>
        public int MaintainJobIntervalMin { get; set; } = 1440;

        /// <summary>上下文最大Token(简易字符替代)</summary>
        public int MaxContextCharLimit { get; set; } = 8000;

        /// <summary>凌晨3点自动全量复盘</summary>
        public int DreamRunHour { get; set; } = 3;

        // ===================== 真实模型接入开关（未配置自动回退本地Mock） =====================

        /// <summary>是否启用真实大模型（OpenAI兼容 /v1/chat/completions）；false=本地规则Mock兜底</summary>
        public bool UseRealLlm { get; set; } = false;

        /// <summary>LLM 兼容接口地址，如 http://localhost:11434/v1 或 https://api.openai.com/v1</summary>
        public string? LlmEndpoint { get; set; }

        /// <summary>对话模型名，如 qwen2.5、gpt-4o-mini</summary>
        public string? LlmModel { get; set; }

        /// <summary>LLM API Key（本地部署可留空）</summary>
        public string? LlmApiKey { get; set; }

        /// <summary>是否启用真实嵌入模型（OpenAI兼容 /v1/embeddings）；false=本地确定性向量兜底</summary>
        public bool UseRealEmbedding { get; set; } = false;

        /// <summary>嵌入接口地址</summary>
        public string? EmbeddingEndpoint { get; set; }

        /// <summary>嵌入模型名，如 bge-m3、text-embedding-3-small</summary>
        public string? EmbeddingModel { get; set; }

        /// <summary>嵌入 API Key</summary>
        public string? EmbeddingApiKey { get; set; }
    }
}
