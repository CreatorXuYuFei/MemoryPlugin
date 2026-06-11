using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using XCode.DataAccessLayer;
using static MemoryPlugin.Storage.Base;
using ToolService;

namespace MemoryPlugin.Implement
{
    /// <summary>构造传入配置连接名(appsettings ConnectionStrings键名)</summary>
    public class MysqlStorage(string connectionName = "memory_mysql") : IMysqlStorage
    {
        private readonly string _connName = connectionName;

        /// 获取DAL实例
        private DAL GetDAL() => NewLifeDALHelper.Create(_connName);

        #region 新增相关
        public async Task<long> InsertMetaAsync(MemoryMeta meta)
        {
            var dal = GetDAL();
            await dal.InsertAsync(meta);
            // 查询自增ID
            var id = await dal.ExecuteScalarAsync<long>("SELECT LAST_INSERT_ID()");
            return id;
        }

        public async Task InsertBizMemoryAsync(LongTermBizMemory biz)
        {
            var dal = GetDAL();
            await dal.InsertAsync(biz);
        }

        public async Task InsertReflectAsync(ReflectionMemory reflect)
        {
            var dal = GetDAL();
            await dal.InsertAsync(reflect);
        }
        #endregion

        #region 标签查询
        public async Task<List<LongTermBizMemory>> QueryBizByTag(string userId, string tag)
        {
            var dal = GetDAL();
            string sql = @"SELECT b.*,m.* FROM long_term_biz_memory b
                            INNER JOIN memory_meta m ON b.meta_id=m.id
                            WHERE m.user_id=@UserId AND m.tags LIKE @Tag";
            var param = new { UserId = userId, Tag = $"%{tag}%" };
            var list = await dal.QueryAsync<LongTermBizMemory>(sql, param);
            return list.ToList();
        }

        public async Task<List<ReflectionMemory>> QueryReflectByTag(string userId, string tag)
        {
            var dal = GetDAL();
            string sql = @"SELECT r.*,m.* FROM reflection_memory r
                            INNER JOIN memory_meta m ON r.meta_id=m.id
                            WHERE m.user_id=@UserId AND m.tags LIKE @Tag";
            var param = new { UserId = userId, Tag = $"%{tag}%" };
            var list = await dal.QueryAsync<ReflectionMemory>(sql, param);
            return list.ToList();
        }
        #endregion

        #region MetaId批量查询（向量召回后）
        public async Task<List<LongTermBizMemory>> GetBizByMetaIds(List<string> metaIds)
        {
            if (metaIds.Count == 0) return [];
            var idsStr = string.Join(",", metaIds);
            var dal = GetDAL();
            string sql = $@"SELECT b.*,m.* FROM long_term_biz_memory b
                            INNER JOIN memory_meta m ON b.meta_id=m.id
                            WHERE m.id IN ({idsStr})";
            var list = await dal.QueryAsync<LongTermBizMemory>(sql, null);
            return list.ToList();
        }

        public async Task<List<ReflectionMemory>> GetReflectByMetaIds(List<string> metaIds)
        {
            if (metaIds.Count == 0) return [];
            var idsStr = string.Join(",", metaIds);
            var dal = GetDAL();
            string sql = $@"SELECT r.*,m.* FROM reflection_memory r
                            INNER JOIN memory_meta m ON r.meta_id=m.id
                            WHERE m.id IN ({idsStr})";
            var list = await dal.QueryAsync<ReflectionMemory>(sql, null);
            return list.ToList();
        }
        #endregion

        #region 纯SQL模糊检索（无向量模式）
        public async Task<List<LongTermBizMemory>> SearchBizBySql(string userId, string keyword, int top)
        {
            var dal = GetDAL();
            string sql = @"SELECT b.*,m.* FROM long_term_biz_memory b
                            INNER JOIN memory_meta m ON b.meta_id=m.id
                            WHERE m.user_id=@Uid AND (b.summary LIKE @Key OR b.chunk_content LIKE @Key OR m.tags LIKE @Key)
                            ORDER BY m.last_visit_time DESC,m.score DESC LIMIT @Top";
            var p = new { Uid = userId, Key = $"%{keyword}%", Top = top };
            var data = await dal.QueryAsync<LongTermBizMemory>(sql, p);
            return data.ToList();
        }

