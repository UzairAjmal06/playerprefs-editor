using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Full-featured Editor window for viewing and editing all saved PlayerPrefs entries.
    /// Open via Tools > PlayerPrefs Editor.
    ///
    /// Service classes:
    ///   PrefStore            — canonical entry list + O(1) key dictionary
    ///   PrefFilterCache      — search/type filter cache
    ///   PrefStatsCache       — footer stats cache (key count, selected, byte size)
    ///   PrefUndoController   — undo/redo stacks and record application
    ///   PrefPlatformLoader   — platform-specific loader (Windows registry / macOS plist)
    ///   PrefJsonIO           — JSON export, import preview, import commit
    ///   PrefWindowStyles     — colour palette, textures, GUIStyles
    ///   PrefWindowRenderer   — layout constants and all Draw* methods
    /// </summary>
    public class PlayerPrefsEditorWindow : EditorWindow
    {
        // ── Service objects ──────────────────────────────────────────────────────

        private PrefStore           _store;
        private PrefFilterCache     _filterCache;
        private PrefStatsCache      _statsCache;
        private PrefUndoController  _undo;
        private PrefJsonIO          _jsonIO;
        private PrefWindowStyles    _styles;
        private PrefWindowRenderer  _renderer;

        // ── UI state ─────────────────────────────────────────────────────────────

        private Vector2    _scroll;
        private int        _hoveredRow  = -1;
        private bool       _isLocked;
        private string     _searchQuery = string.Empty;
        private PrefType?  _typeFilter;
        private SortColumn _sortColumn  = SortColumn.None;
        private bool       _sortAsc     = true;

        // ── Add-new-pref form state ───────────────────────────────────────────────

        private string   _newKey        = string.Empty;
        private string   _newValue      = string.Empty;
        private PrefType _newType       = PrefType.String;
        private string   _newKeyError   = string.Empty;
        private string   _newValueError = string.Empty;

        // ── Import preview state ──────────────────────────────────────────────────

        private List<ImportPreviewItem> _importPreview;
        private string                  _importPreviewSource;
        private Vector2                 _importPreviewScroll;

        // ── Status bar ────────────────────────────────────────────────────────────

        private string _statusMsg   = string.Empty;
        private bool   _statusIsErr;
        private double _statusExpiry;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        [MenuItem("Tools/PlayerPrefs Editor")]
        private static void Open()
        {
            var w = GetWindow<PlayerPrefsEditorWindow>("PlayerPrefs Editor");
            w.minSize = new Vector2(440f, 360f);
            w.wantsMouseMove = true;
            w.InitServices();
            w.Refresh();
        }

        private void OnEnable()
        {
            InitServices();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        private void OnDestroy() => _styles?.Dispose();

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode ||
                state == PlayModeStateChange.EnteredEditMode)
            {
                _styles?.Dispose();
                _styles   = null;
                _renderer = null;
                Refresh();
                SetStatus($"Auto-refreshed on {state}.");
            }
        }

        private void InitServices()
        {
            if (_store != null) return;

            _store       = new PrefStore();
            _filterCache = new PrefFilterCache(_store);
            _statsCache  = new PrefStatsCache(_store);
            _undo        = new PrefUndoController(_store);
            _jsonIO      = new PrefJsonIO(_store, _undo);

            _undo.OnStatusChanged   += msg       => SetStatus(msg);
            _jsonIO.OnStatusChanged += (msg, err) => SetStatus(msg, err);
        }

        // ── OnGUI ─────────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            EnsureStyles();
            HandleKeyboard();

            _filterCache.Ensure(_searchQuery, _typeFilter);
            _statsCache.Ensure();

            bool  isMouseMove = Event.current.type == EventType.MouseMove;
            int   hoverBefore = _hoveredRow;
            float w           = position.width;

            if (_importPreview != null)
            {
                var action = _renderer.DrawImportPreview(w, position.height,
                    _importPreview, _importPreviewSource, ref _importPreviewScroll);

                if (action == ImportPreviewAction.Cancel)
                {
                    _importPreview = null;
                    SetStatus("Import cancelled.");
                }
                else if (action == ImportPreviewAction.Commit)
                {
                    _jsonIO.CommitImport(_importPreview, _importPreviewSource);
                    _importPreview = null;
                    if (_sortColumn != SortColumn.None) ApplySort();
                    else _filterCache.Invalidate();
                }
                return;
            }

            _renderer.ComputeLayout(w);

            float y = 0f;
            y = _renderer.DrawHeader(y, w,
                _filterCache.Filtered.Count,
                _statsCache.SelCount,
                PlayerSettings.productName,
                _isLocked);

            y = _renderer.DrawToolbar(y, w,
                ref _searchQuery,
                _isLocked,
                _statsCache.SelCount,
                _undo.UndoCount,
                _undo.RedoCount,
                onRefresh:        Refresh,
                onDeleteAll:      DeleteAll,
                onDeleteSelected: DeleteSelected,
                onToggleLock:     () => _isLocked = !_isLocked,
                onUndo:           PerformUndo,
                onRedo:           PerformRedo,
                onExport:         ExportJson,
                onImport:         ImportJson);

            y = _renderer.DrawFilterBar(y, w,
                ref _typeFilter,
                _filterCache.Filtered,
                _store.Entries,
                _statsCache.Invalidate);

            y = _renderer.DrawColumnHeaders(y, w,
                _sortColumn, _sortAsc,
                col =>
                {
                    if (_sortColumn == col) _sortAsc = !_sortAsc;
                    else { _sortColumn = col; _sortAsc = true; }
                    ApplySort();
                });

            var entriesResult = _renderer.DrawEntries(y, w, position,
                _filterCache.Filtered,
                ref _scroll,
                ref _hoveredRow,
                _isLocked,
                _statsCache.Invalidate,
                _filterCache.Invalidate);

            HandleEntriesResult(entriesResult);

            var addResult = _renderer.DrawAddNewPanel(w, position.height,
                ref _newKey, ref _newValue, ref _newType,
                ref _newKeyError, ref _newValueError,
                _isLocked,
                ValidateNewPrefKey,
                PrefWindowRenderer.ValidateNewPrefValue);

            if (addResult.Add) AddNewPref();

            _renderer.DrawFooter(w, position.height,
                _statusMsg, _statusIsErr, _statusExpiry,
                _undo.UndoCount,
                _statsCache.KeyCount,
                _statsCache.ByteSize);

            if (isMouseMove && _hoveredRow != hoverBefore)
                Repaint();
        }

        // ── Keyboard shortcuts ────────────────────────────────────────────────────

        private void HandleKeyboard()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            bool ctrl = e.control || e.command;

            if      (ctrl && e.keyCode == KeyCode.Z) { PerformUndo(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.Y) { PerformRedo(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.E) { ExportJson();  e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.I) { ImportJson();  e.Use(); }
        }

        // ── Style / defaults init ─────────────────────────────────────────────────

        private void EnsureStyles()
        {
            if (_styles == null)
            {
                _styles   = new PrefWindowStyles();
                _renderer = new PrefWindowRenderer(_styles);
            }
            _styles.Ensure();
        }

        // ── Entries result handling ───────────────────────────────────────────────

        private void HandleEntriesResult(DrawEntriesResult result)
        {
            if (result.CopyText != null)
            {
                GUIUtility.systemCopyBuffer = result.CopyText;
                SetStatus($"Copied '{result.CopyText}'");
            }

            if (result.ToRename.HasValue)
                RenameEntry(result.ToRename.Value.Entry, result.ToRename.Value.NewKey);

            if (result.ToSave != null)
                SaveEntry(result.ToSave);

            if (result.ToRemove != null)
                DeleteEntry(result.ToRemove);
        }

        // ── Refresh ───────────────────────────────────────────────────────────────

        /// <summary>Reloads all PlayerPrefs keys from platform storage.</summary>
        private void Refresh()
        {
            InitServices();
            string err = PrefPlatformLoader.Load(_store);
            if (err != null) SetStatus(err, isError: true);
            if (_sortColumn != SortColumn.None) ApplySort();
            else _filterCache.Invalidate();
            _statsCache.Invalidate();
            Repaint();
        }

        // ── Sorting ───────────────────────────────────────────────────────────────

        private void ApplySort()
        {
            if (_sortColumn == SortColumn.Key)
                _store.Sort((a, b) => _sortAsc
                    ? string.Compare(a.Key, b.Key, System.StringComparison.OrdinalIgnoreCase)
                    : string.Compare(b.Key, a.Key, System.StringComparison.OrdinalIgnoreCase));
            else if (_sortColumn == SortColumn.Type)
                _store.Sort((a, b) => _sortAsc
                    ? a.Type.CompareTo(b.Type)
                    : b.Type.CompareTo(a.Type));

            _filterCache.Invalidate();
        }

        // ── Entry operations ─────────────────────────────────────────────────────

        /// <summary>Persists an edited entry to PlayerPrefs with undo support.</summary>
        private void SaveEntry(PrefEntry entry) => SaveEntryInternal(entry, pushUndo: true);

        private void SaveEntryInternal(PrefEntry entry, bool pushUndo)
        {
            try
            {
                string oldRaw = PrefPlatformLoader.ReadCurrentRawValue(entry.Key, entry.Type);
                switch (entry.Type)
                {
                    case PrefType.Int:
                        if (!int.TryParse(entry.RawValue, out var iv))
                        { SetStatus($"Invalid int: '{entry.RawValue}'", isError: true); return; }
                        PlayerPrefs.SetInt(entry.Key, iv);
                        break;
                    case PrefType.Float:
                        if (!float.TryParse(entry.RawValue, NumberStyles.Float,
                                CultureInfo.InvariantCulture, out var fv))
                        { SetStatus($"Invalid float: '{entry.RawValue}'", isError: true); return; }
                        PlayerPrefs.SetFloat(entry.Key, fv);
                        break;
                    case PrefType.String:
                        PlayerPrefs.SetString(entry.Key, entry.RawValue);
                        break;
                }
                PlayerPrefs.Save();

                if (pushUndo)
                {
                    _undo.Push(new UndoRecord
                    {
                        Action      = UndoRecord.Op.Set,
                        Key         = entry.Key,
                        OldRawValue = oldRaw,
                        OldType     = entry.Type,
                        NewRawValue = entry.RawValue,
                        NewType     = entry.Type,
                    });
                }

                entry.IsDirty = false;
                entry.IsValid = true;
                _statsCache.Invalidate();
                SetStatus($"✓  Saved '{entry.Key}'");
            }
            catch (System.Exception ex) { SetStatus($"Save error: {ex.Message}", isError: true); }
        }

        /// <summary>Creates a new pref entry and writes it to PlayerPrefs immediately.</summary>
        private void AddNewPref()
        {
            if (string.IsNullOrWhiteSpace(_newKey)) return;
            string err = PrefWindowRenderer.ValidateNewPrefValue(_newValue, _newType);
            if (!string.IsNullOrEmpty(err)) { _newValueError = err; SetStatus(err, isError: true); return; }

            PrefPlatformLoader.ApplyPrefWrite(_newKey, _newValue, _newType);
            PlayerPrefs.Save();
            _undo.Push(new UndoRecord
            {
                Action      = UndoRecord.Op.Add,
                Key         = _newKey,
                NewRawValue = _newValue,
                NewType     = _newType,
            });
            _store.Add(new PrefEntry { Key = _newKey, RawValue = _newValue, Type = _newType });
            SetStatus($"✓  Added '{_newKey}'");
            _newKey = _newValue = _newValueError = _newKeyError = string.Empty;
            GUI.FocusControl(null);
            if (_sortColumn != SortColumn.None) ApplySort();
            else _filterCache.Invalidate();
        }

        /// <summary>Renames an existing key: writes the new key and deletes the old one.</summary>
        private void RenameEntry(PrefEntry entry, string newKey)
        {
            if (string.IsNullOrWhiteSpace(newKey) || newKey == entry.Key)
            { entry.IsRenaming = false; return; }
            if (_store.EntryByKey.ContainsKey(newKey))
            { SetStatus($"Key '{newKey}' already exists.", isError: true); return; }

            string savedValue = PrefPlatformLoader.ReadCurrentRawValue(entry.Key, entry.Type);
            PrefPlatformLoader.ApplyPrefWrite(newKey, savedValue, entry.Type);
            PlayerPrefs.DeleteKey(entry.Key);
            PlayerPrefs.Save();
            _undo.Push(new UndoRecord
            {
                Action      = UndoRecord.Op.Rename,
                Key         = newKey,
                OldKey      = entry.Key,
                OldRawValue = savedValue,
                OldType     = entry.Type,
            });
            string oldKey    = entry.Key;
            entry.Key        = newKey;
            entry.IsRenaming = false;
            _store.UpdateKey(entry, oldKey);
            _filterCache.Invalidate();
            SetStatus($"✓  Renamed to '{newKey}'");
        }

        /// <summary>Deletes a single entry from PlayerPrefs with undo support.</summary>
        private void DeleteEntry(PrefEntry entry)
        {
            _undo.Push(new UndoRecord
            {
                Action      = UndoRecord.Op.Delete,
                Key         = entry.Key,
                OldRawValue = PrefPlatformLoader.ReadCurrentRawValue(entry.Key, entry.Type),
                OldType     = entry.Type,
            });
            PlayerPrefs.DeleteKey(entry.Key);
            PlayerPrefs.Save();
            _store.Remove(entry);
            _filterCache.Invalidate();
            SetStatus($"Deleted '{entry.Key}'");
        }

        /// <summary>Deletes all non-hidden entries as a single bulk undo operation.</summary>
        private void DeleteAll()
        {
            if (!EditorUtility.DisplayDialog("Delete All PlayerPrefs",
                    "Permanently delete all game PlayerPrefs?\nUnity-internal keys are preserved.",
                    "Delete", "Cancel")) return;

            var bulk = new List<(string Key, string RawValue, PrefType Type)>();
            foreach (var e in _store.Entries)
            {
                if (PrefFilterCache.IsHiddenKey(e.Key)) continue;
                bulk.Add((e.Key, PrefPlatformLoader.ReadCurrentRawValue(e.Key, e.Type), e.Type));
                PlayerPrefs.DeleteKey(e.Key);
            }
            PlayerPrefs.Save();
            _undo.Push(new UndoRecord { Action = UndoRecord.Op.BulkDelete, Bulk = bulk });
            Refresh();
            SetStatus("All game PlayerPrefs deleted.");
        }

        /// <summary>Deletes all selected entries as a single bulk undo operation.</summary>
        private void DeleteSelected()
        {
            var toDelete = new List<PrefEntry>();
            foreach (var e in _store.Entries)
                if (e.IsSelected && !PrefFilterCache.IsHiddenKey(e.Key)) toDelete.Add(e);
            if (toDelete.Count == 0) return;

            var snapshot = new List<(string Key, string RawValue, PrefType Type)>();
            foreach (var e in toDelete)
                snapshot.Add((e.Key, PrefPlatformLoader.ReadCurrentRawValue(e.Key, e.Type), e.Type));

            _undo.Push(new UndoRecord { Action = UndoRecord.Op.BulkDelete, Bulk = snapshot });
            foreach (var e in toDelete) { PlayerPrefs.DeleteKey(e.Key); _store.Remove(e); }
            PlayerPrefs.Save();
            _filterCache.Invalidate();
            SetStatus($"Deleted {toDelete.Count} pref(s).");
        }


        // ── Undo / redo ───────────────────────────────────────────────────────────

        private void PerformUndo()
        {
            if (!_undo.Undo()) return;
            _filterCache.Invalidate();
            _statsCache.Invalidate();
            Repaint();
        }

        private void PerformRedo()
        {
            if (!_undo.Redo()) return;
            _filterCache.Invalidate();
            _statsCache.Invalidate();
            Repaint();
        }

        // ── JSON export / import ─────────────────────────────────────────────────

        private void ExportJson() =>
            _jsonIO.ExportJson(_filterCache.Filtered);

        private void ImportJson()
        {
            var preview = _jsonIO.BuildImportPreview(out string source);
            if (preview == null) return;
            _importPreview       = preview;
            _importPreviewSource = source;
            _importPreviewScroll = Vector2.zero;
        }

        // ── Validation ────────────────────────────────────────────────────────────

        /// <summary>Returns an empty string when valid, or an error message when the key already exists.</summary>
        private string ValidateNewPrefKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return string.Empty;
            if (_store.EntryByKey.ContainsKey(key.Trim())) return $"Key '{key.Trim()}' already exists";
            return string.Empty;
        }

        // ── Status bar ────────────────────────────────────────────────────────────

        private void SetStatus(string msg, bool isError = false, double duration = 4.0)
        {
            _statusMsg    = msg;
            _statusIsErr  = isError;
            _statusExpiry = EditorApplication.timeSinceStartup + duration;
            Repaint();
        }
    }
}