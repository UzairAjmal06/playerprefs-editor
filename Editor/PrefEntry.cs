using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>Supported PlayerPrefs value types.</summary>
    internal enum PrefType { String, Int, Float }

    /// <summary>Which column is currently driving the sort order.</summary>
    internal enum SortColumn { None, Key, Type }

    /// <summary>One live PlayerPrefs key/value pair tracked by the editor.</summary>
    internal class PrefEntry
    {
        public string   Key;
        public string   RawValue;
        public PrefType Type;
        public bool     IsDirty;
        public bool     IsSelected;
        public bool     IsRenaming;
        public string   RenameBuffer;
        public bool     IsValid = true;
    }

    /// <summary>Immutable snapshot of a single editor operation used by undo/redo.</summary>
    internal class UndoRecord
    {
        public enum Op { Set, Add, Delete, BulkDelete, Rename, BulkSet }

        public Op      Action;
        public string  Key;
        public string  OldKey;        // Rename: the key before rename
        public string  OldRawValue;   // null = key did not exist before
        public string  NewRawValue;
        public PrefType OldType;
        public PrefType NewType;

        public List<(string Key, string RawValue, PrefType Type)>                                    Bulk;
        public List<(string Key, string OldRaw, PrefType OldType, string NewRaw, PrefType NewType)>  BulkSet;
    }

    /// <summary>Root JSON wrapper written by ExportJson and read by ImportJson.</summary>
    [Serializable]
    internal class PrefExportWrapper
    {
        public string          product;
        public string          exported;
        public PrefExportItem[] prefs;
    }

    /// <summary>One key/type/value row inside the export JSON.</summary>
    [Serializable]
    internal class PrefExportItem
    {
        public string key;
        public string type;
        public string value;
    }
}
