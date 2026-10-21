using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using MemoryPlugin.Implement;
using MemoryPlugin.Local;
using MemoryPlugin.ReflectEngine;
using Microsoft.Extensions.Options;
using PluginImpl = MemoryPlugin.Implement;

// ============================================================
// MemoryPlugin 本地离线实测宿主：零 MySQL / Redis / Chroma / 外部LLM
// 数据全部存进程内存，结束后落盘到本地 JSON。
// ============================================================

// ---- 配置 ----
var config = new MemoryConfig
{
    IsEnableVectorStorage = true,
    WorkingMaxKeepRound = 12,
    BizRetrieveTopK = 5,
    ReflectRetrieveTopK = 3,
    ForgetColdDay = 90,
    ForgetMinScore = 3,
    MaintainJobIntervalMin = 1440,
    MaxContextCharLimit = 8000,
    DreamRunHour = 3,

    // ===== 真实模型开关：默认关闭，本地Mock/本地向量兜底 =====
    // 接入本地 Qwen/Ollama 时改为 true 并填地址即可，代码无需改动：
    // UseRealLlm = true, LlmEndpoint = "http://localhost:11434/v1", LlmModel = "qwen2.5",
    // UseRealEmbedding = true, EmbeddingEndpoint = "http://localhost:11434/v1", EmbeddingModel = "bge-m3"
    UseRealLlm = false,
    UseRealEmbedding = false
};
IOptions<MemoryConfig> opt = new Opt<MemoryConfig>(config);

Console.WriteLine("====== 模型路由状态（未配置真实模型时自动走本地兜底） ======");
Console.WriteLine($"  UseRealLlm={config.UseRealLlm} -> {(config.UseRealLlm && !string.IsNullOrWhiteSpace(config.LlmEndpoint) ? "真实LLM" : "本地规则Mock兜底")}");
Console.WriteLine($"  UseRealEmbedding={config.UseRealEmbedding} -> {(config.UseRealEmbedding && !string.IsNullOrWhiteSpace(config.EmbeddingEndpoint) ? "真实嵌入" : "本地确定性向量兜底")}");

// ---- 本地存储 / 基础设施（单例） ----
var store = new LocalStore();
var vector = new LocalVectorStore();
var redis = new LocalRedis();

// ---- 模型路由：默认本地Mock/本地向量兜底；UseReal* 且配置齐全才走真实模型 ----
// 生产接入：把 config.UseRealLlm/UseRealEmbedding 置 true 并填 Endpoint/Model/ApiKey 即可，无需改代码
var mockLlm = new MockLlmClient();
ILLMClient llm = new LlmRouter(mockLlm, null, opt);
var localEmb = new LocalEmbeddingClient();
IEmbeddingClient embedding = new EmbeddingRouter(localEmb, null, opt);

// ---- 组装记忆层 ----
ISensoryMemory sensory = new SensoryMemoryImpl();
IMemoryEncoder encoder = new MemoryEncoderImpl(llm, store, embedding);
IWorkingMemory working = new WorkingMemoryRedis(redis, encoder, opt);
ILongTermBizMemory longBiz = new LongTermBizMemoryImpl(store, vector, encoder, opt);
IReflectionMemory reflectMem = new ReflectionMemoryImpl(store, vector, encoder, opt);
IProcedureMemory procedure = new ProcedureMemoryImpl(store, vector, encoder, opt);
IRerank rerank = new MockRerankImpl();
IMemoryRetriever retriever = new MemoryRetrieverImpl(store, vector, encoder, opt, rerank);
IMemoryMerger merger = new MemoryMergerImpl(opt, store);
IMemoryWriter writer = new MemoryWriterImpl(longBiz, reflectMem, encoder, opt);
IReflectionEngine reflectEngine = new ReflectionEngine(working, encoder, llm);
IMemoryPlugin plugin = new PluginImpl.MemoryPlugin(sensory, working, longBiz, reflectMem, retriever, merger, writer, reflectEngine, procedure);

// 维护任务（手动触发梦境）
var maintainer = new MemoryMaintainerJob(store, reflectMem, opt, llm, writer);

int pass = 0, fail = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) { pass++; Console.WriteLine($"  [PASS] {name} {detail}"); }
    else { fail++; Console.WriteLine($"  [FAIL] {name} {detail}"); }
}

Console.WriteLine("====== 步骤1：user_001 写入两轮巡检对话 ======");
const string u1 = "user_001", s1 = "sess_001", task = "task_dog_001";
await plugin.AddMessageAsync(u1, s1, "user", "上次机械狗野外巡检因为地形误判导致翻车，属于故障，需要优化巡检方案，改为分段测绘地形", task);
await plugin.AddMessageAsync(u1, s1, "assistant", "建议把巡检区域拆分为三段，分段测绘地形数据，降低误判概率，形成标准优化方案", task);
await Task.Delay(300); // 等待异步落地

