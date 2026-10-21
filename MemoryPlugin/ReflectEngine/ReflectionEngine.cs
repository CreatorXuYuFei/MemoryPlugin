using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.ReflectEngine
{
    public class ReflectionEngine : IReflectionEngine
    {
        private readonly IWorkingMemory _working;
        private readonly IMemoryEncoder _encoder;
        // LLM客户端抽象，对接Qwen/OpenAI等
        private readonly ILLMClient _llm;

        public ReflectionEngine(IWorkingMemory working, IMemoryEncoder encoder, ILLMClient llm)
        {
            _working = working;
            _encoder = encoder;
            _llm = llm;
        }

        public async Task<ReflectionMemory> BuildReflectionAsync(string userId, string sessionId, string? taskId, ReflectTriggerType triggerType)
        {
            //1.拉取本轮全量会话
            var msgs = await _working.GetAllMsgAsync(userId, sessionId);
            var rawCtx = string.Join("\n", msgs.Select(x => $"{x.Role}:{x.Content}"));
            //2.组装反思Prompt
            string prompt = @$"
                           【历史上下文】
                           {rawCtx}
                           请按格式输出：
                           1.本次目标：
                           2.成功经验：
                           3.问题原因：
                           4.优化方案：
                           5.场景标签(逗号分隔)：
                            ";
            //3.调用LLM
            var llmResp = await _llm.ChatAsync(prompt);
            //4.解析结构化字段（修复：去掉 .Result 同步阻塞，改为 await）
            var splitArr = llmResp.Split("\n");
            var encodeRes = await _encoder.EncodeAsync(rawCtx);
            var summary = encodeRes.summary;
            var reflect = new ReflectionMemory
            {
                UserId = userId,
                SessionId = sessionId,
                TaskId = taskId,
                TriggerType = triggerType,
                ContextSummary = summary,
                SuccessExp = GetByPrefix(splitArr, "2.成功经验："),
                ProblemReason = GetByPrefix(splitArr, "3.问题原因："),
                OptimizePlan = GetByPrefix(splitArr, "4.优化方案："),
                Tags = GetByPrefix(splitArr, "5.场景标签(逗号分隔)："),
                ReuseStatus = ReflectionReuseStatus.UnUsed
            };
            return reflect;
        }

        private string GetByPrefix(string[] arr, string prefix)
        {
            var line = arr.FirstOrDefault(x => x.StartsWith(prefix)) ?? "";
            return line.Replace(prefix, "").Trim();
        }
    }

}
