using System.Text.Json;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Local
{
    /// <summary>
    /// 本地内存存储（替代 MySQL），实现 IMysqlStorage 全部方法，支持 JSON 落盘。
    /// 线程安全，查询时回填导航属性 Meta。仅用于离线实测。
    /// </summary>
    public class LocalStore : IMysqlStorage
    {
        private readonly object _lock = new();
        private readonly Dictionary<long, MemoryMeta> _meta = new();
        private readonly Dictionary<long, LongTermBizMemory> _biz = new();      // key = metaId
        private readonly Dictionary<long, ReflectionMemory> _reflect = new();  // key = metaId
        private readonly Dictionary<long, ProcedureMemory> _proc = new();    // key = metaId
        private readonly List<EntityTriple> _triples = new();

        private long _metaSeq;
        private long _refSeq;

        #region 新增

        public Task<long> InsertMetaAsync(MemoryMeta meta)
        {
            lock (_lock)
            {
                meta.Id = ++_metaSeq;
                _meta[meta.Id] = meta;
                return Task.FromResult(meta.Id);
            }
        }

        public Task InsertBizMemoryAsync(LongTermBizMemory biz)
        {
            lock (_lock) { _biz[biz.MetaId] = biz; }
            return Task.CompletedTask;
        }

        public Task InsertReflectAsync(ReflectionMemory reflect)
        {
            lock (_lock)
            {
                reflect.RefId = ++_refSeq;
                _reflect[reflect.MetaId] = reflect;
            }
            return Task.CompletedTask;
        }

        public Task InsertProcAsync(ProcedureMemory proc)
        {
            lock (_lock) { _proc[proc.MetaId] = proc; }
            return Task.CompletedTask;
        }

        public Task InsertProc(ProcedureMemory proc) => InsertProcAsync(proc);

        public Task InsertTripleAsync(EntityTriple triple)
        {
            lock (_lock) { _triples.Add(triple); }
            return Task.CompletedTask;
        }

        #endregion

        #region 标签查询

        public Task<List<LongTermBizMemory>> QueryBizByTag(string userId, string tag)
        {
            lock (_lock)
            {
                var list = _biz.Values
                    .Where(b => b.Meta != null && b.Meta.UserId == userId
                                && b.Meta.Status == MemoryMetaStatus.Valid
                                && Contains(b.Meta.Tags, tag))
                    .Select(b => WithMeta(b, b.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        public Task<List<ReflectionMemory>> QueryReflectByTag(string userId, string tag)
        {
            lock (_lock)
            {
                var list = _reflect.Values
                    .Where(r => r.Meta != null && r.Meta.UserId == userId
                                && r.Meta.Status == MemoryMetaStatus.Valid
                                && Contains(r.Meta.Tags, tag))
                    .Select(r => WithMeta(r, r.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        #endregion

        #region MetaId 批量查询（向量召回后）

        public Task<List<LongTermBizMemory>> GetBizByMetaIds(List<string> metaIds)
        {
            lock (_lock)
            {
                var result = new List<LongTermBizMemory>();
                foreach (var s in metaIds ?? new())
                {
                    if (long.TryParse(s, out var mid) && _biz.TryGetValue(mid, out var b))
                        result.Add(WithMeta(b, mid));
                }
                return Task.FromResult(result);
            }
        }

        public Task<List<ReflectionMemory>> GetReflectByMetaIds(List<string> metaIds)
        {
            lock (_lock)
            {
                var result = new List<ReflectionMemory>();
                foreach (var s in metaIds ?? new())
                {
                    if (long.TryParse(s, out var mid) && _reflect.TryGetValue(mid, out var r))
                        result.Add(WithMeta(r, mid));
                }
                return Task.FromResult(result);
            }
        }

        public Task<List<ProcedureMemory>> GetProcByMetaIds(List<string> metaIds)
        {
            lock (_lock)
            {
                var result = new List<ProcedureMemory>();
                foreach (var s in metaIds ?? new())
                {
                    if (long.TryParse(s, out var mid) && _proc.TryGetValue(mid, out var p))
                        result.Add(WithMeta(p, mid));
                }
                return Task.FromResult(result);
            }
        }

        #endregion

        #region 纯SQL模糊检索（本地等价实现）

        public Task<List<LongTermBizMemory>> SearchBizBySql(string userId, string keyword, int top)
        {
            lock (_lock)
            {
                var list = _biz.Values
                    .Where(b => b.Meta != null && b.Meta.UserId == userId
                                && b.Meta.Status == MemoryMetaStatus.Valid
                                && Match(b.Summary, b.ChunkContent, b.Meta.Tags, keyword))
                    .OrderByDescending(b => b.Meta!.LastVisitTime)
                    .ThenByDescending(b => b.Meta!.Score)
                    .Take(top)
                    .Select(b => WithMeta(b, b.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        public Task<List<ReflectionMemory>> SearchReflectBySql(string userId, string keyword, int top)
        {
            lock (_lock)
            {
                // userId == "GLOBAL" 时只召回全局共享（忽略关键词，保证全局经验总能被取到）；
                // 否则召回本人 + 全局共享
                bool globalOnly = userId == "GLOBAL";
                var list = _reflect.Values
                    .Where(r => r.Meta != null && r.Meta.Status == MemoryMetaStatus.Valid
                                && (globalOnly ? r.Meta.IsGlobal == 1
                                               : (r.Meta.UserId == userId || r.Meta.IsGlobal == 1))
                                && (globalOnly || Match(r.ContextSummary, r.SuccessExp, r.Tags, keyword)))
                    .OrderByDescending(r => r.Meta!.IsGlobal == 1 ? 1 : 0)
                    .ThenByDescending(r => r.Meta!.LastVisitTime)
                    .ThenByDescending(r => r.Meta!.Score)
                    .Take(top)
                    .Select(r => WithMeta(r, r.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        public Task<List<ProcedureMemory>> SearchProcBySql(string userId, string keyword, int top)
        {
            lock (_lock)
            {
                var list = _proc.Values
                    .Where(p => p.Meta != null && p.Meta.UserId == userId
                                && p.Meta.Status == MemoryMetaStatus.Valid
                                && BigramHit(p.ProcName, p.StepContent, p.SceneTag, keyword))
                    .OrderByDescending(p => p.Meta!.LastVisitTime)
                    .ThenByDescending(p => p.Meta!.Score)
                    .Take(top)
                    .Select(p => WithMeta(p, p.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        #endregion

        #region 反思合并

        public Task<List<ReflectionMemory>> QuerySameTagReflection(string userId, string tags)
        {
            lock (_lock)
            {
                var list = _reflect.Values
                    .Where(r => r.Meta != null && r.Meta.UserId == userId
                                && r.Meta.Status == MemoryMetaStatus.Valid
                                && string.Equals(r.Meta.Tags, tags, StringComparison.Ordinal))
                    .Select(r => WithMeta(r, r.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        #endregion

        #region 更新元记忆

        public Task UpdateMetaScore(long metaId, int addScore, int addVisit)
        {
            lock (_lock)
            {
                if (_meta.TryGetValue(metaId, out var m))
                {
                    m.Score += addScore;
                    m.VisitCount += addVisit;
                    m.LastVisitTime = DateTime.Now;
                }
            }
            return Task.CompletedTask;
        }

        public Task MarkMetaInvalid(long metaId)
        {
            lock (_lock)
            {
                if (_meta.TryGetValue(metaId, out var m)) m.Status = MemoryMetaStatus.Invalid;
            }
            return Task.CompletedTask;
        }

        public Task UpdateMetaVectorId(long metaId, string vecId)
        {
            lock (_lock)
            {
                if (_meta.TryGetValue(metaId, out var m)) m.VectorIndexId = vecId;
            }
            return Task.CompletedTask;
        }

        public Task UpdateReflectStatus(long refId, ReflectionReuseStatus status)
        {
            lock (_lock)
            {
                var r = _reflect.Values.FirstOrDefault(x => x.RefId == refId);
                if (r != null) { r.ReuseStatus = status; r.UpdateTime = DateTime.Now; }
            }
            return Task.CompletedTask;
        }

        #endregion

        #region 定时维护

        public Task ArchiveLowScoreOrColdData(int minScore, DateTime coldDate)
        {
            lock (_lock)
            {
                foreach (var m in _meta.Values.Where(x => x.Status == MemoryMetaStatus.Valid
                                                           && (x.Score < minScore || x.LastVisitTime < coldDate)))
                {
                    m.Status = MemoryMetaStatus.Archive;
                }
            }
            return Task.CompletedTask;
        }

        public Task BatchMergeSameReflection()
        {
            // 本地实测：按 (userId,tags) 分组，把后续反思内容并入首条，标记其余为 Iterated
            lock (_lock)
            {
                var groups = _reflect.Values.GroupBy(r => (r.Meta?.UserId, r.Meta?.Tags));
                foreach (var g in groups)
                {
                    var ordered = g.OrderBy(x => x.RefId).ToList();
                    if (ordered.Count <= 1) continue;
                    var head = ordered[0];
                    foreach (var extra in ordered.Skip(1))
                    {
                        head.SuccessExp += "【合并补充】" + extra.SuccessExp;
                        head.ProblemReason += "【合并补充】" + extra.ProblemReason;
                        head.OptimizePlan += "【合并补充】" + extra.OptimizePlan;
                        extra.ReuseStatus = ReflectionReuseStatus.Iterated;
                    }
                }
            }
            return Task.CompletedTask;
        }

        public Task BatchMergeBizMemory()
        {
            lock (_lock)
            {
                var groups = _biz.Values.GroupBy(b => (b.Meta?.UserId, b.Meta?.Tags));
                foreach (var g in groups)
                {
                    var ordered = g.OrderBy(x => x.MetaId).ToList();
                    if (ordered.Count <= 1) continue;
                    var head = ordered[0];
                    foreach (var extra in ordered.Skip(1))
                        head.Summary += "【合并】" + extra.Summary;
                }
            }
            return Task.CompletedTask;
        }

        #endregion

        #region 程序记忆

        public Task IncreaseProcUseCount(long procId)
        {
            lock (_lock)
            {
                var p = _proc.Values.FirstOrDefault(x => x.ProcId == procId);
                if (p != null) p.UsedCount++;
            }
            return Task.CompletedTask;
        }

        #endregion

        #region 梦境：当日数据

        public Task<List<LongTermBizMemory>> GetDayBizAsync(DateTime day)
        {
            lock (_lock)
            {
                var list = _biz.Values
                    .Where(b => b.Meta != null && b.Meta.Status == MemoryMetaStatus.Valid
                                && b.Meta.EventTime.Date == day.Date)
                    .OrderBy(b => b.Meta!.EventTime)
                    .Select(b => WithMeta(b, b.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        public Task<List<ReflectionMemory>> GetDayRefAsync(DateTime day)
        {
            lock (_lock)
            {
                var list = _reflect.Values
                    .Where(r => r.Meta != null && r.Meta.Status == MemoryMetaStatus.Valid
                                && r.Meta.EventTime.Date == day.Date)
                    .OrderBy(r => r.Meta!.EventTime)
                    .Select(r => WithMeta(r, r.MetaId))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        #endregion

        #region 实体三元组

        public Task<List<EntityTriple>> QueryTripleAsync(string userId, string keyword)
        {
            lock (_lock)
            {
                var list = _triples
                    .Where(t => (string.IsNullOrEmpty(userId) || t.UserId == userId)
                                && (Contains(t.Head, keyword) || Contains(t.Relation, keyword) || Contains(t.Tail, keyword)))
                    .ToList();
                return Task.FromResult(list);
            }
        }

        #endregion

        #region 落盘 / 统计（Demo 用）

        public async Task SaveToFileAsync(string path)
        {
            Snapshot snap;
            lock (_lock)
            {
                snap = new Snapshot
                {
                    Meta = _meta.Values.ToList(),
                    Biz = _biz.Values.ToList(),
                    Reflect = _reflect.Values.ToList(),
                    Proc = _proc.Values.ToList(),
                    Triples = _triples.ToList(),
                    MetaSeq = _metaSeq, RefSeq = _refSeq
                };
            }
            var json = JsonSerializer.Serialize(snap, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            await File.WriteAllTextAsync(path, json);
        }

        public (int meta, int biz, int reflect, int proc, int triples) Stats()
        {
            lock (_lock) { return (_meta.Count, _biz.Count, _reflect.Count, _proc.Count, _triples.Count); }
        }

        private static bool Contains(string? src, string? kw) =>
            !string.IsNullOrEmpty(src) && !string.IsNullOrEmpty(kw) &&
            src.Contains(kw, StringComparison.OrdinalIgnoreCase);

        private static bool Match(string? a, string? b, string? c, string kw) =>
            Contains(a, kw) || Contains(b, kw) || Contains(c, kw);

        /// <summary>中文 bigram 命中：query 中任意相邻两字在目标文本出现即视为相关（解决整串 Contains 失配）。</summary>
        private static bool BigramHit(string? a, string? b, string? c, string kw)
        {
            if (string.IsNullOrWhiteSpace(kw)) return false;
            for (int i = 0; i + 2 <= kw.Length; i++)
            {
                var g = kw.Substring(i, 2);
                if ((a != null && a.Contains(g)) || (b != null && b.Contains(g)) || (c != null && c.Contains(g)))
                    return true;
            }
            return false;
        }

        private MemoryMeta? ResolveMeta(long metaId) =>
            _meta.TryGetValue(metaId, out var m) ? m : null;

        private LongTermBizMemory WithMeta(LongTermBizMemory b, long metaId)
        {
            b.Meta ??= ResolveMeta(metaId)!;
            return b;
        }

        private ReflectionMemory WithMeta(ReflectionMemory r, long metaId)
        {
            r.Meta ??= ResolveMeta(metaId)!;
            return r;
        }

        private ProcedureMemory WithMeta(ProcedureMemory p, long metaId)
        {
            p.Meta ??= ResolveMeta(metaId)!;
            return p;
        }

        private class Snapshot
        {
            public List<MemoryMeta> Meta { get; set; } = new();
            public List<LongTermBizMemory> Biz { get; set; } = new();
            public List<ReflectionMemory> Reflect { get; set; } = new();
            public List<ProcedureMemory> Proc { get; set; } = new();
            public List<EntityTriple> Triples { get; set; } = new();
            public long MetaSeq { get; set; }
            public long RefSeq { get; set; }
            public long ProcSeq { get; set; }
        }
        #endregion
    }
}
