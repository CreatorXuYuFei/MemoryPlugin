using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    public interface IProcedureMemory
    {
        Task SaveAsync(MemoryMeta meta, ProcedureMemory data);
        Task<List<ProcedureMemory>> SearchProc(string userId, string query, int topK);
        Task IncUsed(long procId);
    }
}
