using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class MemoryMergerImpl(IOptions<MemoryConfig> opt, IMysqlStorage mysql) : IMemoryMerger
    {
        private readonly MemoryConfig _opt = opt.Value;
        private readonly IMysqlStorage _mysql = mysql; // 注入Mysql用于查实体

        public List<ChatMessage> Merge(
            List<ChatMessage> workingCtx,
            List<LongTermBizMemory> bizMem,
            List<ReflectionMemory> reflectMem,
            int maxTokenLimit)
        {
            var result = new List<ChatMessage>();
            int totalChar = 0;
            int maxChar = _opt.MaxContextCharLimit;

            // 1. 【新增：优先加载实体关系图谱知识】
            var allKeywords = new List<string>();
            allKeywords.AddRange(bizMem.SelectMany(x => x.Summary.Split(' ')));
            allKeywords.AddRange(reflectMem.SelectMany(x => x.ContextSummary.Split(' ')));
            var uniqueKeys = allKeywords.Distinct().Take(10).ToList();

            var allTriples = new List<EntityTriple>();
            foreach (var key in uniqueKeys)
            {
                var triples = _mysql.QueryTripleAsync("", key).Result;
                allTriples.AddRange(triples);
            }
            // 拼接实体知识
            if (allTriples.Count != 0)
            {
                var tripleTxt = "【实体关系知识】\n" +
                    string.Join("\n", allTriples.Select(t => $"{t.Head} → {t.Relation} → {t.Tail}"));
                var entityMsg = new ChatMessage { Role = "system", Content = tripleTxt };
                totalChar += entityMsg.Content.Length;
                if (totalChar <= maxChar)
                    result.Add(entityMsg);
            }

            // 2. 反思经验
            if (reflectMem.Count != 0)
            {
                var reflectTxt = string.Join("\n=====\n", reflectMem
                    .Select(x => $"【历史复盘经验】\n经验:{x.SuccessExp}\n避坑:{x.ProblemReason}\n优化:{x.OptimizePlan}"));

                var sysMsg = new ChatMessage { Role = "system", Content = reflectTxt };
                totalChar += sysMsg.Content.Length;
                if (totalChar <= maxChar) result.Add(sysMsg);
            }

            // 3. 当前会话工作上下文
            foreach (var msg in workingCtx)
            {
                totalChar += msg.Content.Length;
                if (totalChar > maxChar) break;
                result.Add(msg);
            }

            // 4. 普通长期记忆
            if (totalChar < maxChar && bizMem.Count != 0)
            {
                var bizTxt = string.Join("\n", bizMem.Select(x => $"【历史参考】{x.Summary}"));
                var bizMsg = new ChatMessage { Role = "system", Content = bizTxt };
                if (totalChar + bizMsg.Content.Length <= maxChar)
                    result.Add(bizMsg);
            }

            return result;
        }
    }
}
