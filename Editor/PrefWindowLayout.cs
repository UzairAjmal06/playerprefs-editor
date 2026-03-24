using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Owns all layout constants, responsive layout computation, and every Draw method
    /// for the main editor view and the import preview panel.
    /// All state needed for drawing is passed in per call; no shared mutable state.
    /// </summary>
    internal class PrefWindowRenderer
    {
        // ── Layout constants ─────────────────────────────────────────────────────

        public const float HEADER_H = 62f;
        public const float TOOLBAR_H = 44f;
        public const float FILTER_H = 36f;
        public const float COL_H = 28f;
        public const float ROW_H = 32f;
        public const float FOOTER_H = 30f;
        public const float ADD_PANEL_H = 72f;
        public const float COL_CHECK = 26f;
        public const float COL_KEY = 200f;
        public const float COL_TYPE = 66f;
        public const float BTN_SAVE = 52f;
        public const float BTN_DEL = 30f;
        public const float BTN_COPY = 32f;
        public const float BTN_RENAME = 54f;
        public const float BTN_RESET = 46f;
        public const float SIDE_PAD = 12f;

        private const float PREV_HEADER_H = 52f;
        private const float PREV_FOOTER_H = 52f;
        private const float PREV_ROW_H = 36f;
        private const float PREV_COL_STATUS = 90f;
        private const float PREV_COL_KEY = 200f;
        private const float PREV_COL_TYPE = 58f;

        // ── Responsive layout state ──────────────────────────────────────────────

        private float _dynColKey = COL_KEY;
        private bool _dynShowCopy = true;
        private bool _dynShowExport = true;
        private float _dynSearchW = 200f;
        private bool _dynShowSelBtns = true;

        private readonly PrefWindowStyles _s;

        public PrefWindowRenderer(PrefWindowStyles styles)
        {
            _s = styles;
        }

        // ── Layout computation ────────────────────────────────────────────────────

        /// <summary>Recomputes all dynamic layout values from the current window width.</summary>
        public void ComputeLayout(float w)
        {
            const float toolbarBase = SIDE_PAD + 88f + 102f + 88f + 58f + 58f;
            const float exportW = 76f + 70f;
            const float searchLabelW = 48f;
            const float searchMinW = 80f;

            _dynShowExport = w >= toolbarBase + exportW + searchLabelW + searchMinW + SIDE_PAD;
            float toolbarUsed = toolbarBase + (_dynShowExport ? exportW : 0f);
            _dynSearchW = Mathf.Max(0f, Mathf.Min(200f, w - toolbarUsed - searchLabelW - SIDE_PAD));

            _dynShowSelBtns = w >= 304f + 152f + SIDE_PAD * 2f;

            const float rowLeft = SIDE_PAD + COL_CHECK + 6f + COL_TYPE + 6f;
            const float rowRight = BTN_RENAME + 4f + BTN_SAVE + 4f + BTN_DEL + SIDE_PAD;
            const float copyW = (BTN_COPY + 4f) * 2f;

            float rowAvail = w - 14f - rowLeft - rowRight;
            _dynShowCopy = rowAvail - copyW >= 70f + 60f;

            float actionW = rowRight + (_dynShowCopy ? copyW : 0f);
            float flexSpace = Mathf.Max(0f, w - 14f - rowLeft - actionW);
            _dynColKey = Mathf.Clamp(flexSpace * 0.35f, 70f, 220f);
        }

        // ── Section renderers ─────────────────────────────────────────────────────

        public float DrawHeader(float y, float w, int visible, int selected, string productName, bool isLocked)
        {
            GUI.DrawTexture(new Rect(0, y, w, HEADER_H), _s.TexHeader);
            GUI.DrawTexture(new Rect(0, y, 3f, HEADER_H), _s.TexAccentBar);
            GUI.Label(new Rect(SIDE_PAD + 8f, y + 10f, w, 26f), "PlayerPrefs Editor", _s.StTitle);
            var sub = new StringBuilder();
            sub.Append($"{visible} pref{(visible == 1 ? "" : "s")}  ·  {productName}");
            if (selected > 0) sub.Append($"  ·  {selected} selected");
            if (isLocked) sub.Append("  ·  LOCKED");
            GUI.Label(new Rect(SIDE_PAD + 8f, y + 38f, w, 16f), sub.ToString(), _s.StSubtitle);
            return y + HEADER_H;
        }

        public float DrawToolbar(float y, float w, ref string searchQuery, bool isLocked,
            int selCount, int undoCount, int redoCount,
            System.Action onRefresh, System.Action onDeleteAll, System.Action onDeleteSelected,
            System.Action onToggleLock, System.Action onUndo, System.Action onRedo,
            System.Action onExport, System.Action onImport)
        {
            GUI.DrawTexture(new Rect(0, y, w, 1f), _s.TexDivider);
            GUI.DrawTexture(new Rect(0, y + 1f, w, TOOLBAR_H), _s.TexToolbar);

            float btnY = y + 1f + (TOOLBAR_H - 26f) / 2f;
            float x = SIDE_PAD;

            if (GUI.Button(new Rect(x, btnY, 82f, 26f), "↺  Refresh", _s.StBtnRef)) onRefresh();
            x += 88f;

            if (GUI.Button(new Rect(x, btnY, 96f, 26f), "✕  Delete All", _s.StBtnDngr)) onDeleteAll();
            x += 102f;

            if (selCount > 0)
            {
                if (GUI.Button(new Rect(x, btnY, 108f, 26f), $"✕  Delete ({selCount})", _s.StBtnDngr))
                    onDeleteSelected();
                x += 114f;
            }

            if (GUI.Button(new Rect(x, btnY, 82f, 26f),
                    isLocked ? "🔒 Locked" : "🔓 Unlock",
                    isLocked ? _s.StBtnLock : _s.StBtnRef))
                onToggleLock();
            x += 88f;

            GUI.enabled = undoCount > 0;
            if (GUI.Button(new Rect(x, btnY, 52f, 26f), "⎌ Undo", _s.StBtnRef)) onUndo();
            GUI.enabled = true;
            x += 58f;

            GUI.enabled = redoCount > 0;
            if (GUI.Button(new Rect(x, btnY, 52f, 26f), "↷ Redo", _s.StBtnRef)) onRedo();
            GUI.enabled = true;
            x += 58f;

            if (_dynShowExport)
            {
                if (GUI.Button(new Rect(x, btnY, 70f, 26f), "⬆ Export", _s.StBtnRef)) onExport();
                x += 76f;
                if (GUI.Button(new Rect(x, btnY, 70f, 26f), "⬇ Import", _s.StBtnRef)) onImport();
            }

            if (_dynSearchW > 0f)
            {
                float searchX = w - SIDE_PAD - _dynSearchW;
                if (_dynSearchW >= 120f)
                    GUI.Label(new Rect(searchX - 48f, btnY + 5f, 46f, 16f), "Search", _s.StInputLabel);
                searchQuery = DrawSearchField(new Rect(searchX, btnY, _dynSearchW, 26f), searchQuery);
            }

            GUI.DrawTexture(new Rect(0, y + TOOLBAR_H, w, 1f), _s.TexDivider);
            return y + TOOLBAR_H + 1f;
        }

        public float DrawFilterBar(float y, float w, ref PrefType? typeFilter,
            IReadOnlyList<PrefEntry> filteredEntries, IReadOnlyList<PrefEntry> allEntries,
            System.Action onStatsInvalidate)
        {
            GUI.DrawTexture(new Rect(0, y, w, FILTER_H), _s.TexFilter);
            float btnY = y + (FILTER_H - 22f) / 2f;
            float x = SIDE_PAD;

            GUI.Label(new Rect(x, btnY + 3f, 38f, 16f), "Type:", _s.StInputLabel);
            x += 42f;
            DrawTypeFilterBtn(ref x, btnY, "ALL", null, ref typeFilter);
            DrawTypeFilterBtn(ref x, btnY, "STRING", PrefType.String, ref typeFilter);
            DrawTypeFilterBtn(ref x, btnY, "INT", PrefType.Int, ref typeFilter);
            DrawTypeFilterBtn(ref x, btnY, "FLOAT", PrefType.Float, ref typeFilter);

            if (_dynShowSelBtns)
            {
                float rx = w - SIDE_PAD - 140f;
                if (GUI.Button(new Rect(rx, btnY, 74f, 22f), "Select All", _s.StBtnRef))
                { foreach (var e in filteredEntries) e.IsSelected = true; onStatsInvalidate(); }
                rx += 78f;
                if (GUI.Button(new Rect(rx, btnY, 62f, 22f), "Deselect", _s.StBtnRef))
                { foreach (var e in allEntries) e.IsSelected = false; onStatsInvalidate(); }
            }

            GUI.DrawTexture(new Rect(0, y + FILTER_H, w, 1f), _s.TexDivider);
            return y + FILTER_H + 1f;
        }

        public float DrawColumnHeaders(float y, float w, SortColumn sortColumn, bool sortAsc,
            System.Action<SortColumn> onToggleSort)
        {
            GUI.DrawTexture(new Rect(0, y, w, COL_H), _s.TexColHead);
            float x = SIDE_PAD + COL_CHECK + 8f;

            GUI.Label(new Rect(x, y + 7f, _dynColKey, 16f), "KEY" + SortArrow(SortColumn.Key, sortColumn, sortAsc), _s.StColHead);
            if (GUI.Button(new Rect(x - 2f, y + 1f, _dynColKey, COL_H - 2f), "", GUIStyle.none))
                onToggleSort(SortColumn.Key);
            x += _dynColKey + 6f;

            GUI.Label(new Rect(x, y + 7f, COL_TYPE, 16f), "TYPE" + SortArrow(SortColumn.Type, sortColumn, sortAsc), _s.StColHead);
            if (GUI.Button(new Rect(x - 2f, y + 1f, COL_TYPE, COL_H - 2f), "", GUIStyle.none))
                onToggleSort(SortColumn.Type);
            x += COL_TYPE + 6f;

            GUI.Label(new Rect(x, y + 7f, 80f, 16f), "VALUE", _s.StColHead);
            GUI.DrawTexture(new Rect(0, y + COL_H, w, 1f), _s.TexDivider);
            return y + COL_H + 1f;
        }

        public DrawEntriesResult DrawEntries(float topY, float w, Rect windowRect,
            IReadOnlyList<PrefEntry> filteredEntries, ref Vector2 scroll, ref int hoveredRow,
            bool isLocked,
            System.Action onStatsInvalidate, System.Action onFilterInvalidate)
        {
            var result = new DrawEntriesResult();
            float bottomReserved = ADD_PANEL_H + FOOTER_H + 2f;
            float scrollH = windowRect.height - topY - bottomReserved;
            var scrollRect = new Rect(0, topY, w, scrollH);
            int visCount = filteredEntries.Count;
            var contentRect = new Rect(0, 0, w - 14f, Mathf.Max(visCount * ROW_H, scrollH));

            if (scrollRect.Contains(Event.current.mousePosition))
            {
                float contentY = Event.current.mousePosition.y - topY + scroll.y;
                int vi = Mathf.FloorToInt(contentY / ROW_H);
                hoveredRow = (vi >= 0 && vi < visCount) ? vi : -1;
            }
            else hoveredRow = -1;

            scroll = GUI.BeginScrollView(scrollRect, scroll, contentRect, false, false);

            int firstVisible = Mathf.Max(0, Mathf.FloorToInt(scroll.y / ROW_H));
            int lastVisible = Mathf.Min(visCount, Mathf.CeilToInt((scroll.y + scrollH) / ROW_H));

            for (int vi = firstVisible; vi < lastVisible; vi++)
            {
                var entry = filteredEntries[vi];
                float ry = vi * ROW_H;
                var rowRect = new Rect(0, ry, contentRect.width, ROW_H);

                Texture2D rowTex = !entry.IsValid ? _s.TexRowInvalid
                                 : entry.IsDirty ? _s.TexRowDirty
                                 : entry.IsSelected ? _s.TexRowSelected
                                 : hoveredRow == vi ? _s.TexRowHover
                                 : vi % 2 == 0 ? _s.TexRowEven : _s.TexRowOdd;
                GUI.DrawTexture(rowRect, rowTex);

                float x = SIDE_PAD;
                float cy = ry + (ROW_H - 18f) / 2f;

                bool newSel = GUI.Toggle(new Rect(x + 2f, ry + (ROW_H - 16f) / 2f, 16f, 16f), entry.IsSelected, "");
                if (newSel != entry.IsSelected) { entry.IsSelected = newSel; onStatsInvalidate(); }
                x += COL_CHECK;

                if (!entry.IsValid)
                {
                    var prev = GUI.color; GUI.color = PrefWindowStyles.C_InvalidDot;
                    GUI.DrawTexture(new Rect(x - 9f, ry + (ROW_H - 6f) / 2f, 6f, 6f), _s.TexWhite);
                    GUI.color = prev;
                }
                else if (entry.IsDirty)
                {
                    var prev = GUI.color; GUI.color = PrefWindowStyles.C_DirtyDot;
                    GUI.DrawTexture(new Rect(x - 9f, ry + (ROW_H - 6f) / 2f, 6f, 6f), _s.TexWhite);
                    GUI.color = prev;
                }

                if (entry.IsRenaming)
                {
                    float renameFieldW = Mathf.Max(30f, _dynColKey - 54f);
                    entry.RenameBuffer = DrawStyledTextField(
                        new Rect(x + 2f, ry + (ROW_H - 22f) / 2f, renameFieldW, 22f), entry.RenameBuffer);
                    bool canCommit = !string.IsNullOrWhiteSpace(entry.RenameBuffer) && entry.RenameBuffer != entry.Key;
                    GUI.enabled = canCommit;
                    if (GUI.Button(new Rect(x + _dynColKey - 50f, ry + (ROW_H - 22f) / 2f, 22f, 22f), "✓", _s.StBtnSave))
                        result.ToRename = (entry, entry.RenameBuffer);
                    GUI.enabled = true;
                    if (GUI.Button(new Rect(x + _dynColKey - 26f, ry + (ROW_H - 22f) / 2f, 22f, 22f), "✕", _s.StBtnDel))
                    { entry.IsRenaming = false; entry.RenameBuffer = entry.Key; }
                }
                else
                {
                    GUI.Label(new Rect(x + 2f, cy, _dynColKey - 4f, 18f),
                        entry.Key, entry.IsDirty ? _s.StKeyDirty : _s.StKeyLabel);
                }
                x += _dynColKey + 6f;

                DrawTypeBadge(new Rect(x, ry + (ROW_H - 18f) / 2f, COL_TYPE - 8f, 18f), entry.Type);
                x += COL_TYPE + 6f;

                float actionW = BTN_RENAME + 4f + BTN_SAVE + 4f + BTN_DEL + SIDE_PAD;
                if (_dynShowCopy) actionW += (BTN_COPY + 4f) * 2f;
                float fieldW = Mathf.Max(40f, contentRect.width - x - actionW);

                Texture2D fieldBg = (!entry.IsValid && !isLocked) ? _s.TexFieldErr : _s.TexFieldBg;
                string newVal = DrawStyledTextFieldEx(
                    new Rect(x, ry + (ROW_H - 22f) / 2f, fieldW, 22f), entry.RawValue, fieldBg, isLocked);
                if (!isLocked && newVal != entry.RawValue)
                {
                    entry.RawValue = newVal;
                    entry.IsDirty = true;
                    entry.IsValid = ValidateEntry(entry);
                    onFilterInvalidate();
                }
                x += fieldW + 4f;

                if (_dynShowCopy)
                {
                    if (GUI.Button(new Rect(x, ry + (ROW_H - 22f) / 2f, BTN_COPY, 22f), "CK", _s.StBtnCopy))
                        result.CopyText = entry.Key;
                    x += BTN_COPY + 4f;
                    if (GUI.Button(new Rect(x, ry + (ROW_H - 22f) / 2f, BTN_COPY, 22f), "CV", _s.StBtnCopy))
                        result.CopyText = entry.RawValue;
                    x += BTN_COPY + 4f;
                }

                GUI.enabled = !isLocked && !entry.IsRenaming;
                if (GUI.Button(new Rect(x, ry + (ROW_H - 22f) / 2f, BTN_RENAME, 22f), "Rename", _s.StBtnRename))
                { entry.IsRenaming = true; entry.RenameBuffer = entry.Key; }
                GUI.enabled = true;
                x += BTN_RENAME + 4f;

                GUI.enabled = !isLocked && entry.IsDirty && entry.IsValid;
                if (GUI.Button(new Rect(x, ry + (ROW_H - 22f) / 2f, BTN_SAVE, 22f), "Save", _s.StBtnSave))
                    result.ToSave = entry;
                GUI.enabled = true;
                x += BTN_SAVE + 4f;

                GUI.enabled = !isLocked;
                if (GUI.Button(new Rect(x, ry + (ROW_H - 22f) / 2f, BTN_DEL, 22f), "✕", _s.StBtnDel))
                    result.ToRemove = entry;
                GUI.enabled = true;

                GUI.DrawTexture(new Rect(0, ry + ROW_H - 1f, contentRect.width, 1f), _s.TexDivider);
            }

            GUI.EndScrollView();
            return result;
        }

        public DrawAddNewPanelResult DrawAddNewPanel(float w, float windowHeight,
            ref string newKey, ref string newValue, ref PrefType newType,
            ref string newKeyError, ref string newValueError,
            bool isLocked, System.Func<string, string> validateKey, System.Func<string, PrefType, string> validateValue)
        {
            var result = new DrawAddNewPanelResult();
            float y = windowHeight - ADD_PANEL_H - FOOTER_H;
            GUI.DrawTexture(new Rect(0, y, w, 1f), _s.TexAccentBar);
            GUI.DrawTexture(new Rect(0, y + 1f, w, ADD_PANEL_H - 1f), _s.TexAddPanel);
            GUI.Label(new Rect(SIDE_PAD, y + 8f, 120f, 14f), "ADD NEW PREF", _s.StSectionLabel);

            float fieldY = y + 42f;
            float fieldH = 22f;
            float cx = SIDE_PAD;
            float keyFieldW = Mathf.Clamp(w * 0.22f, 80f, 180f);

            bool hasKeyErr = !string.IsNullOrEmpty(newKeyError);
            if (hasKeyErr) GUI.Label(new Rect(cx, fieldY - 14f, keyFieldW, 12f), newKeyError, _s.StStatusErr);
            else GUI.Label(new Rect(cx, fieldY - 14f, 60f, 12f), "Key", _s.StInputLabel);

            GUI.DrawTexture(new Rect(cx, fieldY, keyFieldW, fieldH), hasKeyErr ? _s.TexFieldErr : _s.TexFieldBg);
            string k = GUI.TextField(new Rect(cx + 5f, fieldY + 2f, keyFieldW - 10f, fieldH - 4f), newKey, _s.StTextField);
            if (k != newKey) { newKey = k; newKeyError = validateKey(newKey); }
            cx += keyFieldW + 6f;

            GUI.Label(new Rect(cx, fieldY - 14f, 60f, 12f), "Type", _s.StInputLabel);
            var prevType = newType;
            newType = (PrefType)DrawStyledPopup(new Rect(cx, fieldY, 76f, fieldH), (int)newType, new[] { "String", "Int", "Float" });
            if (newType != prevType) newValueError = validateValue(newValue, newType);
            cx += 82f;

            float valW = w - cx - 72f - SIDE_PAD;
            bool hasErr = !string.IsNullOrEmpty(newValueError);
            if (hasErr) GUI.Label(new Rect(cx, fieldY - 14f, valW, 12f), newValueError, _s.StStatusErr);
            else GUI.Label(new Rect(cx, fieldY - 14f, 60f, 12f), "Value", _s.StInputLabel);

            GUI.DrawTexture(new Rect(cx, fieldY, valW, fieldH), hasErr ? _s.TexFieldErr : _s.TexFieldBg);
            string v = GUI.TextField(new Rect(cx + 5f, fieldY + 2f, valW - 10f, fieldH - 4f), newValue, _s.StTextField);
            if (v != newValue) { newValue = v; newValueError = validateValue(newValue, newType); }
            cx += valW + 6f;

            bool canAdd = !isLocked && !string.IsNullOrWhiteSpace(newKey) && !hasKeyErr && !hasErr;
            GUI.enabled = canAdd;
            if (GUI.Button(new Rect(cx, fieldY, 64f, fieldH), "+  Add", _s.StBtnAdd))
                result.Add = true;
            GUI.enabled = true;
            GUI.DrawTexture(new Rect(0, y + ADD_PANEL_H, w, 1f), _s.TexDivider);
            return result;
        }

        public void DrawFooter(float w, float windowHeight, string statusMsg, bool statusIsErr,
            double statusExpiry, int undoCount, int keyCount, long byteSize)
        {
            float y = windowHeight - FOOTER_H;
            GUI.DrawTexture(new Rect(0, y, w, FOOTER_H), _s.TexFooter);
            GUI.DrawTexture(new Rect(0, y, w, 1f), _s.TexDivider);

            string text; GUIStyle st;
            if (!string.IsNullOrEmpty(statusMsg) && EditorApplication.timeSinceStartup < statusExpiry)
            { text = statusMsg; st = statusIsErr ? _s.StStatusErr : _s.StStatusOk; }
            else
            { text = "Ready"; st = _s.StSubtitle; }
            GUI.Label(new Rect(SIDE_PAD, y + (FOOTER_H - 14f) / 2f, w * 0.55f, 14f), text, st);

            if (undoCount > 0)
                GUI.Label(new Rect(w * 0.50f, y + (FOOTER_H - 14f) / 2f, 140f, 14f), $"Undo: {undoCount}", _s.StSubtitle);

            string sizeStr = byteSize < 1024 ? $"{byteSize} B"
                           : byteSize < 1024 * 1024 ? $"{byteSize / 1024.0:F1} KB"
                                                    : $"{byteSize / (1024.0 * 1024.0):F2} MB";
            GUI.Label(new Rect(w - SIDE_PAD - 200f, y + (FOOTER_H - 14f) / 2f, 200f, 14f),
                $"~{sizeStr}  ·  {keyCount} keys", _s.StFooterRight);
        }

        // ── Import preview ────────────────────────────────────────────────────────

        /// <summary>
        /// Draws the import preview panel, replacing the normal editor UI for the current frame.
        /// Returns true if the user cancelled, false otherwise. Fires onCommit when confirmed.
        /// </summary>
        public ImportPreviewAction DrawImportPreview(float w, float totalH,
            List<ImportPreviewItem> preview, string sourceFileName, ref Vector2 scroll)
        {
            GUI.DrawTexture(new Rect(0, 0, w, PREV_HEADER_H), _s.TexPreviewHeader);
            GUI.DrawTexture(new Rect(0, PREV_HEADER_H - 1f, w, 1f), _s.TexDivider);
            GUI.Label(new Rect(SIDE_PAD, 0, w - SIDE_PAD * 2f - 300f, PREV_HEADER_H),
                $"Import Preview  —  {sourceFileName}", _s.StImpHeader);

            float selBtnX = w - SIDE_PAD - 220f;
            float selBtnY = (PREV_HEADER_H - 24f) / 2f;
            if (GUI.Button(new Rect(selBtnX, selBtnY, 100f, 24f), "Select All", _s.StBtnRef))
                foreach (var p in preview)
                    if (p.Status != ImportStatus.Unchanged && p.Status != ImportStatus.Skipped) p.Checked = true;
            if (GUI.Button(new Rect(selBtnX + 108f, selBtnY, 100f, 24f), "Deselect All", _s.StBtnRef))
                foreach (var p in preview) p.Checked = false;

            float colY = PREV_HEADER_H;
            GUI.DrawTexture(new Rect(0, colY, w, COL_H), _s.TexColHead);
            float cx = SIDE_PAD + COL_CHECK;
            GUI.Label(new Rect(cx, colY, PREV_COL_STATUS, COL_H), "STATUS", _s.StColHead); cx += PREV_COL_STATUS;
            GUI.Label(new Rect(cx, colY, PREV_COL_KEY, COL_H), "KEY", _s.StColHead); cx += PREV_COL_KEY;
            GUI.Label(new Rect(cx, colY, PREV_COL_TYPE, COL_H), "TYPE", _s.StColHead); cx += PREV_COL_TYPE;
            GUI.Label(new Rect(cx, colY, 160f, COL_H), "INCOMING", _s.StColHead); cx += 160f;
            GUI.Label(new Rect(cx, colY, w - cx - SIDE_PAD, COL_H), "EXISTING", _s.StColHead);
            GUI.DrawTexture(new Rect(0, colY + COL_H - 1f, w, 1f), _s.TexDivider);

            float scrollY = colY + COL_H;
            float scrollH = totalH - scrollY - PREV_FOOTER_H;
            var scrollRect = new Rect(0, scrollY, w, scrollH);
            float contentH = Mathf.Max(scrollH, preview.Count * PREV_ROW_H);
            var contentRect = new Rect(0, 0, w - 14f, contentH);

            int firstVis = Mathf.Max(0, Mathf.FloorToInt(scroll.y / PREV_ROW_H));
            int lastVis = Mathf.Min(preview.Count, Mathf.CeilToInt((scroll.y + scrollH) / PREV_ROW_H));

            scroll = GUI.BeginScrollView(scrollRect, scroll, contentRect, false, false);

            for (int i = firstVis; i < lastVis; i++)
            {
                var p = preview[i];
                float ry = i * PREV_ROW_H;
                bool dim = p.Status == ImportStatus.Skipped || p.Status == ImportStatus.Unchanged;

                var rowBg = dim ? _s.TexRowOdd : (i % 2 == 0 ? _s.TexRowEven : _s.TexRowOdd);
                GUI.DrawTexture(new Rect(0, ry, contentRect.width, PREV_ROW_H), rowBg);

                float rx = SIDE_PAD;
                using (new EditorGUI.DisabledScope(dim))
                    p.Checked = GUI.Toggle(new Rect(rx + 2f, ry + (PREV_ROW_H - 16f) / 2f, 16f, 16f), p.Checked, "");
                rx += COL_CHECK;

                var (badgeStyle, badgeLabel) = p.Status switch
                {
                    ImportStatus.New => (_s.StImpNew, "NEW"),
                    ImportStatus.Changed => (_s.StImpChanged, "CHANGED"),
                    ImportStatus.TypeChanged => (_s.StImpTypeChanged, "TYPE \u25b2"),
                    ImportStatus.Unchanged => (_s.StImpUnchanged, "UNCHANGED"),
                    _ => (_s.StImpSkipped, "SKIPPED"),
                };
                float badgeW = p.Status == ImportStatus.TypeChanged ? 72f : 68f;
                GUI.Label(new Rect(rx, ry + (PREV_ROW_H - 18f) / 2f, badgeW, 18f), badgeLabel, badgeStyle);
                rx += PREV_COL_STATUS;

                GUI.Label(new Rect(rx, ry, PREV_COL_KEY, PREV_ROW_H), p.Key, dim ? _s.StImpOldVal : _s.StKeyLabel);
                rx += PREV_COL_KEY;

                var (typeStyle, typeLabel) = p.IncomingType switch
                {
                    PrefType.Int => (_s.StBadgeInt, "INT"),
                    PrefType.Float => (_s.StBadgeFloat, "FLOAT"),
                    _ => (_s.StBadgeString, "STRING"),
                };
                GUI.Label(new Rect(rx, ry + (PREV_ROW_H - 18f) / 2f, PREV_COL_TYPE - 4f, 18f),
                    typeLabel, dim ? _s.StImpSkipped : typeStyle);
                rx += PREV_COL_TYPE;

                GUI.Label(new Rect(rx, ry, 155f, PREV_ROW_H), p.IncomingValue, dim ? _s.StImpOldVal : _s.StKeyLabel);
                rx += 160f;

                if (p.Status == ImportStatus.Changed || p.Status == ImportStatus.TypeChanged)
                {
                    string existingTypeLabel = p.ExistingType switch
                    {
                        PrefType.Int => "INT",
                        PrefType.Float => "FLOAT",
                        _ => "STRING",
                    };
                    GUI.Label(new Rect(rx, ry + 2f, w - rx - SIDE_PAD, 14f), existingTypeLabel, _s.StImpOldVal);
                    GUI.Label(new Rect(rx, ry + 16f, w - rx - SIDE_PAD, 16f), p.ExistingValue ?? string.Empty, _s.StImpOldVal);
                }

                GUI.DrawTexture(new Rect(0, ry + PREV_ROW_H - 1f, contentRect.width, 1f), _s.TexDivider);
            }

            GUI.EndScrollView();

            float fy = totalH - PREV_FOOTER_H;
            GUI.DrawTexture(new Rect(0, fy, w, 1f), _s.TexDivider);
            GUI.DrawTexture(new Rect(0, fy, w, PREV_FOOTER_H), _s.TexFooter);

            int nNew = 0; int nChanged = 0; int nSame = 0; int nSkipped = 0; int willWrite = 0;
            foreach (var p in preview)
            {
                if (p.Status == ImportStatus.New) nNew++;
                else if (p.Status == ImportStatus.Changed || p.Status == ImportStatus.TypeChanged) nChanged++;
                else if (p.Status == ImportStatus.Unchanged) nSame++;
                else if (p.Status == ImportStatus.Skipped) nSkipped++;
                if (p.Checked && p.Status != ImportStatus.Unchanged && p.Status != ImportStatus.Skipped) willWrite++;
            }

            GUI.Label(new Rect(SIDE_PAD, fy, w * 0.6f, PREV_FOOTER_H),
                $"{nNew} new  ·  {nChanged} changed  ·  {nSame} unchanged  ·  {nSkipped} skipped   →   {willWrite} will be written",
                _s.StSubtitle);

            float btnY = fy + (PREV_FOOTER_H - 28f) / 2f;
            float btnX = w - SIDE_PAD - 200f;
            if (GUI.Button(new Rect(btnX, btnY, 90f, 28f), "✕  Cancel", _s.StImpCancel))
                return ImportPreviewAction.Cancel;
            if (GUI.Button(new Rect(btnX + 98f, btnY, 102f, 28f), $"✓  Import ({willWrite})", _s.StImpConfirm))
                return ImportPreviewAction.Commit;

            return ImportPreviewAction.None;
        }

        // ── Custom draw helpers ───────────────────────────────────────────────────

        private void DrawTypeBadge(Rect rect, PrefType type)
        {
            var st = type switch
            {
                PrefType.Int => _s.StBadgeInt,
                PrefType.Float => _s.StBadgeFloat,
                _ => _s.StBadgeString,
            };
            GUI.Label(rect, type.ToString().ToUpper(), st);
        }

        private void DrawTypeFilterBtn(ref float x, float y, string label, PrefType? filter, ref PrefType? typeFilter)
        {
            bool active = typeFilter == filter;
            if (GUI.Button(new Rect(x, y, 58f, 22f), label, active ? _s.StFilterOn : _s.StFilterOff))
                typeFilter = filter;
            x += 62f;
        }

        private string DrawStyledTextField(Rect rect, string value)
        {
            GUI.DrawTexture(rect, _s.TexFieldBg);
            return GUI.TextField(
                new Rect(rect.x + 5f, rect.y + 2f, rect.width - 10f, rect.height - 4f),
                value, _s.StTextField);
        }

        private string DrawStyledTextFieldEx(Rect rect, string value, Texture2D bg, bool readOnly)
        {
            GUI.DrawTexture(rect, bg);
            if (readOnly)
            {
                GUI.Label(new Rect(rect.x + 5f, rect.y + 2f, rect.width - 10f, rect.height - 4f), value, _s.StTextField);
                return value;
            }
            return GUI.TextField(
                new Rect(rect.x + 5f, rect.y + 2f, rect.width - 10f, rect.height - 4f),
                value, _s.StTextField);
        }

        private int DrawStyledPopup(Rect rect, int selected, string[] options)
        {
            GUI.DrawTexture(rect, _s.TexFieldBg);
            return EditorGUI.Popup(
                new Rect(rect.x + 3f, rect.y + 2f, rect.width - 6f, rect.height - 4f),
                selected, options, _s.StEnumPopup);
        }

        private string DrawSearchField(Rect rect, string value)
        {
            GUI.DrawTexture(rect, _s.TexFieldBg);
            GUI.Label(new Rect(rect.x + 5f, rect.y + 4f, 16f, 16f), "⌕", _s.StSearchIcon);
            return GUI.TextField(
                new Rect(rect.x + 22f, rect.y + 4f, rect.width - 26f, rect.height - 8f),
                value, _s.StTextField);
        }

        private static string SortArrow(SortColumn col, SortColumn current, bool asc)
        {
            if (current != col) return " ⇅";
            return asc ? " ↑" : " ↓";
        }

        // ── Validation helpers ────────────────────────────────────────────────────

        public static bool ValidateEntry(PrefEntry entry) =>
            entry.Type switch
            {
                PrefType.Int => int.TryParse(entry.RawValue, out _),
                PrefType.Float => float.TryParse(entry.RawValue, NumberStyles.Float,
                                      CultureInfo.InvariantCulture, out _),
                _ => true,
            };

        public static string ValidateNewPrefValue(string value, PrefType type)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            switch (type)
            {
                case PrefType.Int:
                    if (!int.TryParse(value, out _))
                        return $"'{value}' is not a valid Int (whole number, e.g. 42)";
                    break;
                case PrefType.Float:
                    if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                        return $"'{value}' is not a valid Float (decimal number, e.g. 3.14)";
                    break;
            }
            return string.Empty;
        }
    }

    // ── Result types ─────────────────────────────────────────────────────────────

    internal class DrawEntriesResult
    {
        public PrefEntry ToSave;
        public PrefEntry ToRemove;
        public (PrefEntry Entry, string NewKey)? ToRename;
        public string CopyText;
    }

    internal class DrawAddNewPanelResult
    {
        public bool Add;
    }

    internal enum ImportPreviewAction { None, Cancel, Commit }
}