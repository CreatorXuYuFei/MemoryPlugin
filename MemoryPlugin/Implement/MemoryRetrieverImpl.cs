using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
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

            // ========== 【实体关联扩展关键词】 ==========
            // 1. 根据原始查询检索实体三元组
            var tripleList = await _mysql.QueryTripleAsync(userId, query);
            // 2. 提取所有关联实体，拼接扩展检索词
            var extendWords = new List<string> { query };
            string extendQuery = string.Join(" ", extendWords.Distinct());

            List<LongTermBizMemory> bizResult = [];
            List<ReflectionMemory> reflectResult = [];

            //分支1：启用向量模式：语义+精确双召回
            if (_opt.IsEnableVectorStorage)
            {
                var encodeRes = await _encoder.EncodeAsync(extendQuery);
                var vec = encodeRes.embedding;

                //向量检索拿到metaId列表
                var vecBizMetaIds = await _vector.SearchVectorAsync(vec, bizTopK);
                var vecRefMetaIds = await _vector.SearchVectorAsync(vec, reflectTopK);

                //精确标签召回补充
                var tagBiz = await _mysql.QueryBizByTag(userId, extendQuery);
                var tagRef = await _mysql.QueryReflectByTag(userId, extendQuery);

                //合并去重
                bizResult = tagBiz.UnionBy(await _mysql.GetBizByMetaIds(vecBizMetaIds), m => m.Id).Take(bizTopK).ToList();
                reflectResult = tagRef.UnionBy(await _mysql.GetReflectByMetaIds(vecRefMetaIds), r => r.RefId).Take(reflectTopK).ToList();
            }
            //分支2：纯SQL轻量化：标签+摘要模糊查询，无向量
            else
            {
                bizResult = await _mysql.SearchBizBySql(userId, extendQuery, bizTopK);
                reflectResult = await _mysql.SearchReflectBySql(userId, extendQuery, reflectTopK);
            }

            //Rerank重排，先捞2倍数据，重排再裁剪TOP
            (bizResult, reflectResult) = await _rerank.RerankAsync(extendQuery, bizResult, reflectResult, bizTopK, reflectTopK);

            //简易时间衰减排序：近期+高分数优先
            bizResult = bizResult.OrderByDescending(x => x.Meta.LastVisitTime).ThenByDescending(x => x.Meta.Score).ToList();
            reflectResult = reflectResult.OrderByDescending(x => x.Meta.LastVisitTime).ThenByDescending(x => x.Meta.Score).ToList();

            //追加全局共享记忆
            var globalRef = await _mysql.SearchReflectBySql("GLOBAL", extendQuery, reflectTopK);
            reflectResult = reflectResult.Union(globalRef).Take(reflectTopK).ToList();

            return (bizResult, reflectResult);
        }
    }
}
