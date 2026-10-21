using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.Local
{
    /// <summary>本地确定性嵌入兜底（零依赖），包装 LocalEmbedding。</summary>
    public class LocalEmbeddingClient : IEmbeddingClient
    {
        public float[] Encode(string text) => LocalEmbedding.Encode(text);
    }
}
