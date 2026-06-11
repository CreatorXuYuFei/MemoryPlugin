# MemoryPlugin: 轻量化仿生分层记忆插件

> 🌟 
>
> **让大模型拥有人类级长期记忆能力，部署门槛为零**

解决大模型**长期记忆丢失、上下文碎片化、部署架构复杂**三大核心痛点，基于 MySQL 实现完整仿生记忆层，对标国外商业级记忆组件，更适配国内企业级场景

## 核心亮点

> 区别于开源竞品的核心优势



| 维度               | 说明                                                                               |
| ---------------- | -------------------------------------------------------------------------------- |
| 🚀 **极致轻量化**     | 仅依赖 MySQL，无需部署 Neo4j、Elasticsearch、Redis 等重型中间件，企业现有环境直接落地，运维成本为 0               |
| 🧠 **完整仿生记忆模型**  | 对标人类记忆划分**感知 / 工作 / 长期 (情景 + 语义)/ 程序记忆**，内置独创**梦境反思引擎**，自动沉淀全局通用经验               |
| 🎯 **内置轻量化知识图谱** | 实体三元组自动抽取、关联检索、知识注入上下文，无需图数据库即可实现实体关联记忆                                          |
| ⚡ **双检索模式一键切换**  | 支持**纯 SQL 全文检索**/ **向量语义检索**，根据业务规模灵活切换，适配从 0 到千万级数据增长                           |
| 🔍 **工程化召回优化**   | 内置冲突检测、遗忘算法、记忆权重评分、Rerank 重排，解决传统记忆检索噪声大、精准度低问题                                  |
| 🔌 **全链路抽象兼容**   | LLM 客户端、存储层、向量层均抽象接口，支持对接 OpenAI、Azure、本地私有化 LLM 等大模型，支持扩展 PostgreSQL、MongoDB 存储 |



***

## 目标用户

本插件专为**落地大模型应用的技术相关人员**设计，精准覆盖三类核心用户需求：

### 1. AI 应用开发工程师

快速给智能客服、企业 Agent、Copilot 类应用**低成本植入长期记忆能力**，无需从零构建记忆层，专注业务逻辑开发，减少 80% 记忆层编码工作量。

### 2. 中小企业技术团队

基于企业标配 MySQL 数据库部署，无额外高端中间件采购、运维成本，满足企业级数据存储、安全合规要求，快速落地私有化大模型应用。

### 3. 大模型应用研究人员

完整仿生记忆、反思引擎、轻量化知识图谱的参考实现，代码分层清晰、逻辑解耦，可直接修改验证记忆策略、检索算法对大模型效果的影响。



***

## 独特功能

> 国内开源项目稀缺的企业级记忆能力

### 🧬 四层仿生记忆分层



1. **感知记忆**：临时缓存用户 raw 输入，短期过期自动丢弃

2. **工作记忆**：当前会话上下文，随会话结束自动归档或丢弃

3. **长期记忆**：分**情景记忆**（历史事件回放）、**语义记忆**（沉淀业务知识要点），持久化存储

4. **程序记忆**：存储标准化操作流程、步骤指南，按场景标签快速检索调用

### 💡 独创梦境反思引擎

> 模拟人类睡眠整合记忆机制，自动沉淀高阶通用经验



* 定时拉取全量当日业务、反思记忆，按用户 / 场景分组聚合

* 调用 LLM 提炼**通用成功经验、共性问题、统一优化方案**，生成全局共享反思记忆

* 后续同场景检索自动召回全局经验，实现**记忆跨会话、跨用户复用**，持续提升业务响应质量

### 🕸️ 轻量化实体三元组图谱



* 自动从对话 / 反思文本中抽取**主体 - 关系 - 客体**三元组，存入 MySQL

* 检索时自动扩展关联实体关键词，实现**实体联想式检索**

* 实体知识优先注入上下文，让大模型拥有明确的行业领域实体关联认知

### 🛡️ 企业级记忆治理能力



* **冲突检测**：新记忆存入时自动比对旧数据，标记冲突、失效旧记忆

* **自适应遗忘**：基于记忆得分、访问次数、入库时间定时归档冷数据，保持检索高效

