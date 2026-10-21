using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Local
{
    /// <summary>本地内存版工作记忆存储（替代 Redis），数据存进程内字典。</summary>
    public class LocalRedis : IRedisStorage
    {
        private readonly object _lock = new();
        private readonly Dictionary<string, List<string>> _lists = new();
        private readonly Dictionary<string, DateTime> _expireAt = new();

        public Task ListPushAsync(string key, string value)
        {
            lock (_lock)
            {
                if (!_lists.TryGetValue(key, out var list))
                {
                    list = new List<string>();
                    _lists[key] = list;
                }
                list.Add(value);
            }
            return Task.CompletedTask;
        }

        public Task<List<string>> ListGetAllAsync(string key)
        {
            lock (_lock)
            {
                if (_expireAt.TryGetValue(key, out var exp) && DateTime.Now > exp)
                    return Task.FromResult(new List<string>());
                return Task.FromResult(_lists.TryGetValue(key, out var list) ? new List<string>(list) : new List<string>());
            }
        }

        public Task KeyExpireAsync(string key, TimeSpan ttl)
        {
            lock (_lock) { _expireAt[key] = DateTime.Now.Add(ttl); }
            return Task.CompletedTask;
        }

        public Task DeleteKeyAsync(string key)
        {
            lock (_lock)
            {
                _lists.Remove(key);
                _expireAt.Remove(key);
            }
            return Task.CompletedTask;
        }
    }
}