        public async Task<List<ReflectionMemory>> SearchReflectBySql(string userId, string keyword, int top)
        {
            var dal = GetDAL();
            string sql = @"SELECT r.*,m.* FROM reflection_memory r
                            INNER JOIN memory_meta m ON r.meta_id=m.id
                            WHERE m.user_id=@Uid AND (r.context_summary LIKE @Key OR r.success_exp LIKE @Key OR r.tags LIKE @Key)
                            ORDER BY m.last_visit_time DESC,m.score DESC LIMIT @Top";
            var p = new { Uid = userId, Key = $"%{keyword}%", Top = top };
            var data = await dal.QueryAsync<ReflectionMemory>(sql, p);
            return data.ToList();
        }
        #endregion

        #region 反思合并相关查询
        public async Task<List<ReflectionMemory>> QuerySameTagReflection(string userId, string tags)
        {
            if (string.IsNullOrWhiteSpace(tags)) return [];
            var dal = GetDAL();
            string sql = @"SELECT r.*,m.* FROM reflection_memory r
                            INNER JOIN memory_meta m ON r.meta_id=m.id
                            WHERE m.user_id=@Uid AND m.tags=@Tag AND m.status=0";
            var p = new { Uid = userId, Tag = tags };
            var list = await dal.QueryAsync<ReflectionMemory>(sql, p);
            return list.ToList();
        }
        #endregion

        #region 更新元记忆
        public async Task UpdateMetaScore(long metaId, int addScore, int addVisit)
        {
            var dal = GetDAL();
            string sql = @"UPDATE memory_meta SET score=score+@AddS,visit_count=visit_count+@AddV,last_visit_time=NOW() WHERE id=@Mid";
            var p = new { AddS = addScore, AddV = addVisit, Mid = metaId };
            await dal.ExecuteAsync(sql, p);
        }

        public async Task MarkMetaInvalid(long metaId)
        {
            var dal = GetDAL();
            string sql = "UPDATE memory_meta SET status=1 WHERE id=@Mid";
            await dal.ExecuteAsync(sql, new { Mid = metaId });
        }

        public async Task UpdateMetaVectorId(long metaId, string vecId)
        {
            var dal = GetDAL();
            string sql = "UPDATE memory_meta SET vector_index_id=@Vid WHERE id=@Mid";
            await dal.ExecuteAsync(sql, new { Vid = vecId, Mid = metaId });
        }

        public async Task UpdateReflectStatus(long refId, ReflectionReuseStatus status)
        {
            var dal = GetDAL();
            string sql = "UPDATE reflection_memory SET reuse_status=@St,update_time=NOW() WHERE ref_id=@Rid";
            await dal.ExecuteAsync(sql, new { St = (int)status, Rid = refId });
        }
        #endregion

        #region 定时维护任务
        public async Task ArchiveLowScoreOrColdData(int minScore, DateTime coldDate)
        {
            var dal = GetDAL();
            // 低分/长期未访问标记归档 status=2
            string sql = @"UPDATE memory_meta SET status=2 WHERE (score<@MinS OR last_visit_time<@Cold) AND status=0";
            var p = new { MinS = minScore, Cold = coldDate };
            await dal.ExecuteAsync(sql, p);
        }

        public async Task BatchMergeSameReflection()
        {
            // 简易批量合并：相同tag同用户重复反思合并（可按需优化）
            var dal = GetDAL();
            string sql = @"UPDATE reflection_memory rm1
                            JOIN reflection_memory rm2 ON rm1.user_id=rm2.user_id AND rm1.tags=rm2.tags AND rm1.ref_id<rm2.ref_id
                            SET rm1.success_exp=CONCAT(rm1.success_exp,'【合并补充】',rm2.success_exp),
                            rm1.problem_reason=CONCAT(rm1.problem_reason,'【合并补充】',rm2.problem_reason),
                            rm1.optimize_plan=CONCAT(rm1.optimize_plan,'【合并补充】',rm2.optimize_plan),
                            rm2.reuse_status=2;";
            await dal.ExecuteAsync(sql);
        }

        public async Task BatchMergeBizMemory()
        {
            // 简易业务重复合并，根据标签+用户
            var dal = GetDAL();
            string sql = @"UPDATE long_term_biz_memory b1
                            JOIN long_term_biz_memory b2 ON b1.meta_id!=b2.meta_id AND EXISTS(
                            SELECT 1 FROM memory_meta m1,memory_meta m2 WHERE m1.id=b1.meta_id AND m2.id=b2.meta_id
                            AND m1.user_id=m2.user_id AND m1.tags=m2.tags AND m1.id<b2.meta_id)
                            SET b1.summary=CONCAT(b1.summary,'【合并】',b2.summary);";
            await dal.ExecuteAsync(sql);
        }
        #endregion

