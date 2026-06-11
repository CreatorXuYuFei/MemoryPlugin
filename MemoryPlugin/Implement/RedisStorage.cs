using StackExchange.Redis;
using static MemoryPlugin.Storage.Base;
using IDatabase = StackExchange.Redis.IDatabase;

namespace MemoryPlugin.Implement
{
    public class RedisStorage : IRedisStorage
    {
        private readonly IConnectionMultiplexer _redisConn;
        private readonly IDatabase _db;

        /// <summary>配置从构造传入连接串，DI注入配置</summary>
        public RedisStorage(string connStr = "127.0.0.1:6379,defaultDatabase=0")
        {
            _redisConn = ConnectionMultiplexer.Connect(connStr);
            _db = _redisConn.GetDatabase();
        }

        public async Task ListPushAsync(string key, string value)
        {
            await _db.ListRightPushAsync(key, value);
        }

        public async Task<List<string>> ListGetAllAsync(string key)
        {
            var arr = await _db.ListRangeAsync(key);
            return arr.Select(x => x.ToString()).ToList();
        }

        public async Task KeyExpireAsync(string key, TimeSpan ttl)
        {
            await _db.KeyExpireAsync(key, ttl);
        }

        public async Task DeleteKeyAsync(string key)
        {
            await _db.KeyDeleteAsync(key);
        }
    }
}