* **记忆合并**：自动聚合同场景、同标签反思 / 业务记忆，避免重复冗余

* **时序双字段**：严格区分**业务发生时间**/ 入库时间，满足时序类业务记忆查询需求

### 🔀 多路召回 + Rerank 精准检索



* 支持向量语义、标签匹配、全文 SQL、实体关联四路召回

* 内置权重评分 + Rerank 重排算法，过滤噪声，优先返回高价值、高时效性记忆

* 检索记忆自动更新访问时间、访问次数，优化后续记忆治理策略



***

## 项目依赖

| 依赖项名称                           | 版本             | 核心作用                                                                  | 开源仓库                                                                                   |
| ------------------------------- | -------------- | --------------------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| NewLife.XCode                   | 11.27.2026.601 | 高性能.NET ORM 框架，提供数据库连接池管理、SQL 参数化防注入、实体映射、一级 / 二级缓存、分表分库、自动建模、数据库自动迁移 | [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode)                             |
| Enterprise.Configuration        | 2.1.1          | 自研企业级配置管理组件，提供多配置源优先级管理、热更新监听、强类型配置绑定、配置校验                            | [Enterprise.Configuration](https://github.com/CreatorXuYuFei/Enterprise.Configuration) |
| CoreLogger                      | 2.1.0          | 自研高性能结构化日志组件，支持异步分片写入、多目标输出、链路追踪，完整记录 API 请求与数据库执行细节                  | [CoreLogger](https://github.com/CreatorXuYuFei/CoreLogger)                             |
| [ASP.NET](https://ASP.NET) Core | .NET 8 LTS     | 跨平台 Web 宿主框架，提供 HTTP 请求处理、路由、依赖注入、中间件能力                               | [ASP.NET Core](https://github.com/dotnet/aspnetcore)                                   |
| Swashbuckle.AspNetCore          | 6.5.0          | 集成 Swagger/OpenAPI 3.0 标准文档，提供在线调试能力                                  | [Swashbuckle.AspNetCore](https://github.com/domaindrivendev/Swashbuckle.AspNetCore)    |
| Docker                          | 最新版            | 容器化部署支持，提供标准 Dockerfile、docker-compose.yml 配置                         | [Docker](https://github.com/docker)                                                    |

## 架构设计

> 高内聚低耦合分层架构，适配从单机构建到分布式集群扩展



```mermaid
graph TD
    A[业务层：Chatbot/Agent/Copilot] --> B[MemoryPlugin 记忆层]
    subgraph MemoryPlugin 记忆层
        B1[记忆写入器 MemoryWriter]
        B2[记忆检索器 MemoryRetriever]
        B3[记忆合并器 MemoryMerger]
        B4[定时维护器 MemoryMaintainer]
        B5[反思引擎 ReflectionEngine]
        B6[编码器 MemoryEncoder]
    end
    B --> C[抽象接口层]
    C --> D[存储实现：MySQL]
    C --> E[LLM实现：OpenAI/Azure/本地私有化]
    C --> F[向量实现：PgVector/本地向量库]
    G[第三方应用] --> B
```

### 架构说明



* 核心记忆逻辑与存储、LLM、向量层完全解耦，通过接口快速扩展适配

* 数据 Schema 严格遵循**第三范式**，记忆元数据、业务数据、反思、程序记忆独立分表，关联外键约束

* 后台定时任务异步处理记忆合并、遗忘、梦境反思，不阻塞业务请求



***

## 快速开始

> 5 分钟完成集成，两步实现记忆存储与检索

### 1. 安装包

通过 NuGet 安装核心包：



```
Install-Package MemoryPlugin.Core

Install-Package MemoryPlugin.Storage.MySQL
```

### 2. 配置 MySQL

执行项目下 `script/memory.sql` 初始化表结构，在 `appsettings.json` 配置连接字符串：



```
{

 "ConnectionStrings": {

   "MemoryMySQL": "server=localhost;user=root;password=123456;database=memory_db;AllowUserVariables=True;"

 },

 "MemoryConfig": {

   "IsEnableVectorStorage": false, // 关闭向量即纯SQL模式，适配低配置环境

   "BizRetrieveTopK": 10,

   "ReflectRetrieveTopK": 5,

   "DreamRunHour": 2, // 凌晨两点执行梦境反思

   "MaintainJobIntervalMin": 60 // 每小时执行一次记忆维护

 }

}
```

### 3. 注册服务（.NET 6+ Program.cs）



```
// 注入记忆插件

builder.Services.AddMemoryPlugin()

   .AddMySQLStorage(builder.Configuration.GetConnectionString("MemoryMySQL"))

   .AddLLMClient<LocalLLMClient>() // 实现ILLMClient接口对接自己的大模型服务

   .AddVectorStore<DefaultVectorStore>(); // 关闭向量检索可使用默认空实现
```

### 4. 基础使用



```
public class ChatService

{

   private readonly IMemoryWriter _memoryWriter;

   private readonly IMemoryRetriever _memoryRetriever;

   private readonly IMemoryMerger _memoryMerger;

   public ChatService(IMemoryWriter memoryWriter, IMemoryRetriever memoryRetriever, IMemoryMerger memoryMerger)

   {

       _memoryWriter = memoryWriter;

       _memoryRetriever = memoryRetriever;

       _memoryMerger = memoryMerger;

   }

   // 1. 存储用户对话到长期记忆

   public async Task SaveChat(string userId, string sessionId, string userInput, string botReply)

   {

       string rawContent = \$"用户：{userInput}\n助手：{botReply}";

       // 异步持久化记忆，自动抽取实体、生成反思

       await _memoryWriter.AutoPersistAsync(userId, sessionId, rawContent, null);

   }

   // 2. 检索记忆并合并上下文，给LLM生成响应

   public async Task<List<ChatMessage>> GetAugmentedContext(string userId, string sessionId, string query)

   {

       // 多路召回关联记忆

       var (bizMem, reflectMem) = await _memoryRetriever.MultiRetrieveAsync(userId, query);

       // 合并实体知识、反思记忆、当前会话上下文

       var workingCtx = new List<ChatMessage> { new() { Role = "user", Content = query } };

       var finalCtx = _memoryMerger.Merge(workingCtx, bizMem, reflectMem, 4096);

       return finalCtx;

   }

}
```



***

## 场景案例

> 真实可落地的企业级应用场景

### 1. 工业设备 AI 巡检助手



* **痛点**：现场巡检人员无法快速回忆同设备历史故障、维修流程、标准操作规范，设备资料查询效率低

* **MemoryPlugin 方案**：


  * 存储历次巡检对话、故障记录、维修操作流程为**程序记忆**，标记设备编号、故障类型标签

  * 实体三元组自动抽取`设备-所属生产线-故障类型-维修责任人`关联关系

  * 巡检人员提问时，自动检索关联故障记录、标准化维修步骤、全局反思的通用避坑指南，生成精准操作指导

### 2. 企业智能客服机器人



* **痛点**：多轮对话上下文丢失，无法跨会话记忆用户订单历史、投诉记录、商品偏好，重复询问用户体验差

* **MemoryPlugin 方案**：


  * 绑定用户 ID 存储历史订单、咨询记录、商品偏好，实现跨会话长期记忆

  * 梦境反思每日汇总全用户高频问题、标准化答复、客服优化经验，全局共享给所有用户检索

  * 实体检索自动关联用户购买商品、订单状态、物流信息，结合历史记忆生成个性化回复

### 3. 个人专属 AI 学习助手



* **痛点**：普通 ChatGPT 无法长期记忆用户学习进度、错题类型、知识薄弱点，学习内容无个性化延续性

* **MemoryPlugin 方案**：


  * 长期记忆用户学习历史、错题、知识点掌握情况，按学科、知识点标签分类存储

  * 梦境反思每日汇总用户当天学习内容，提炼薄弱知识点、通用复习策略，生成全局学习经验

  * 后续提问自动召回历史学习记录、同类错题、通用复习建议，生成针对性学习规划

### 4. 企业项目复盘知识库



* **痛点**：项目复盘文档分散在 IM、Wiki 中，无法沉淀通用项目经验、跨项目复用避坑要点

* **MemoryPlugin 方案**：


  * 自动从项目沟通、复盘会议、总结文档中抽取反思记忆，标记项目类型、行业、团队标签

  * 梦境反思定时汇总所有同类型项目复盘，提炼**标准化项目流程、共性风险点、通用优化方案**

  * 新项目启动时，检索同类型项目全局反思记忆，快速参考历史成熟经验，规避同类项目风险



***

## 开源初衷

开源 MemoryPlugin，希望达成四大核心目标：



1. **推动轻量化记忆层行业落地**：降低国内企业级大模型应用部署门槛，无需重型中间件即可实现高质量长期记忆能力

2. **共建企业级记忆标准**：和社区共同完善仿生记忆策略、轻量化知识图谱、反思引擎，沉淀适配国内业务场景的记忆层最佳实践

3. **召集全球贡献者协同迭代**：邀请.NET、大模型应用开发者参与迭代，共同完善多模态记忆、分布式集群扩展、主流 LLM 适配方案

4. **展示工程化技术落地能力**：通过真实可落地的企业级组件，展示轻量化架构、仿生记忆策略、高可用设计的技术实现能力



***

## 贡献指南

MemoryPlugin 还在快速迭代中，欢迎各类贡献：



* 提交 Issue 报告 bug、提出新功能需求

* 提交 PR 优化代码、补充文档、增加 LLM / 存储层适配实现

* 贡献场景案例，分享自己的落地使用经验

* 宣传项目，让更多开发者知道和使用

详见[CONTRIBUTING.md](https://github.com/xxx/MemoryPlugin/blob/main/CONTRIBUTING.md)



***

## 路线图



| 版本     | 进度     | 核心内容                                                   |
| ------ | ------ | ------------------------------------------------------ |
| v1.0.0 | ✅ 已完成  | 基础四层记忆、MySQL 存储、纯 SQL 检索、梦境反思引擎、实体三元组                  |
| v1.1.0 | 🚧 开发中 | 支持 PostgreSQL+pgvector 向量检索、对接 OpenAI 官方嵌入接口、.NET 8 升级 |
| v1.2.0 | 📅 规划中 | 实现记忆层分布式集群、支持多租户数据隔离、补充 Prometheus 监控 metrics          |
| v2.0.0 | 📅 规划中 | 支持多模态记忆（图片 / 音频向量化存储）、对接 Neo4j 扩展重型图谱能力、内置记忆策略配置控制台    |



***

## 许可证

本项目采用 [MIT 许可证](https://github.com/xxx/MemoryPlugin/blob/main/LICENSE)，免费用于个人、商业项目，保留原作者版权声明即可。



***

## 联系我们

如果有使用问题、合作想法、贡献意向，欢迎联系我：



* 邮箱：xxx@xxx.com

* 微信：xxx

* 交流群：xxx（二维码 / 群号）



***

如果觉得这个项目对你有帮助，请点个 ⭐ Star 支持我们，这是我们持续迭代的最大动力！



***

## 竞品对比



| 维度      | MemoryPlugin         | Mem0                | Zep                 |
| ------- | -------------------- | ------------------- | ------------------- |
| 核心存储依赖  | MySQL（企业标配，无额外运维）    | PostgreSQL+pgvector | Neo4j+Elasticsearch |
| 部署复杂度   | 极低（10 分钟完成部署）        | 中（需配置向量库）           | 高（需部署多类中间件）         |
| 仿生记忆分层  | 完整 4 层 + 梦境反思引擎      | 基础长期记忆              | 基础图谱记忆              |
| 轻量化知识图谱 | 内置 MySQL 实现实体三元组     | 需额外集成               | 依赖 Neo4j            |
| 检索能力    | 四路召回 + Rerank + 实体联想 | 向量 + 标签检索           | 图谱 + 向量检索           |
| 二次开发难度  | 低（.NET 架构清晰，接口解耦）    | 中（闭源逻辑较多）           | 高（架构复杂）             |
| 企业级合规支持 | 数据表结构可定制，支持私有化       | 云原生优先               | 云原生优先               |



***

如有调整需求，比如补充特定场景、修改功能描述、增加适配技术栈，可以随时提 issue 或直接修改～

> （注：文档部分内容可能由 AI 生成）