        #region 【新增】程序记忆 ProcedureMemory 实现
        public async Task InsertProcAsync(ProcedureMemory proc)
        {
            var dal = GetDAL();
            await dal.InsertAsync(proc);
        }

        public async Task<List<ProcedureMemory>> GetProcByMetaIds(List<string> metaIds)
        {
            if (metaIds == null || metaIds.Count == 0)
                return new List<ProcedureMemory>();

            var idsStr = string.Join(",", metaIds);
            var dal = GetDAL();
            string sql = @"SELECT p.*,m.* 
                            FROM procedure_memory p
                            INNER JOIN memory_meta m ON p.meta_id = m.id
                            WHERE m.id IN (" + idsStr + ") AND m.status = 0";

            var list = await dal.QueryAsync<ProcedureMemory>(sql, null);
            return list.ToList();
        }

        public async Task<List<ProcedureMemory>> SearchProcBySql(string userId, string keyword, int top)
        {
            var dal = GetDAL();
            string sql = @"SELECT p.*,m.* 
                            FROM procedure_memory p
                            INNER JOIN memory_meta m ON p.meta_id = m.id
                            WHERE m.user_id = @Uid 
                              AND m.status = 0
                              AND (p.proc_name LIKE @Key OR p.step_content LIKE @Key OR p.scene_tag LIKE @Key)
                            ORDER BY m.last_visit_time DESC, m.score DESC
                            LIMIT @Top";

            var param = new
            {
                Uid = userId,
                Key = $"%{keyword}%",
                Top = top
            };
            var data = await dal.QueryAsync<ProcedureMemory>(sql, param);
            return data.ToList();
        }

        public async Task IncreaseProcUseCount(long procId)
        {
            var dal = GetDAL();
            string sql = @"UPDATE procedure_memory SET used_count = used_count + 1 WHERE proc_id = @Pid";
            await dal.ExecuteAsync(sql, new { Pid = procId });
        }
        #endregion

        #region 【新增】梦境反思：拉取当日全量数据
        public async Task<List<LongTermBizMemory>> GetDayBizAsync(DateTime day)
        {
            var dal = GetDAL();
            // 取当天 00:00 ~ 23:59 的事件数据
            string sql = @"SELECT b.*,m.* 
                            FROM long_term_biz_memory b
                            INNER JOIN memory_meta m ON b.meta_id = m.id
                            WHERE DATE(m.event_time) = @Day AND m.status = 0
                            ORDER BY m.event_time ASC";

            var param = new { Day = day.Date };
            var list = await dal.QueryAsync<LongTermBizMemory>(sql, param);
            return list.ToList();
        }

        public async Task<List<ReflectionMemory>> GetDayRefAsync(DateTime day)
        {
            var dal = GetDAL();
            string sql = @"SELECT r.*,m.* 
                            FROM reflection_memory r
                            INNER JOIN memory_meta m ON r.meta_id = m.id
                            WHERE DATE(m.event_time) = @Day AND m.status = 0
                            ORDER BY m.event_time ASC";

            var param = new { Day = day.Date };
            var list = await dal.QueryAsync<ReflectionMemory>(sql, param);
            return list.ToList();
        }
        #endregion

        #region 【新增】实体三元组 EntityTriple
        public async Task InsertTripleAsync(EntityTriple triple)
        {
            var dal = GetDAL();
            await dal.InsertAsync(triple);
        }

        public async Task<List<EntityTriple>> QueryTripleAsync(string userId, string keyword)
        {
            var dal = GetDAL();
            string sql = @"SELECT * FROM entity_triple 
                            WHERE user_id = @Uid 
                              AND (head LIKE @Key OR relation LIKE @Key OR tail LIKE @Key)";

            var param = new
            {
                Uid = userId,
                Key = $"%{keyword}%"
            };
            var list = await dal.QueryAsync<EntityTriple>(sql, param);
            return list.ToList();
        }
        #endregion

        #region 【新增】陈序记忆
        public async Task InsertProc(ProcedureMemory procedure)
        {
            var dal = GetDAL();
            await dal.InsertAsync(procedure);
        }
        #endregion
    }
}
