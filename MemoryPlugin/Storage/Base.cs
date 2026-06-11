using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;

namespace MemoryPlugin.Storage
{
    public class Base
    {
        public interface IRedisStorage
        {
            Task ListPushAsync(string key, string value);
            Task<List<string>> ListGetAllAsync(string key);
            Task KeyExpireAsync(string key, TimeSpan ttl);
            Task DeleteKeyAsync(string key);
        }

        public interface IMysqlStorage
        {
            /// 新增元记忆，返回自增主键Id
            Task<long> InsertMetaAsync(MemoryMeta meta);
            /// 新增业务长期记忆
            Task InsertBizMemoryAsync(LongTermBizMemory biz);
            /// 新增反思记忆
            Task InsertReflectAsync(ReflectionMemory reflect);

            /// 标签精准查询业务记忆
            Task<List<LongTermBizMemory>> QueryBizByTag(string userId, string tag);
            /// 标签精准查询反思
            Task<List<ReflectionMemory>> QueryReflectByTag(string userId, string tag);

            /// 根据向量返回的MetaId列表查业务（JOIN meta）
            Task<List<LongTermBizMemory>> GetBizByMetaIds(List<string> metaIds);
            /// 根据向量返回的MetaId列表查反思（JOIN meta）
            Task<List<ReflectionMemory>> GetReflectByMetaIds(List<string> metaIds);

            /// 纯SQL模糊检索业务（无向量模式）
            Task<List<LongTermBizMemory>> SearchBizBySql(string userId, string keyword, int top);
            /// 纯SQL模糊检索反思（无向量模式）
            Task<List<ReflectionMemory>> SearchReflectBySql(string userId, string keyword, int top);

            /// 同标签查找历史反思（用于自动合并）
            Task<List<ReflectionMemory>> QuerySameTagReflection(string userId, string tags);

            /// 更新记忆分数+访问次数
            Task UpdateMetaScore(long metaId, int addScore, int addVisit);
            /// 标记记忆失效
            Task MarkMetaInvalid(long metaId);
            /// 更新元记忆向量ID
            Task UpdateMetaVectorId(long metaId, string vecId);
            /// 更新反思复用状态
            Task UpdateReflectStatus(long refId, ReflectionReuseStatus status);

            /// 定时任务：低分+超期冷数据归档
            Task ArchiveLowScoreOrColdData(int minScore, DateTime coldDate);
            /// 批量合并同标签反思
            Task BatchMergeSameReflection();
            /// 批量合并重复业务记忆
            Task BatchMergeBizMemory();

            #region 程序记忆 ProcedureMemory 相关
            /// 新增程序记忆
            Task InsertProcAsync(ProcedureMemory proc);
            /// 根据MetaId批量查询程序记忆(JOIN meta)
            Task<List<ProcedureMemory>> GetProcByMetaIds(List<string> metaIds);
            /// 纯SQL检索程序记忆（无向量模式）
            Task<List<ProcedureMemory>> SearchProcBySql(string userId, string keyword, int top);
            /// 增加程序记忆调用次数
            Task IncreaseProcUseCount(long procId);
            #endregion

            #region 梦境反思 - 拉取当日全量数据
            /// 查询当日所有有效业务记忆
            Task<List<LongTermBizMemory>> GetDayBizAsync(DateTime day);
            /// 查询当日所有有效反思记忆
            Task<List<ReflectionMemory>> GetDayRefAsync(DateTime day);
            #endregion

            #region 实体三元组 EntityTriple 相关
            /// 新增实体三元组
            Task InsertTripleAsync(EntityTriple triple);
            /// 根据实体/关系检索三元组
            Task<List<EntityTriple>> QueryTripleAsync(string userId, string keyword);
            /// 新增程序记忆
            Task InsertProc(ProcedureMemory data);
            #endregion
        }

        /// <summary>向量库抽象：Chroma/Qdrant/Milvus统一收口</summary>
        public interface IVectorStorage
        {
            /// <summary>写入向量，返回索引ID</summary>
            Task<string> InsertVectorAsync(float[] vec, string payloadJson);
            /// <summary>语义相似度检索</summary>
            Task<List<string>> SearchVectorAsync(float[] queryVec, int topK);
        }
    }
}
