using System.Collections.Concurrent;
using MemoryPlugin.Core.Interface;

namespace MemoryPlugin.Implement
{
    public class SensoryMemoryImpl : ISensoryMemory
    {
        //环形缓冲内存队列
        private readonly ConcurrentQueue<string> _queue = new();
        private const int MaxBufferCount = 50;

        public void Push(string rawInput)
        {
            if (_queue.Count >= MaxBufferCount)
                _queue.TryDequeue(out _);
            _queue.Enqueue(rawInput);
        }

        public List<string> GetValidData()
        {
            //简易过滤空、全空白内容
            return _queue.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        }

        public void Clear()
        {
            _queue.Clear();
        }
    }
}
