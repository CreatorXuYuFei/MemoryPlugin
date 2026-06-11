using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Interface;
using MemoryPlugin.Core.Options;
using static MemoryPlugin.Storage.Base;

namespace MemoryPlugin.Implement
{
    public class WorkingMemoryRedis : IWorkingMemory
    {
        private readonly IRedisStorage _redis;
        private readonly IMemoryEncoder _encoder;
        private readonly MemoryConfig _opt;
        private const string KeyPrefix = "wm:{0}:{1}";
        ///会话超时12小时TTL
        private readonly TimeSpan _sessionTtl = TimeSpan.FromHours(12);

        public WorkingMemoryRedis(IRedisStorage redis, IMemoryEncoder encoder, IOptions<MemoryConfig> opt)
        {
            _redis = redis;
            _encoder = encoder;
            _opt = opt.Value;
        }

        private string GetKey(string userId, string sessionId)
            => string.Format(KeyPrefix, userId, sessionId);

        public async Task AppendMsgAsync(string userId, string sessionId, ChatMessage msg)
        {
            var key = GetKey(userId, sessionId);
            var json = JsonConvert.SerializeObject(msg);
            await _redis.ListPushAsync(key, json);
            await _redis.KeyExpireAsync(key, _sessionTtl);

            //新增后自动裁剪上下文
            await TrimContextAsync(userId, sessionId, _opt.WorkingMaxKeepRound);
        }

        public async Task<List<ChatMessage>> GetAllMsgAsync(string userId, string sessionId)
        {
            var key = GetKey(userId, sessionId);
            var listStr = await _redis.ListGetAllAsync(key);
            var res = new List<ChatMessage>();
            foreach (var s in listStr)
            {
                if (JsonConvert.DeserializeObject<ChatMessage>(s) is ChatMessage m)
                    res.Add(m);
            }
            return res;
        }

        public async Task TrimContextAsync(string userId, string sessionId, int maxKeepRound)
        {
            var allMsg = await GetAllMsgAsync(userId, sessionId);
            if (allMsg.Count <= maxKeepRound) return;

            //方案：末尾保留N轮完整，前面历史做摘要压缩
            var keep = allMsg.TakeLast(maxKeepRound).ToList();
            var oldMsgs = allMsg.SkipLast(maxKeepRound).ToList();
            var oldText = string.Join("\n", oldMsgs.Select(x => $"{x.Role}:{x.Content}"));
            var summary = await _encoder.EncodeAsync(oldText);

            var newCtx = new List<ChatMessage>
        {
            new ChatMessage{Role = "system", Content = $"【历史对话摘要】{summary.summary}"}
        };
            newCtx.AddRange(keep);

            //清空原Redis，重新写入
            var key = GetKey(userId, sessionId);
            await _redis.DeleteKeyAsync(key);
            foreach (var item in newCtx)
            {
                var json = JsonConvert.SerializeObject(item);
                await _redis.ListPushAsync(key, json);
            }
            await _redis.KeyExpireAsync(key, _sessionTtl);
        }

        public async Task ClearAsync(string userId, string sessionId)
        {
            var key = GetKey(userId, sessionId);
            await _redis.DeleteKeyAsync(key);
        }
    }
}
