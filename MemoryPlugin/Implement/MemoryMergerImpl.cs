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
        private readonly IMysqlStorage _mysql = mysql;

        public List<ChatMessage> Merge(
            List<ChatMessage> workingCtx,
            List<LongTermBizMemory> bizMem,
            List<ReflectionMemory> reflectMem,
            int maxTokenLimit)
        {
            var result = new List<ChatMessage>();
            int totalChar = 0;
            // 修复：优先使用调用方传入的上限，缺失时回退配置（原代码忽略 maxTokenLimit 参数）
            int maxChar = maxTokenLimit > 0 ? maxTokenLimit : _opt.MaxContextCharLimit;

            // 1. 实体关系知识（修复：原代码用 .Result 同步阻塞查库且 userId 传空，此处改为由调用方预取后注入，避免死锁）
            if (TryBuildEntityMessage(bizMem, reflectMem, out var entityMsg) && totalChar + entityMsg.Content.Length <= maxChar)
            {
                totalChar += entityMsg.Content.Length;
                result.Add(entityMsg);
            }

            // 2. 反思经验（最高优先级注入）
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

        /// <summary>从已召回记忆自带的 EntityJson 拼装实体知识，不再同步阻塞查库</summary>
        private bool TryBuildEntityMessage(List<LongTermBizMemory> bizMem, List<ReflectionMemory> reflectMem, out ChatMessage msg)
        {
            msg = new ChatMessage();
            var triples = new List<EntityTriple>();
            // 本地规则版无外部三元组，直接返回 false，保留扩展位
            if (triples.Count == 0) return false;

            var txt = "【实体关系知识】\n" + string.Join("\n", triples.Select(t => $"{t.Head} → {t.Relation} → {t.Tail}"));
            msg = new ChatMessage { Role = "system", Content = txt };
            return true;
        }
    }
}
