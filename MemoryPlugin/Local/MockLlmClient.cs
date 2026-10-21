using System.Text;
using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 本地规则型 LLM 客户端（替代真实大模型，零网络依赖）。
    /// 按 prompt 意图返回确定性、可被现有解析逻辑消费的文本，用于离线实测；
    /// 生产环境替换为真实 OpenAI/Azure/本地模型实现即可。
    /// </summary>
    public class MockLlmClient : ILLMClient
    {
        public Task<string> ChatAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return Task.FromResult("");

            // 1. 摘要
            if (prompt.Contains("精简摘要"))
            {
                var body = After(prompt, "：");
                return Task.FromResult(Trim(body, 80));
            }

            // 2. 实体 JSON 数组抽取
            if (prompt.Contains("提取实体") && !prompt.Contains("三元组"))
            {
                return Task.FromResult("[]");
            }

            // 3. 实体关系三元组抽取（主体,关系,客体 每行一条）
            if (prompt.Contains("三元组") || prompt.Contains("主体,关系,客体"))
            {
                // 本地规则版不强行造三元组，返回空，避免噪声入库
                return Task.FromResult("");
            }

            // 4. 冲突关键词检测
            if (prompt.Contains("冲突关键词") || prompt.Contains("对比旧知识"))
            {
                return Task.FromResult("");
            }

            // 5. 任务复盘反思（ReflectionEngine）
            if (prompt.Contains("历史上下文") && prompt.Contains("成功经验"))
            {
                var body = After(prompt, "【历史上下文】");
                var sb = new StringBuilder();
                sb.AppendLine("1.本次目标：完成当前任务并沉淀可复用经验");
                sb.AppendLine("2.成功经验：按步骤推进并记录关键决策，提高了任务完成稳定性");
                sb.AppendLine("3.问题原因：" + Trim(body, 60) + "（本地规则归纳，待真实模型优化）");
                sb.AppendLine("4.优化方案：下次先梳理目标与约束，分步执行并及时记录避坑点");
                sb.AppendLine("5.场景标签(逗号分隔)：通用复盘,任务优化");
                return Task.FromResult(sb.ToString());
            }

            // 6. 全局梦境复盘（MaintainerJob）
            if (prompt.Contains("通用成功经验") || prompt.Contains("统一优化方案"))
            {
                var sb = new StringBuilder();
                sb.AppendLine("1.本次总结目标：汇总当日交互，提炼跨用户通用经验");
                sb.AppendLine("2.通用成功经验：先明确目标再执行，沉淀标准步骤可显著降低重复试错");
                sb.AppendLine("3.共性问题：信息分散在多轮对话中，缺少统一复盘导致经验难以复用");
                sb.AppendLine("4.统一优化方案：建立定期复盘习惯，把高频问题固化为标准操作流程");
                sb.AppendLine("5.场景标签(逗号分隔)：全局经验,通用流程");
                return Task.FromResult(sb.ToString());
            }

            return Task.FromResult(Trim(prompt, 80));
        }

        private static string After(string src, string sep)
        {
            int i = src.IndexOf(sep, StringComparison.Ordinal);
            return i >= 0 ? src[(i + sep.Length)..] : src;
        }

        private static string Trim(string s, int max)
        {
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length <= max ? s : s[..max] + "…";
        }
    }
}
