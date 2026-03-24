using System.Text;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Caches footer stats (key count, selected count, estimated byte size).
    /// Recomputes in a single pass only when the store signals a change.
    /// </summary>
    internal class PrefStatsCache
    {
        private readonly PrefStore _store;

        private bool _dirty   = true;
        public  int  KeyCount { get; private set; }
        public  int  SelCount { get; private set; }
        public  long ByteSize { get; private set; }

        public PrefStatsCache(PrefStore store)
        {
            _store = store;
            _store.OnChanged += Invalidate;
        }

        /// <summary>Marks stats as stale. Also call on selection toggles that don't mutate the store.</summary>
        public void Invalidate() => _dirty = true;

        /// <summary>Recomputes stats when stale.</summary>
        public void Ensure()
        {
            if (!_dirty) return;

            int  keys  = 0;
            int  sel   = 0;
            long bytes = 0;

            foreach (var e in _store.Entries)
            {
                if (PrefFilterCache.IsHiddenKey(e.Key)) continue;
                keys++;
                if (e.IsSelected) sel++;
                bytes += Encoding.UTF8.GetByteCount(e.Key);
                bytes += e.Type switch
                {
                    PrefType.Int   => 4L,
                    PrefType.Float => 4L,
                    _              => Encoding.UTF8.GetByteCount(e.RawValue),
                };
            }

            KeyCount = keys;
            SelCount = sel;
            ByteSize = bytes;
            _dirty   = false;
        }
    }
}
