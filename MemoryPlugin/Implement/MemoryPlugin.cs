using MemoryPlugin.Core.Entities;
using MemoryPlugin.Core.Enums;
using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.Implement
{
    public class MemoryPlugin : IMemoryPlugin
    {
        private readonly ISensoryMemory _sensory;
        private readonly IWorkingMemory _working;
        private readonly ILongTermBizMemory _longBiz;
        private readonly IReflectionMemory _reflectMem;
        private readonly IMemoryRetriever _retriever;
        private readonly IMemoryMerger _merger;
        private readonly IMemoryWriter _writer;
        private readonly IReflectionEngine _reflectEngine;

        public MemoryPlugin(
            ISensoryMemory sensory,
            IWorkingMemory working,
            ILongTermBizMemory longBiz,
            IReflectionMemory reflectMem,
            IMemoryRetriever retriever,
            IMemoryMerger merger,
            IMemoryWriter writer,
            IReflectionEngine reflectEngine)
        {
            _sensory = sensory;
            _working = working;
            _longBiz = longBiz;
            _reflectMem = reflectMem;
            _retriever = retriever;
            _merger = merger;
            _writer = writer;
            _reflectEngine = reflectEngine;
        }

        public async Task AddMessageAsync(string userId, string sessionId, string role, string content, string? taskId = null)
        {
            //1.入感知缓冲
            _sensory.Push(content);
            //2.写入工作记忆
            var msg = new ChatMessage { Role = role, Content = content };
            await _working.AppendMsgAsync(userId, sessionId, msg);
            //3.异步落地长期（丢入后台队列不阻塞）
            _ = Task.Run(async () => await _writer.AutoPersistAsync(userId, sessionId, content, taskId));
        }

        public async Task<List<ChatMessage>> GetMergeContextAsync(string userId, string sessionId, string query)
        {
            //1.取当前工作记忆
            var workCtx = await _working.GetAllMsgAsync(userId, sessionId);
            //2.多路召回长期+反思
            var (bizList, reflectList) = await _retriever.MultiRetrieveAsync(userId, query);
            //3.融合拼装上下文
            var mergeResult = _merger.Merge(workCtx, bizList, reflectList, maxTokenLimit: 8000);
            return mergeResult;
        }

        public async Task ClearSessionAsync(string userId, string sessionId)
        {
            await _working.ClearAsync(userId, sessionId);
            _sensory.Clear();
        }

        public async Task<ReflectionMemory> TriggerReflectionAsync(string userId, string sessionId, string? taskId, ReflectTriggerType type)
        {
            var reflectData = await _reflectEngine.BuildReflectionAsync(userId, sessionId, taskId, type);
            //落地反思记忆
            await _writer.AutoPersistAsync(userId, sessionId, "", taskId, isReflect: true, reflectData);
            return reflectData;
        }

        public async Task<List<ReflectionMemory>> SearchReflectionAsync(string query, string userId, int topK = 3)
        {
            return await _reflectMem.SearchAsync(userId, query, topK);
        }
    }
}
