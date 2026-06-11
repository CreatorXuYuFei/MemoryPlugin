using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class LongTermBizMemoryImpl(IMysqlStorage mysql, IVectorStorage vector, IMemoryEncoder encoder, IOptions<MemoryConfig> opt) : ILongTermBizMemory
    {
        private readonly IMysqlStorage _mysql = mysql;
        private readonly IVectorStorage _vector = vector;
        private readonly IMemoryEncoder _encoder = encoder;
        private readonly MemoryConfig _opt = opt.Value;

        public async Task SaveAsync(MemoryMeta meta, LongTermBizMemory data)
        {
            //1.写入元数据
            long metaId = await _mysql.InsertMetaAsync(meta);
            data.MetaId = metaId;
            data.Meta = meta;

            //2.向量库存储（开关控制）
            if (_opt.IsEnableVectorStorage)
            {
                var (_, _, _, embedding) = await _encoder.EncodeAsync(data.ChunkContent);
                string payload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    MetaId = metaId,
                    meta.Tags,
                    meta.UserId
                });
                string vecIndexId = await _vector.InsertVectorAsync(embedding, payload);
                meta.VectorIndexId = vecIndexId;
                await _mysql.UpdateMetaVectorId(metaId, vecIndexId);
            }

            //3.业务记忆入库
            await _mysql.InsertBizMemoryAsync(data);
        }

        public async Task<List<LongTermBizMemory>> SearchAsync(string userId, string query, int topK)
        {
            if (_opt.IsEnableVectorStorage)
            {
                var (summary, chunk, entityJson, embedding) = await _encoder.EncodeAsync(query);
                var metaIdList = await _vector.SearchVectorAsync(embedding, topK);
                var tagList = await _mysql.QueryBizByTag(userId, query);
                var vecData = await _mysql.GetBizByMetaIds(metaIdList);
                //去重合并
                var res = tagList.UnionBy(vecData, x => x.Id).Take(topK).ToList();
                return res;
            }
            else
            {
                //纯SQL模糊查询
                return await _mysql.SearchBizBySql(userId, query, topK);
            }
        }

        public async Task MarkInvalidAsync(long metaId)
        {
            await _mysql.MarkMetaInvalid(metaId);
        }
    }
}
