namespace MemoryPlugin.Core.Interface
{
    /// <summary>
    /// 嵌入向量抽象：默认用本地确定性向量，可切换为真实嵌入模型（OpenAI兼容 /v1/embeddings）。
    /// </summary>
    public interface IEmbeddingClient
    {
        /// <summary>文本转向量；实现需自行归一化或保证可直接用于余弦/点积</summary>
        float[] Encode(string text);
    }
}
