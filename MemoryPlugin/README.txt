【插件结构】
MemoryPlugin.sln
├ MemoryPlugin.Core          实体/枚举/接口
├ MemoryPlugin.Storage       IRedis/IMysql/IVector + 实现
│   ├ Redis/RedisStorage.cs
│   ├ Mysql/MysqlStorage.cs
│   └ Vector/ChromaVectorStorage.cs
├ MemoryPlugin.Implement     四大记忆+五大引擎+MemoryPlugin主类+MemoryMaintainerJob
├ MemoryPlugin.ReflectEngine ReflectionEngine、ILLMClient、MockLLM
└ MemoryPlugin.Demo 入口程序

【第三方依赖包】
<PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="8.0.0" />
<PackageReference Include="Microsoft.Extensions.Http" Version="8.0.0" />
<PackageReference Include="StackExchange.Redis" Version="2.7.23" />
<PackageReference Include="ChromaDB.Client" Version="1.0.0" />
<PackageReference Include="NewLife.XCode" />

【DI注入示例】
//绑定全局配置
var config = context.Configuration;
services.Configure<MemoryConfig>(config.GetSection("MemoryConfig"));

#region 1.存储层注入
//Redis
var redisConn = config["ConnectionStrings:RedisConn"]!;
services.AddSingleton<IRedisStorage>(_ => new RedisStorage(redis));

//Mysql(NewLifeDAL)
var mysqlConnName = "memory_mysql";
services.AddSingleton<IMysqlStorage>(_ => new MysqlStorage(mysqlConnName));

//Chroma向量库 + HttpClient工厂
services.AddHttpClient();
var chromaUrl = config["ConnectionStrings:ChromaUrl"]!;
services.AddSingleton<IVectorStorage>(sp =>
{
var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
return new ChromaVectorStorage(chromaUrl, http);
});
#endregion

#region 2.记忆分层实现注入
services.AddSingleton<ISensoryMemory, SensoryMemoryImpl>();
services.AddSingleton<IWorkingMemory, WorkingMemoryRedis>();
services.AddSingleton<ILongTermBizMemory, LongTermBizMemoryImpl>();
services.AddSingleton<IReflectionMemory, ReflectionMemoryImpl>();
#endregion

#region 3.五大中枢引擎
services.AddSingleton<IMemoryEncoder, MemoryEncoderImpl>();
services.AddSingleton<IMemoryRetriever, MemoryRetrieverImpl>();
services.AddSingleton<IMemoryMerger, MemoryMergerImpl>(sp =>
{
    var opt = sp.GetRequiredService<IOptions<MemoryConfig>>();
    var mysql = sp.GetRequiredService<IMysqlStorage>();
    return new MemoryMerger(opt, mysql);
});
services.AddSingleton<IMemoryWriter, MemoryWriterImpl>();
#endregion

#region 4.反思引擎 + MockLLM
services.AddSingleton<ILLMClient, MockLLMClient>();
services.AddSingleton<IReflectionEngine, ReflectionEngine>();
#endregion

#region Rerank注册
services.AddSingleton<IRerank, MockRerankImpl>();

//模型路由（二选一）：
//  1) 本地离线兜底：直接注册 LocalEmbeddingClient / MockLlmClient
//  2) 真实模型开关：配置 MemoryConfig.UseRealLlm / UseRealEmbedding 并填 Endpoint/Model/ApiKey，
//     用 LlmRouter / EmbeddingRouter 包装，未配置或调用异常自动回退本地（装配示例见 MemoryPlugin.Demo/Program.cs）
services.AddSingleton<IEmbeddingClient, LocalEmbeddingClient>();

//Encoder注入（llm + mysql + embedding）
services.AddSingleton<IMemoryEncoder, MemoryEncoderImpl>(sp=>
{
    var llm=sp.GetRequiredService<ILLMClient>();
    var mysql=sp.GetRequiredService<IMysqlStorage>();
    var embedding=sp.GetRequiredService<IEmbeddingClient>();
    return new MemoryEncoderImpl(llm,mysql,embedding);
});
#endregion

#region 5.后台定时遗忘任务（BackgroundService自动启动）
services.AddHostedService<MemoryMaintainerJob>();
services.AddSingleton<IMemoryMaintainer, MemoryMaintainerJob>();
#endregion

#region 6.顶层插件入口
services.AddSingleton<IMemoryPlugin, MemoryPlugin>();
#endregion

#region 7.梦境反思
services.AddHostedService<MemoryMaintainerJob>();
services.AddSingleton<IMemoryMaintainer, MemoryMaintainerJob>();
#endregion

#region 8.程序记忆(SOP)
services.AddSingleton<IProcedureMemory, ProcedureMemoryImpl>();
// 对外API：await plugin.SaveProcedureAsync(userId, "野外机械狗巡检标准流程", "1.划定分段测绘区域；2.逐段采集地形…", "机械狗_巡检");
// GetMergeContextAsync 会按 query 召回匹配 SOP，以【标准操作流程·名】system 块注入上下文。
#endregion

//=======================Demo业务测试=======================
var plugin = host.Services.GetRequiredService<IMemoryPlugin>();
string userId = "user_001";
string session1 = "sess_001";
string taskId = "task_dog_001";

Console.WriteLine("=====1、多轮对话写入=====");
await plugin.AddMessageAsync(userId, session1, "user", "上次机械狗野外巡检因为地形误判导致翻车，需要优化巡检方案", taskId);
await plugin.AddMessageAsync(userId, session1, "assistant", "建议把巡检区域拆分为三段，分段测绘地形数据，降低误判概率", taskId);

Console.WriteLine("=====2、任务结束手动触发反思(自动生成复盘并入库+自动合并同类反思)=====");
var reflectData = await plugin.TriggerReflectionAsync(userId, session1, taskId, Core.Enums.ReflectTriggerType.TaskFinish);
Console.WriteLine($"生成复盘优化方案：{reflect.OptimizePlan}");

Console.WriteLine("=====3、新开会话，自动召回历史反思经验+长期记忆=====");
string session2 = "sess_002";
var mergeCtx = await plugin.GetMergeContextAsync(userId, session2, "新的野外机械狗巡检规划");
foreach (var msg in mergeCtx)
{
    Console.WriteLine($"{msg.Role}:{msg.Content}");
}

Console.WriteLine("=====测试完成，后台定时任务已常驻运行=====");
await host.WaitForShutdownAsync();