using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class MemoryEncoderImpl(ILLMClient llm, IMysqlStorage mysql, IEmbeddingClient embedding) : IMemoryEncoder
    {
        private readonly ILLMClient _llm = llm;
        private readonly IMysqlStorage _mysql = mysql; //注入Mysql
        private readonly IEmbeddingClient _embedding = embedding;
        private static readonly char[] separator = [','];

        // 重要性打分关键词（修复：原代码把整串当一个关键词，永远命中不了）
        private static readonly string[] ScoreKeywords =
            ["注意", "必须", "一定要", "优化", "错误", "故障", "计划", "方案", "风险", "紧急"];

        /// <summary>清洗+切块+摘要+实体+向量化</summary>
        public async Task<(string summary, string chunk, string entityJson, float[] embedding)> EncodeAsync(string rawText)
        {
            //1.基础清洗
            var clean = rawText.Trim().Replace("\r", "").Replace("\n\n", "\n");

            //2.LLM生成摘要
            var sumPrompt = $"精简摘要(100字内)：{clean}";
            var summary = await _llm.ChatAsync(sumPrompt);

            //3.语义切块（超长截断）
            var chunk = clean.Length > 600 ? clean[..600] : clean;

            //4.实体抽取
            var entityPrompt = $"提取实体(人名/设备/地点，json数组输出)：{clean}";
            var entityJson = await _llm.ChatAsync(entityPrompt);

            //5.嵌入向量（经路由：可切换真实模型，默认本地确定性向量）
            float[] vec = _embedding.Encode(clean);

            return (summary, chunk, entityJson, vec);
        }

        /// <summary>记忆重要性打分0~10（修复：关键词逐个命中累加）</summary>
        public int CalcScore(string content)
        {
            int baseScore = 5;
            int hit = ScoreKeywords.Count(k => content.Contains(k, StringComparison.Ordinal));
            baseScore += System.Math.Min(hit, 3); // 每个命中+1，封顶+3
            if (content.Length > 300) baseScore += 1;
            if (content.Length < 20) baseScore -= 2;
            return Math.Clamp(baseScore, 0, 10);
        }

        /// <summary>冲突检测：发现冲突自动失效旧记忆（修复：反思分支原误遍历 oldBiz）</summary>
        public async Task<List<string>> CheckConflictAsync(string newText, string userId)
        {
            //1.提取新实体标签
            var entityPrompt = $"只输出冲突关键词/实体逗号分割：对比旧知识，新描述：{newText}，如果信息矛盾，输出冲突实体，无则空";
            var res = await _llm.ChatAsync(entityPrompt);
            var tags = res.Split(separator, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (tags.Count == 0) return [];

            //2.根据标签查原有有效记忆，批量失效
            foreach (var tag in tags)
            {
                var oldBiz = await _mysql.QueryBizByTag(userId, tag);
                foreach (var item in oldBiz.Where(x => x.Meta.Status == MemoryMetaStatus.Valid))
                {
                    await _mysql.MarkMetaInvalid(item.MetaId);
                }
                var oldRef = await _mysql.QueryReflectByTag(userId, tag);
                foreach (var item in oldRef.Where(x => x.Meta.Status == MemoryMetaStatus.Valid))
                {
                    await _mysql.MarkMetaInvalid(item.MetaId);
                }
            }
            return tags;
        }

        /// <summary>抽取实体三元组：主体,关系,客体 格式返回并入库</summary>
        public async Task<List<EntityTriple>> ExtractEntityTripleAsync(string text, string userId)
        {
            var prompt = $@"请从以下文本中提取实体关系三元组，严格按照「主体,关系,客体」每行一条格式输出，无内容则返回空：
                        文本：{text}
                        示例：
                        机械狗,搭载,锂电池
                        机械狗,用途,野外巡检";

            var llmResult = await _llm.ChatAsync(prompt);
            var result = new List<EntityTriple>();
            if (string.IsNullOrWhiteSpace(llmResult))
                return result;

            // 按行解析
            var lines = llmResult.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var parts = line.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3) continue;

                var triple = new EntityTriple
                {
                    UserId = userId,
                    Head = parts[0].Trim(),
                    Relation = parts[1].Trim(),
                    Tail = parts[2].Trim(),
                    CreateTime = DateTime.Now
                };
                result.Add(triple);
            }

            // 自动批量入库
            foreach (var t in result)
            {
                await _mysql.InsertTripleAsync(t);
            }

            return result;
        }
    }
}