var st0 = store.Stats();
Console.WriteLine($"  入库统计 meta={st0.meta} biz={st0.biz} reflect={st0.reflect} proc={st0.proc} triples={st0.triples}");
Check("长期业务记忆已落地", st0.biz >= 1, $"biz={st0.biz}");

Console.WriteLine("\n====== 步骤1.5：保存机械狗巡检标准流程（程序记忆/SOP） ======");
var sop = await plugin.SaveProcedureAsync(u1, "野外机械狗巡检标准流程",
    "1.划定分段测绘区域；2.逐段采集地形数据；3.标记风险与翻车点；4.汇总生成巡检报告",
    "机械狗_巡检");
Check("程序记忆已保存", sop.ProcId > 0 || !string.IsNullOrWhiteSpace(sop.StepContent), $"proc={sop.ProcName}");
var st0b = store.Stats();
Check("程序记忆已入库", st0b.proc >= 1, $"proc={st0b.proc}");

Console.WriteLine("\n====== 步骤2：任务结束手动触发复盘反思 ======");
var reflect = await plugin.TriggerReflectionAsync(u1, s1, task, ReflectTriggerType.TaskFinish);
Check("反思-成功经验非空", !string.IsNullOrWhiteSpace(reflect.SuccessExp), $"[{reflect.SuccessExp}]");
Check("反思-优化方案非空", !string.IsNullOrWhiteSpace(reflect.OptimizePlan), $"[{reflect.OptimizePlan}]");
Check("反思-问题原因非空", !string.IsNullOrWhiteSpace(reflect.ProblemReason));
var st1 = store.Stats();
Check("反思记忆已入库", st1.reflect >= 1, $"reflect={st1.reflect}");

Console.WriteLine("\n====== 步骤3：新开会话 s2，召回历史反思+长期记忆 ======");
var ctx = await plugin.GetMergeContextAsync(u1, "sess_002", "新的野外机械狗巡检规划应该怎么安排");
Console.WriteLine("  --- 拼装后的上下文 ---");
foreach (var m in ctx) Console.WriteLine($"  [{m.Role}] {m.Content}");
string ctxText = string.Join("\n", ctx.Select(x => x.Content));
Check("上下文召回历史复盘经验", ctxText.Contains("复盘") || ctxText.Contains("经验") || ctxText.Contains("优化"));
Check("上下文召回标准操作流程(SOP)", ctxText.Contains("标准操作流程") && ctxText.Contains("分段测绘"),
    ctxText.Contains("标准操作流程") ? "" : "未召回SOP");

Console.WriteLine("\n====== 步骤4：手动触发全局梦境复盘（跨用户共享） ======");
await maintainer.RunDreamNowAsync(DateTime.Today);
await Task.Delay(200);
var st2 = store.Stats();
Console.WriteLine($"  梦境后统计 reflect={st2.reflect}");

// 直接校验全局反思 IsGlobal=1
var globalRefs = await store.SearchReflectBySql("GLOBAL", "经验", 10);
Check("生成 IsGlobal=1 全局经验", globalRefs.Count > 0 && globalRefs.Any(r => r.Meta.IsGlobal == 1),
    $"全局条数={globalRefs.Count}");

Console.WriteLine("\n====== 步骤5：新用户 user_002 零历史，验证跨用户召回全局经验 ======");
var ctx2 = await plugin.GetMergeContextAsync("user_002", "sess_new", "如何避免巡检重复试错、沉淀标准流程");
string ctx2Text = string.Join("\n", ctx2.Select(x => x.Content));
Console.WriteLine("  --- user_002 上下文 ---");
foreach (var m in ctx2) Console.WriteLine($"  [{m.Role}] {m.Content}");
Check("新用户召回全局共享经验", ctx2Text.Contains("通用") || ctx2Text.Contains("标准操作流程") || ctx2Text.Contains("跨用户") || ctx2Text.Contains("通用成功经验"));

Console.WriteLine("\n====== 步骤5.5：维护任务冒烟（遗忘归档 + 相似合并） ======");
await maintainer.RunForgetJobAsync();
await maintainer.MergeDuplicateMemoryAsync();
Check("维护任务(遗忘+合并)执行无异常", true);

Console.WriteLine("\n====== 步骤6：本地数据落盘 JSON ======");
var outDir = Path.Combine(AppContext.BaseDirectory, "local-data");
Directory.CreateDirectory(outDir);
var outFile = Path.Combine(outDir, "memory-snapshot.json");
await store.SaveToFileAsync(outFile);
Check("快照已落盘", File.Exists(outFile), outFile);

Console.WriteLine($"\n====== 结果：{pass} 通过 / {fail} 失败 ======");
Console.WriteLine($"数据文件：{outFile}");
if (fail > 0) Environment.ExitCode = 1;

// 最小 IOptions 包装（放在顶级语句之后）
sealed class Opt<T> : IOptions<T> where T : class, new()
{
    public Opt(T value) => Value = value;
    public T Value { get; }
}
