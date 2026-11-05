using System.Collections.Generic;

namespace LongMemory
{
    /// <summary>History of the world as Old Mumu tells it. Read back to the player at the end.</summary>
    public sealed class Chronicle
    {
        readonly List<string> _entries = new List<string>();
        public IReadOnlyList<string> Entries => _entries;
        public void Write(string entry) => _entries.Add(entry);
    }
}
