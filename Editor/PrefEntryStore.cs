using System.Collections.Generic;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Owns the canonical entry list and its O(1) key lookup dictionary.
    /// All mutations MUST go through these helpers to keep the dictionary in sync.
    /// </summary>
    internal class PrefStore
    {
        private readonly List<PrefEntry>               _entries    = new List<PrefEntry>();
        private readonly Dictionary<string, PrefEntry> _entryByKey = new Dictionary<string, PrefEntry>(System.StringComparer.Ordinal);

        /// <summary>Read-only view of all entries.</summary>
        public IReadOnlyList<PrefEntry> Entries => _entries;

        /// <summary>Read-only view of the key-to-entry dictionary.</summary>
        public IReadOnlyDictionary<string, PrefEntry> EntryByKey => _entryByKey;

        public event System.Action OnChanged;

        /// <summary>Adds a new entry and notifies listeners.</summary>
        public void Add(PrefEntry entry)
        {
            _entries.Add(entry);
            _entryByKey[entry.Key] = entry;
            OnChanged?.Invoke();
        }

        /// <summary>Removes a specific entry and notifies listeners.</summary>
        public void Remove(PrefEntry entry)
        {
            _entries.Remove(entry);
            _entryByKey.Remove(entry.Key);
            OnChanged?.Invoke();
        }

        /// <summary>Removes all entries whose key matches and notifies listeners.</summary>
        public void RemoveKey(string key)
        {
            _entries.RemoveAll(e => e.Key == key);
            _entryByKey.Remove(key);
            OnChanged?.Invoke();
        }

        /// <summary>Clears all entries and notifies listeners.</summary>
        public void Clear()
        {
            _entries.Clear();
            _entryByKey.Clear();
            OnChanged?.Invoke();
        }

        /// <summary>O(1) lookup by key. Returns null when not found.</summary>
        public PrefEntry Find(string key) =>
            _entryByKey.TryGetValue(key, out var e) ? e : null;

        /// <summary>
        /// Updates the dictionary key after an in-place rename.
        /// Must be called after <c>entry.Key</c> has already been set to the new key.
        /// </summary>
        public void UpdateKey(PrefEntry entry, string oldKey)
        {
            _entryByKey.Remove(oldKey);
            _entryByKey[entry.Key] = entry;
        }

        /// <summary>Sorts entries in-place using the given comparison.</summary>
        public void Sort(System.Comparison<PrefEntry> comparison) => _entries.Sort(comparison);
    }
}
