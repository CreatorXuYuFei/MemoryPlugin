using MemoryPlugin.Core.Entities;

namespace MemoryPlugin.Core.Interface
{
    /// <summary>记忆编码：清洗、切块、摘要、实体抽取、向量化</summary>
    public interface IMemoryEncoder
    {
        /// <returns>(摘要,切块文本,实体数组,embedding向量)</returns>
        Task<(string summary, string chunk, string entityJson, float[] embedding)> EncodeAsync(string rawText);

        //IMemoryEncoder
        /// <summary>检测新文本是否和用户历史事实冲突，返回冲突标签/实体</summary>
        Task<List<string>> CheckConflictAsync(string newText, string userId);

        /// <summary>记忆打分0~10</summary>
        int CalcScore(string content);

        /// <summary>从文本中抽取实体三元组（主体-关系-客体）</summary>
        Task<List<EntityTriple>> ExtractEntityTripleAsync(string text, string userId);
    }
}
