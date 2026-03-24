using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Handles JSON export, import parsing, and import commit.
    /// Export uses JsonUtility for correct escaping of all control characters.
    /// Import builds a preview list; nothing is written until CommitImport is called.
    /// </summary>
    internal class PrefJsonIO
    {
        private readonly PrefStore          _store;
        private readonly PrefUndoController _undo;

        public event System.Action<string, bool> OnStatusChanged;

        public PrefJsonIO(PrefStore store, PrefUndoController undo)
        {
            _store = store;
            _undo  = undo;
        }

        /// <summary>Exports all currently visible prefs to a .json file chosen by the user.</summary>
        public void ExportJson(IReadOnlyList<PrefEntry> visible)
        {
            var path = EditorUtility.SaveFilePanel(
                "Export PlayerPrefs", "",
                $"playerprefs_{PlayerSettings.productName}", "json");
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                var items = new PrefExportItem[visible.Count];
                for (int i = 0; i < visible.Count; i++)
                    items[i] = new PrefExportItem { key = visible[i].Key, type = visible[i].Type.ToString(), value = visible[i].RawValue };

                var wrapper = new PrefExportWrapper
                {
                    product  = PlayerSettings.productName,
                    exported = DateTime.UtcNow.ToString("O"),
                    prefs    = items,
                };

                File.WriteAllText(path, JsonUtility.ToJson(wrapper, prettyPrint: true), Encoding.UTF8);
                OnStatusChanged?.Invoke($"✓  Exported {visible.Count} pref(s) → {Path.GetFileName(path)}", false);
            }
            catch (Exception ex) { OnStatusChanged?.Invoke($"Export error: {ex.Message}", true); }
        }

        /// <summary>
        /// Parses the chosen JSON file and classifies every key against the live store.
        /// Returns a preview list, or null on cancel/error (fires OnStatusChanged on error).
        /// </summary>
        public List<ImportPreviewItem> BuildImportPreview(out string sourceFileName)
        {
            sourceFileName = null;
            var path = EditorUtility.OpenFilePanel("Import PlayerPrefs", "", "json");
            if (string.IsNullOrEmpty(path)) return null;

            try
            {
                var json    = File.ReadAllText(path, Encoding.UTF8);
                var wrapper = JsonUtility.FromJson<PrefExportWrapper>(json);
                if (wrapper?.prefs == null)
                { OnStatusChanged?.Invoke("Invalid JSON format.", true); return null; }

                sourceFileName = Path.GetFileName(path);
                var preview    = new List<ImportPreviewItem>(wrapper.prefs.Length);

                foreach (var item in wrapper.prefs)
                {
                    bool invalidKey = string.IsNullOrWhiteSpace(item.key);
                    PrefType inType = item.type switch
                    {
                        "Int"   => PrefType.Int,
                        "Float" => PrefType.Float,
                        _       => PrefType.String,
                    };

                    ImportStatus status;
                    string       existingValue = null;
                    PrefType     existingType  = PrefType.String;

                    if (invalidKey)
                    {
                        status = ImportStatus.Skipped;
                    }
                    else if (_store.EntryByKey.TryGetValue(item.key, out var existing))
                    {
                        existingType  = existing.Type;
                        existingValue = existing.RawValue;
                        bool typeMatch  = existing.Type == inType;
                        bool valueMatch = existing.RawValue == item.value;
                        status = !typeMatch  ? ImportStatus.TypeChanged
                               : !valueMatch ? ImportStatus.Changed
                                             : ImportStatus.Unchanged;
                    }
                    else
                    {
                        status = ImportStatus.New;
                    }

                    preview.Add(new ImportPreviewItem
                    {
                        Checked       = status != ImportStatus.Unchanged && status != ImportStatus.Skipped,
                        Status        = status,
                        Key           = invalidKey ? "(empty key)" : item.key,
                        IncomingValue = item.value ?? string.Empty,
                        IncomingType  = inType,
                        ExistingValue = existingValue,
                        ExistingType  = existingType,
                    });
                }

                return preview;
            }
            catch (Exception ex) { OnStatusChanged?.Invoke($"Import error: {ex.Message}", true); return null; }
        }

        /// <summary>Writes all checked, non-Skipped preview items to PlayerPrefs. Returns count written.</summary>
        public int CommitImport(List<ImportPreviewItem> preview, string sourceFileName)
        {
            var bulkSet = new List<(string Key, string OldRaw, PrefType OldType, string NewRaw, PrefType NewType)>();
            int count   = 0;

            foreach (var item in preview)
            {
                if (!item.Checked || item.Status == ImportStatus.Skipped || item.Status == ImportStatus.Unchanged)
                    continue;

                PrefPlatformLoader.ApplyPrefWrite(item.Key, item.IncomingValue, item.IncomingType);
                bulkSet.Add((item.Key, item.ExistingValue, item.ExistingType, item.IncomingValue, item.IncomingType));

                if (_store.EntryByKey.TryGetValue(item.Key, out var existing))
                {
                    existing.RawValue = item.IncomingValue;
                    existing.Type     = item.IncomingType;
                    existing.IsDirty  = false;
                }
                else
                {
                    _store.Add(new PrefEntry { Key = item.Key, RawValue = item.IncomingValue, Type = item.IncomingType });
                }
                count++;
            }

            if (count > 0)
            {
                PlayerPrefs.Save();
                _undo.Push(new UndoRecord { Action = UndoRecord.Op.BulkSet, BulkSet = bulkSet });
            }

            OnStatusChanged?.Invoke(count > 0
                ? $"✓  Imported {count} pref(s) from {sourceFileName}"
                : "Import cancelled — nothing written.", false);

            return count;
        }
    }
}
