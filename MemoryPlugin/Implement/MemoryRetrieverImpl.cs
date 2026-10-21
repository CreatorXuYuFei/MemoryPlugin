using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class MemoryRetrieverImpl : IMemoryRetriever
    {
        private readonly IMysqlStorage _mysql;
        private readonly IVectorStorage _vector;
        private readonly IMemoryEncoder _encoder;
        private readonly MemoryConfig _opt;
        private readonly IRerank _rerank;

        public MemoryRetrieverImpl(IMysqlStorage mysql, IVectorStorage vector, IMemoryEncoder encoder, IOptions<MemoryConfig> opt, IRerank rerank)
        {
            _mysql = mysql;
            _vector = vector;
            _encoder = encoder;
            _opt = opt.Value;
            _rerank = rerank;
        }

        public async Task<(List<LongTermBizMemory> bizList, List<ReflectionMemory> reflectList)> MultiRetrieveAsync(string userId, string query, int bizTopK = 0, int reflectTopK = 0)
        {
            bizTopK = bizTopK == 0 ? _opt.BizRetrieveTopK : bizTopK;
            reflectTopK = reflectTopK == 0 ? _opt.ReflectRetrieveTopK : reflectTopK;

            // ========== 实体关联扩展关键词（修复：原查出 tripleList 后丢弃，未并入查询） ==========
            var extendWords = new HashSet<string> { query };
            var tripleList = await _mysql.QueryTripleAsync(userId, query);
            foreach (var t in tripleList)
            {
                if (!string.IsNullOrWhiteSpace(t.Head)) extendWords.Add(t.Head);
                if (!string.IsNullOrWhiteSpace(t.Tail)) extendWords.Add(t.Tail);
            }
            string extendQuery = string.Join(" ", extendWords);

            // ===== 基础召回：按用户隔离的关键词/SQL 召回（reflect 已在存储层并入 IsGlobal 全局） =====
            var bizResult = await _mysql.SearchBizBySql(userId, extendQuery, bizTopK);
            var reflectResult = await _mysql.SearchReflectBySql(userId, extendQuery, reflectTopK);

            // ===== 向量召回仅作补充（开启时），结果必须按用户隔离过滤，避免跨用户泄漏 =====
            if (_opt.IsEnableVectorStorage)
            {
                var encodeRes = await _encoder.EncodeAsync(extendQuery);
                var vec = encodeRes.embedding;

                var vecBizMetaIds = await _vector.SearchVectorAsync(vec, bizTopK);
                var vecRefMetaIds = await _vector.SearchVectorAsync(vec, reflectTopK);

                var vecBiz = (await _mysql.GetBizByMetaIds(vecBizMetaIds))
                    .Where(b => b.Meta != null && b.Meta.UserId == userId)
                    .ToList();
                var vecRef = (await _mysql.GetReflectByMetaIds(vecRefMetaIds))
                    .Where(r => r.Meta != null && (r.Meta.UserId == userId || r.Meta.IsGlobal == 1))
                    .ToList();

                bizResult = bizResult.UnionBy(vecBiz, m => m.Id).Take(bizTopK).ToList();
                reflectResult = reflectResult.UnionBy(vecRef, r => r.RefId).Take(reflectTopK).ToList();
            }

            // ===== 始终并入全局共享反思（IsGlobal=1），不依赖向量命中 =====
            var globalRef = await _mysql.SearchReflectBySql("GLOBAL", extendQuery, reflectTopK);
            reflectResult = reflectResult.UnionBy(globalRef, r => r.RefId).Take(reflectTopK).ToList();

            // ===== Rerank 重排 =====
            (bizResult, reflectResult) = await _rerank.RerankAsync(extendQuery, bizResult, reflectResult, bizTopK, reflectTopK);

            // 时间衰减+分数排序：近期、高分优先
            bizResult = bizResult.OrderByDescending(x => x.Meta.LastVisitTime).ThenByDescending(x => x.Meta.Score).ToList();
            reflectResult = reflectResult.OrderByDescending(x => x.Meta.IsGlobal == 1 ? 1 : 0)
                .ThenByDescending(x => x.Meta.LastVisitTime).ThenByDescending(x => x.Meta.Score).ToList();

            // ===== 统一用户隔离：私有记忆仅限本人，全局记忆所有人可见 =====
            bizResult = bizResult.Where(b => b.Meta != null && b.Meta.UserId == userId).ToList();
            reflectResult = reflectResult.Where(r => r.Meta != null && (r.Meta.UserId == userId || r.Meta.IsGlobal == 1)).ToList();

            // 召回命中后回写访问次数与最近访问时间，供遗忘算法使用
            foreach (var b in bizResult) await _mysql.UpdateMetaScore(b.MetaId, 0, 1);
            foreach (var r in reflectResult) await _mysql.UpdateMetaScore(r.MetaId, 0, 1);

            return (bizResult, reflectResult);
        }
    }
}
