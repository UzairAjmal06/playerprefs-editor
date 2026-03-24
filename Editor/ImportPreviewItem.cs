namespace PlayerPrefsEditor.Window
{
    /// <summary>Classification of one imported key relative to the live entry list.</summary>
    internal enum ImportStatus
    {
        /// <summary>Key does not exist in the current store — will be created.</summary>
        New,

        /// <summary>Key exists with the same type but a different value.</summary>
        Changed,

        /// <summary>Key exists with a different type (and possibly a different value).</summary>
        TypeChanged,

        /// <summary>Key exists with identical type and value — no write needed.</summary>
        Unchanged,

        /// <summary>Key is blank or otherwise invalid — cannot be committed.</summary>
        Skipped,
    }

    /// <summary>
    /// One row in the import preview panel. Holds the incoming data, the existing data for
    /// diff display, the computed status, and the user's commit toggle.
    /// </summary>
    internal class ImportPreviewItem
    {
        /// <summary>Whether the user has opted this row in for commit. Starts false for Unchanged/Skipped.</summary>
        public bool         Checked = true;

        public ImportStatus Status;
        public string       Key;
        public string       IncomingValue;
        public PrefType     IncomingType;

        /// <summary>Existing raw value. Null when Status == New.</summary>
        public string       ExistingValue;

        /// <summary>Meaningful only when Status is Changed or TypeChanged.</summary>
        public PrefType     ExistingType;
    }
}
