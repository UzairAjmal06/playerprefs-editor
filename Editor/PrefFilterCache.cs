using System.Collections.Generic;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Owns the filtered entry view. Rebuilds lazily only when the source store changes
    /// or the search query / type filter changes.
    /// </summary>
    internal class PrefFilterCache
    {
        private static readonly string[] HiddenKeyPrefixes = { "unity" };

        private readonly PrefStore       _store;
        private readonly List<PrefEntry> _filtered = new List<PrefEntry>();

        private bool      _dirty      = true;
        private string    _lastQuery  = string.Empty;
        private PrefType? _lastFilter;

        public IReadOnlyList<PrefEntry> Filtered => _filtered;

        public PrefFilterCache(PrefStore store)
        {
            _store = store;
            _store.OnChanged += Invalidate;
        }

        /// <summary>Marks the cache as stale.</summary>
        public void Invalidate() => _dirty = true;

        /// <summary>Rebuilds the filtered list if stale or if query/type changed.</summary>
        public void Ensure(string query, PrefType? typeFilter)
        {
            bool queryChanged  = _lastQuery  != query;
            bool filterChanged = _lastFilter != typeFilter;
            if (!_dirty && !queryChanged && !filterChanged) return;

            _filtered.Clear();
            foreach (var e in _store.Entries)
                if (Passes(e, query, typeFilter)) _filtered.Add(e);

            _lastQuery  = query;
            _lastFilter = typeFilter;
            _dirty      = false;
        }

        /// <summary>Returns true if the given key should be hidden from the editor.</summary>
        public static bool IsHiddenKey(string key)
        {
            foreach (var p in HiddenKeyPrefixes)
                if (key.StartsWith(p, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static bool Passes(PrefEntry entry, string query, PrefType? typeFilter)
        {
            if (IsHiddenKey(entry.Key)) return false;
            if (typeFilter.HasValue && entry.Type != typeFilter.Value) return false;
            if (string.IsNullOrWhiteSpace(query)) return true;
            return entry.Key.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
                || entry.RawValue.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
