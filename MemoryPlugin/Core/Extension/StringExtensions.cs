namespace MemoryPlugin.Core.Extension
{
    public static class StringExtensions
    {
        public static bool Contains(this string source, IEnumerable<string> keywords)
        {
            foreach (var kw in keywords)
            {
                if (source.Contains(kw))
                    return true;
            }
            return false;
        }
    }
}
