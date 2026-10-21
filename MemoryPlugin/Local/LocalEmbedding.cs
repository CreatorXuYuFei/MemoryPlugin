using System.Text;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 本地确定性词哈希向量（零外部模型依赖）。
    /// 用字符 bigram / 英文单词做稳定哈希，累加词频后 L2 归一化，
    /// 替代随机向量，使关键词重叠度高的文本余弦相似度更高、结果可复现。
    /// 仅用于本地离线实测；生产环境应替换为真实 Embedding 模型。
    /// </summary>
    public static class LocalEmbedding
    {
        public const int Dim = 256;

        /// <summary>把文本转成归一化向量</summary>
        public static float[] Encode(string? text)
        {
            var vec = new double[Dim];
            if (string.IsNullOrWhiteSpace(text)) return ToFloat(vec);

            foreach (var token in Tokenize(text))
            {
                int h = Fnv1a(token);
                int idx = (int)((uint)h % Dim);
                // 第二个哈希位做正负号，缓解维度碰撞
                int sign = (Fnv1a(token + "#s") & 1) == 0 ? 1 : -1;
                vec[idx] += sign;
            }

            // L2 归一化
            double norm = 0;
            for (int i = 0; i < Dim; i++) norm += vec[i] * vec[i];
            norm = System.Math.Sqrt(norm);
            if (norm > 1e-9)
            {
                for (int i = 0; i < Dim; i++) vec[i] /= norm;
            }
            return ToFloat(vec);
        }

        /// <summary>余弦相似度（两边均已归一化，点积即余弦），范围约 [-1,1]</summary>
        public static double Cosine(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return 0;
            double dot = 0;
            for (int i = 0; i < a.Length; i++) dot += a[i] * b[i];
            return dot;
        }

        /// <summary>中英文混合切词：英文/数字成词，中文按相邻双字(bigram)并保留单字</summary>
        private static IEnumerable<string> Tokenize(string text)
        {
            // 英文/数字词
            var sb = new StringBuilder();
            foreach (char ch in text)
            {
                if (char.IsLetterOrDigit(ch) && ch < 128)
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
                else
                {
                    if (sb.Length > 0) { yield return sb.ToString(); sb.Clear(); }
                }
            }
            if (sb.Length > 0) yield return sb.ToString();

            // 中文单字 + 相邻双字
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (IsCjk(c))
                {
                    yield return "z" + c;
                    if (i + 1 < text.Length && IsCjk(text[i + 1]))
                        yield return "z" + c + text[i + 1];
                }
            }
        }

        private static bool IsCjk(char c) => c >= 0x4E00 && c <= 0x9FFF;

        private static int Fnv1a(string s)
        {
            uint h = 2166136261;
            foreach (char c in s)
            {
                h ^= c;
                h *= 16777619;
            }
            return (int)(h & 0x7fffffff);
        }

        private static float[] ToFloat(double[] vec)
        {
            var r = new float[vec.Length];
            for (int i = 0; i < vec.Length; i++) r[i] = (float)vec[i];
            return r;
        }
    }
}
