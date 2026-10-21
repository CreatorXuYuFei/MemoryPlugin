using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class ReflectionMemoryImpl(
        IMysqlStorage mysql,
        IVectorStorage vector,
        IMemoryEncoder encoder,
        IOptions<MemoryConfig> opt) : IReflectionMemory
    {
        private readonly IMysqlStorage _mysql = mysql;
        private readonly IVectorStorage _vector = vector;
        private readonly IMemoryEncoder _encoder = encoder;
        private readonly MemoryConfig _opt = opt.Value;

        public async Task SaveAsync(MemoryMeta meta, ReflectionMemory reflectData)
        {
            //自动查找同标签历史反思，执行合并；命中则新反思并入旧记录后直接返回，不再单独入库
            var sameRefs = await _mysql.QuerySameTagReflection(reflectData.UserId, reflectData.Tags);
            if (sameRefs.Count != 0)
            {
                await MergeSameReflection(reflectData, sameRefs.First());
                return;
            }

            //入库元数据
            long metaId = await _mysql.InsertMetaAsync(meta);
            reflectData.MetaId = metaId;

            //向量模式写入向量库（payload 携带 MetaId，供向量库作为稳定主键，修复主键断链）
            if (_opt.IsEnableVectorStorage)
            {
                var payload = System.Text.Json.JsonSerializer.Serialize(new { MetaId = metaId, reflectData.Tags });
                var (_, _, _, embedding) = await _encoder.EncodeAsync(reflectData.ContextSummary);
                var vecId = await _vector.InsertVectorAsync(embedding, payload);
                meta.VectorIndexId = vecId;
                await _mysql.UpdateMetaVectorId(metaId, vecId);
            }

            await _mysql.InsertReflectAsync(reflectData);
        }

        /// <summary>同类反思合并：新反思合并进旧记录，旧记录权重提升，新记录不入库</summary>
        private async Task MergeSameReflection(ReflectionMemory newRef, ReflectionMemory oldRef)
        {
            //内容合并
            oldRef.SuccessExp += $"\n【迭代补充】{newRef.SuccessExp}";
            oldRef.ProblemReason += $"\n【迭代补充】{newRef.ProblemReason}";
            oldRef.OptimizePlan += $"\n【迭代补充】{newRef.OptimizePlan}";
            oldRef.ReuseStatus = ReflectionReuseStatus.Iterated;
            oldRef.UpdateTime = DateTime.Now;

            //旧元记忆加分+访问+权重上调
            await _mysql.UpdateMetaScore(oldRef.MetaId, addScore: 1, addVisit: 1);
            //修复：新反思尚未入库（MetaId=0），无需也无法 MarkMetaInvalid，直接放弃入库即可
            newRef.ReuseStatus = ReflectionReuseStatus.UnUsed;
        }

        public async Task<List<ReflectionMemory>> SearchAsync(string userId, string query, int topK)
        {
            if (_opt.IsEnableVectorStorage)
            {
                var (_, _, _, embedding) = await _encoder.EncodeAsync(query);
                var vecIds = await _vector.SearchVectorAsync(embedding, topK);
                return await _mysql.GetReflectByMetaIds(vecIds);
            }
            else
            {
                return await _mysql.SearchReflectBySql(userId, query, topK);
            }
        }

        public async Task UpdateReuseStatus(long refId, ReflectionReuseStatus status)
        {
            await _mysql.UpdateReflectStatus(refId, status);
        }
    }
}
