using Microsoft.Extensions.Options;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class ProcedureMemoryImpl(IMysqlStorage mysql, IVectorStorage vector, IMemoryEncoder encoder, IOptions<MemoryConfig> opt) : IProcedureMemory
    {
        private readonly IMysqlStorage _mysql = mysql;
        private readonly IVectorStorage _vector = vector;
        private readonly IMemoryEncoder _encoder = encoder;
        private readonly MemoryConfig _opt = opt.Value;

        public async Task SaveAsync(MemoryMeta meta, ProcedureMemory data)
        {
            long mid = await _mysql.InsertMetaAsync(meta);
            data.MetaId = mid;
            data.Meta = meta;
            if (_opt.IsEnableVectorStorage)
            {
                var (_, _, _, embedding) = await _encoder.EncodeAsync(data.StepContent);
                var vid = await _vector.InsertVectorAsync(embedding, $"proc:{data.ProcId}");
                await _mysql.UpdateMetaVectorId(mid, vid);
            }
            await _mysql.InsertProc(data);
        }

        public async Task<List<ProcedureMemory>> SearchProc(string userId, string query, int topK)
        {
            // 基础走 SQL/标签召回；向量作为生产环境补充（本地离线以 SQL 为准）
            return await _mysql.SearchProcBySql(userId, query, topK);
        }

        public async Task IncUsed(long procId)
        {
            await _mysql.IncreaseProcUseCount(procId);
        }
    }
}
