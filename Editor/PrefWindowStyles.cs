using UnityEditor;
using UnityEngine;

namespace PlayerPrefsEditor.Window
{
    /// <summary>
    /// Owns the entire visual layer: colour palette, textures, and GUIStyles.
    /// Textures are rebuilt on DPI change, skin change, or after domain reload (texture loss).
    /// All textures carry HideFlags.HideAndDontSave and are explicitly destroyed via Dispose.
    /// </summary>
    internal class PrefWindowStyles : System.IDisposable
    {
        // ── Palette ──────────────────────────────────────────────────────────────

        public static readonly Color C_Header      = new Color(0.118f, 0.118f, 0.165f);
        public static readonly Color C_Toolbar     = new Color(0.153f, 0.153f, 0.204f);
        public static readonly Color C_Filter      = new Color(0.145f, 0.145f, 0.196f);
        public static readonly Color C_ColHead     = new Color(0.133f, 0.133f, 0.180f);
        public static readonly Color C_RowEven     = new Color(0.176f, 0.176f, 0.224f);
        public static readonly Color C_RowOdd      = new Color(0.161f, 0.161f, 0.208f);
        public static readonly Color C_RowHover    = new Color(0.216f, 0.224f, 0.306f);
        public static readonly Color C_RowDirty    = new Color(0.200f, 0.188f, 0.141f);
        public static readonly Color C_RowInvalid  = new Color(0.240f, 0.110f, 0.110f);
        public static readonly Color C_RowSelected = new Color(0.190f, 0.215f, 0.320f);
        public static readonly Color C_AddPanel    = new Color(0.141f, 0.141f, 0.192f);
        public static readonly Color C_Footer      = new Color(0.110f, 0.110f, 0.153f);
        public static readonly Color C_Divider     = new Color(0.082f, 0.082f, 0.118f);
        public static readonly Color C_Accent      = new Color(0.310f, 0.518f, 0.941f);

        public static readonly Color C_String  = new Color(0.247f, 0.510f, 0.875f);
        public static readonly Color C_Int     = new Color(0.196f, 0.737f, 0.435f);
        public static readonly Color C_Float   = new Color(0.929f, 0.584f, 0.118f);

        public static readonly Color C_BtnSave    = new Color(0.180f, 0.620f, 0.310f);
        public static readonly Color C_BtnSaveH   = new Color(0.216f, 0.745f, 0.373f);
        public static readonly Color C_BtnDel     = new Color(0.718f, 0.196f, 0.196f);
        public static readonly Color C_BtnDelH    = new Color(0.878f, 0.255f, 0.255f);
        public static readonly Color C_BtnAdd     = new Color(0.310f, 0.518f, 0.941f);
        public static readonly Color C_BtnAddH    = new Color(0.400f, 0.604f, 1.000f);
        public static readonly Color C_BtnRef     = new Color(0.220f, 0.220f, 0.290f);
        public static readonly Color C_BtnRefH    = new Color(0.290f, 0.290f, 0.380f);
        public static readonly Color C_BtnDngr    = new Color(0.360f, 0.100f, 0.100f);
        public static readonly Color C_BtnDngrH   = new Color(0.480f, 0.130f, 0.130f);
        public static readonly Color C_BtnCopy    = new Color(0.200f, 0.200f, 0.280f);
        public static readonly Color C_BtnCopyH   = new Color(0.280f, 0.280f, 0.380f);
        public static readonly Color C_BtnRename  = new Color(0.220f, 0.180f, 0.320f);
        public static readonly Color C_BtnRenameH = new Color(0.300f, 0.240f, 0.440f);
        public static readonly Color C_BtnReset   = new Color(0.160f, 0.200f, 0.280f);
        public static readonly Color C_BtnResetH  = new Color(0.220f, 0.280f, 0.380f);
        public static readonly Color C_BtnLock    = new Color(0.180f, 0.480f, 0.180f);
        public static readonly Color C_BtnLockH   = new Color(0.240f, 0.600f, 0.240f);
        public static readonly Color C_FilterOn   = new Color(0.310f, 0.518f, 0.941f);
        public static readonly Color C_FilterOnH  = new Color(0.400f, 0.604f, 1.000f);
        public static readonly Color C_FilterOff  = new Color(0.200f, 0.200f, 0.270f);
        public static readonly Color C_FilterOffH = new Color(0.270f, 0.270f, 0.360f);
        public static readonly Color C_FieldErr   = new Color(0.200f, 0.070f, 0.070f);

        public static readonly Color C_TextPri    = new Color(0.918f, 0.918f, 0.945f);
        public static readonly Color C_TextSec    = new Color(0.580f, 0.580f, 0.635f);
        public static readonly Color C_TextDirty  = new Color(1.000f, 0.878f, 0.400f);
        public static readonly Color C_TextAcc    = new Color(0.490f, 0.718f, 1.000f);
        public static readonly Color C_DirtyDot   = new Color(1.000f, 0.820f, 0.200f);
        public static readonly Color C_InvalidDot = new Color(1.000f, 0.300f, 0.300f);
        public static readonly Color C_StatusOk   = new Color(0.180f, 0.700f, 0.350f);
        public static readonly Color C_StatusErr  = new Color(0.900f, 0.300f, 0.300f);

        public static readonly Color C_ImpNew         = new Color(0.310f, 0.518f, 0.941f);
        public static readonly Color C_ImpChanged     = new Color(0.929f, 0.700f, 0.118f);
        public static readonly Color C_ImpTypeChanged = new Color(0.929f, 0.420f, 0.118f);
        public static readonly Color C_ImpUnchanged   = new Color(0.220f, 0.580f, 0.310f);
        public static readonly Color C_ImpSkipped     = new Color(0.320f, 0.320f, 0.360f);

        // ── Cached textures ──────────────────────────────────────────────────────

        public Texture2D TexHeader,    TexToolbar,    TexFilter,      TexColHead;
        public Texture2D TexRowEven,   TexRowOdd,     TexRowHover,    TexRowDirty;
        public Texture2D TexRowInvalid,TexRowSelected,TexAddPanel,    TexFooter;
        public Texture2D TexDivider,   TexWhite,      TexString,      TexInt,      TexFloat;
        public Texture2D TexBtnSave,   TexBtnSaveH,   TexBtnDel,      TexBtnDelH;
        public Texture2D TexBtnAdd,    TexBtnAddH,    TexBtnRef,      TexBtnRefH;
        public Texture2D TexBtnDngr,   TexBtnDngrH,   TexBtnCopy,     TexBtnCopyH;
        public Texture2D TexBtnRename, TexBtnRenameH, TexBtnReset,    TexBtnResetH;
        public Texture2D TexBtnLock,   TexBtnLockH,   TexFilterOn,    TexFilterOnH;
        public Texture2D TexFilterOff, TexFilterOffH, TexFieldBg,     TexFieldErr;
        public Texture2D TexClear,     TexAccentBar;
        public Texture2D TexImpNew,    TexImpChanged, TexImpTypeChanged, TexImpUnchanged, TexImpSkipped;
        public Texture2D TexPreviewBg, TexPreviewHeader;

        // ── Cached styles ────────────────────────────────────────────────────────

        public GUIStyle StTitle,       StSubtitle,   StColHead;
        public GUIStyle StKeyLabel,    StKeyDirty,   StBadge;
        public GUIStyle StTextField,   StEnumPopup,  StInputLabel,    StSectionLabel;
        public GUIStyle StBtnSave,     StBtnDel,     StBtnAdd,        StBtnRef,    StBtnDngr;
        public GUIStyle StBtnCopy,     StBtnRename,  StBtnReset,      StBtnLock;
        public GUIStyle StFilterOn,    StFilterOff;
        public GUIStyle StStatusOk,    StStatusErr;
        public GUIStyle StBadgeString, StBadgeInt,   StBadgeFloat;
        public GUIStyle StSearchIcon,  StFooterRight;
        public GUIStyle StImpNew,      StImpChanged, StImpTypeChanged, StImpUnchanged, StImpSkipped;
        public GUIStyle StImpOldVal,   StImpHeader,  StImpConfirm,    StImpCancel;

        private bool      _ready;
        private float     _lastPixelsPerPoint = -1f;
        private Texture2D _lastKnownSkinBtnBg;

        // ── Style lifecycle ───────────────────────────────────────────────────────

        /// <summary>
        /// Rebuilds textures and styles when DPI, skin, or texture loss is detected.
        /// Call once per OnGUI frame before drawing anything.
        /// </summary>
        public void Ensure()
        {
            float currentPPP     = EditorGUIUtility.pixelsPerPoint;
            bool  dpiChanged     = !Mathf.Approximately(_lastPixelsPerPoint, currentPPP);
            Texture2D currentBg  = GUI.skin.button.normal.background;
            bool  skinChanged    = currentBg != _lastKnownSkinBtnBg;
            bool  texturesLost   = TexHeader == null || TexBtnSave == null
                                || TexBtnDel == null || TexFilterOn == null
                                || TexBtnRename == null || TexRowEven == null;

            if (_ready && !texturesLost && !dpiChanged && !skinChanged) return;

            if (TexHeader != null) Dispose();

            _lastPixelsPerPoint = currentPPP;
            _lastKnownSkinBtnBg = currentBg;
            Build();
            _ready = true;
        }

        public void Dispose()
        {
            void D(Texture2D t) { if (t) Object.DestroyImmediate(t); }
            D(TexHeader);      D(TexToolbar);     D(TexFilter);       D(TexColHead);
            D(TexRowEven);     D(TexRowOdd);      D(TexRowHover);     D(TexRowDirty);
            D(TexRowInvalid);  D(TexRowSelected); D(TexAddPanel);     D(TexFooter);
            D(TexDivider);     D(TexWhite);       D(TexString);       D(TexInt);
            D(TexFloat);       D(TexBtnSave);     D(TexBtnSaveH);     D(TexBtnDel);
            D(TexBtnDelH);     D(TexBtnAdd);      D(TexBtnAddH);      D(TexBtnRef);
            D(TexBtnRefH);     D(TexBtnDngr);     D(TexBtnDngrH);     D(TexBtnCopy);
            D(TexBtnCopyH);    D(TexBtnRename);   D(TexBtnRenameH);   D(TexBtnReset);
            D(TexBtnResetH);   D(TexBtnLock);     D(TexBtnLockH);     D(TexFilterOn);
            D(TexFilterOnH);   D(TexFilterOff);   D(TexFilterOffH);   D(TexFieldBg);
            D(TexFieldErr);    D(TexClear);       D(TexAccentBar);
            D(TexImpNew);      D(TexImpChanged);  D(TexImpTypeChanged);
            D(TexImpUnchanged);D(TexImpSkipped);  D(TexPreviewBg);    D(TexPreviewHeader);
            _ready = false;
        }

        private void Build()
        {
            const int BTN_RADIUS   = 6;
            const int BADGE_RADIUS = 4;

            TexHeader      = MakeTex(C_Header);
            TexToolbar     = MakeTex(C_Toolbar);
            TexFilter      = MakeTex(C_Filter);
            TexColHead     = MakeTex(C_ColHead);
            TexRowEven     = MakeTex(C_RowEven);
            TexRowOdd      = MakeTex(C_RowOdd);
            TexRowHover    = MakeTex(C_RowHover);
            TexRowDirty    = MakeTex(C_RowDirty);
            TexRowInvalid  = MakeTex(C_RowInvalid);
            TexRowSelected = MakeTex(C_RowSelected);
            TexAddPanel    = MakeTex(C_AddPanel);
            TexFooter      = MakeTex(C_Footer);
            TexDivider     = MakeTex(C_Divider);
            TexWhite       = MakeTex(Color.white);
            TexString      = MakeRoundedTex(C_String  * 0.38f + Color.black * 0.62f, BADGE_RADIUS);
            TexInt         = MakeRoundedTex(C_Int     * 0.35f + Color.black * 0.65f, BADGE_RADIUS);
            TexFloat       = MakeRoundedTex(C_Float   * 0.32f + Color.black * 0.68f, BADGE_RADIUS);
            TexBtnSave     = MakeRoundedTex(C_BtnSave,    BTN_RADIUS); TexBtnSaveH   = MakeRoundedTex(C_BtnSaveH,    BTN_RADIUS);
            TexBtnDel      = MakeRoundedTex(C_BtnDel,     BTN_RADIUS); TexBtnDelH    = MakeRoundedTex(C_BtnDelH,     BTN_RADIUS);
            TexBtnAdd      = MakeRoundedTex(C_BtnAdd,     BTN_RADIUS); TexBtnAddH    = MakeRoundedTex(C_BtnAddH,     BTN_RADIUS);
            TexBtnRef      = MakeRoundedTex(C_BtnRef,     BTN_RADIUS); TexBtnRefH    = MakeRoundedTex(C_BtnRefH,     BTN_RADIUS);
            TexBtnDngr     = MakeRoundedTex(C_BtnDngr,    BTN_RADIUS); TexBtnDngrH   = MakeRoundedTex(C_BtnDngrH,   BTN_RADIUS);
            TexBtnCopy     = MakeRoundedTex(C_BtnCopy,    BTN_RADIUS); TexBtnCopyH   = MakeRoundedTex(C_BtnCopyH,   BTN_RADIUS);
            TexBtnRename   = MakeRoundedTex(C_BtnRename,  BTN_RADIUS); TexBtnRenameH = MakeRoundedTex(C_BtnRenameH, BTN_RADIUS);
            TexBtnReset    = MakeRoundedTex(C_BtnReset,   BTN_RADIUS); TexBtnResetH  = MakeRoundedTex(C_BtnResetH,  BTN_RADIUS);
            TexBtnLock     = MakeRoundedTex(C_BtnLock,    BTN_RADIUS); TexBtnLockH   = MakeRoundedTex(C_BtnLockH,   BTN_RADIUS);
            TexFilterOn    = MakeRoundedTex(C_FilterOn,   BADGE_RADIUS); TexFilterOnH  = MakeRoundedTex(C_FilterOnH,  BADGE_RADIUS);
            TexFilterOff   = MakeRoundedTex(C_FilterOff,  BADGE_RADIUS); TexFilterOffH = MakeRoundedTex(C_FilterOffH, BADGE_RADIUS);
            TexFieldBg     = MakeTex(new Color(0.094f, 0.094f, 0.133f));
            TexFieldErr    = MakeTex(C_FieldErr);
            TexClear       = MakeTex(new Color(0, 0, 0, 0));
            TexAccentBar   = MakeTex(C_Accent);
            TexImpNew         = MakeRoundedTex(C_ImpNew,         BADGE_RADIUS);
            TexImpChanged     = MakeRoundedTex(C_ImpChanged,     BADGE_RADIUS);
            TexImpTypeChanged = MakeRoundedTex(C_ImpTypeChanged, BADGE_RADIUS);
            TexImpUnchanged   = MakeRoundedTex(C_ImpUnchanged,   BADGE_RADIUS);
            TexImpSkipped     = MakeRoundedTex(C_ImpSkipped,     BADGE_RADIUS);
            TexPreviewBg      = MakeTex(new Color(0.133f, 0.133f, 0.180f));
            TexPreviewHeader  = MakeTex(new Color(0.102f, 0.102f, 0.153f));

            StTitle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16, fontStyle = FontStyle.Bold,
                normal   = { textColor = C_TextPri },
            };
            StSubtitle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10, normal = { textColor = C_TextSec },
            };
            StColHead = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = C_TextSec },
            };
            StKeyLabel = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11, clipping = TextClipping.Clip,
                normal   = { textColor = C_TextPri },
            };
            StKeyDirty = new GUIStyle(StKeyLabel)
            {
                fontStyle = FontStyle.Bold, normal = { textColor = C_TextDirty },
            };
            StBadge = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal   = { textColor = Color.white },
            };
            StTextField = new GUIStyle(EditorStyles.label)
            {
                fontSize = 11, clipping = TextClipping.Clip,
                normal   = { textColor = C_TextPri, background = TexClear },
                focused  = { textColor = C_TextAcc, background = TexClear },
                active   = { textColor = C_TextPri, background = TexClear },
            };
            StTextField.normal.scaledBackgrounds  = null;
            StTextField.focused.scaledBackgrounds = null;
            StTextField.active.scaledBackgrounds  = null;
            StEnumPopup = new GUIStyle(EditorStyles.popup)
            {
                fontSize = 11,
                normal   = { textColor = C_TextPri, background = TexClear },
                hover    = { textColor = C_TextPri, background = TexClear },
            };
            StEnumPopup.normal.scaledBackgrounds = null;
            StEnumPopup.hover.scaledBackgrounds  = null;
            StInputLabel = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9, normal = { textColor = C_TextSec },
            };
            StSectionLabel = new GUIStyle(EditorStyles.label)
            {
                fontSize = 9, fontStyle = FontStyle.Bold, normal = { textColor = C_Accent },
            };
            StBtnSave   = Btn(TexBtnSave,   TexBtnSaveH,   Color.white);
            StBtnDel    = Btn(TexBtnDel,    TexBtnDelH,    Color.white);
            StBtnAdd    = Btn(TexBtnAdd,    TexBtnAddH,    Color.white);
            StBtnRef    = Btn(TexBtnRef,    TexBtnRefH,    C_TextPri);
            StBtnDngr   = Btn(TexBtnDngr,  TexBtnDngrH,   new Color(1f, 0.72f, 0.72f));
            StBtnCopy   = Btn(TexBtnCopy,  TexBtnCopyH,   C_TextSec);
            StBtnRename = Btn(TexBtnRename,TexBtnRenameH, C_TextPri);
            StBtnReset  = Btn(TexBtnReset, TexBtnResetH,  C_TextSec);
            StBtnLock   = Btn(TexBtnLock,  TexBtnLockH,   new Color(0.72f, 1f, 0.72f));
            StFilterOn  = Btn(TexFilterOn, TexFilterOnH,  Color.white);
            StFilterOff = Btn(TexFilterOff,TexFilterOffH, C_TextSec);
            StStatusOk  = new GUIStyle(EditorStyles.label) { fontSize = 11, normal = { textColor = C_StatusOk  } };
            StStatusErr = new GUIStyle(EditorStyles.label) { fontSize = 11, normal = { textColor = C_StatusErr } };
            StBadgeString = MakeBadge(TexString, C_String);
            StBadgeInt    = MakeBadge(TexInt,    C_Int);
            StBadgeFloat  = MakeBadge(TexFloat,  C_Float);
            StSearchIcon  = new GUIStyle { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = C_TextSec } };
            StFooterRight = new GUIStyle(StSubtitle) { alignment = TextAnchor.MiddleRight };
            StImpNew         = MakeBadge(TexImpNew,         Color.white);
            StImpChanged     = MakeBadge(TexImpChanged,     Color.white);
            StImpTypeChanged = MakeBadge(TexImpTypeChanged, Color.white);
            StImpUnchanged   = MakeBadge(TexImpUnchanged,   Color.white);
            StImpSkipped     = MakeBadge(TexImpSkipped,     C_TextSec);
            StImpOldVal = new GUIStyle(EditorStyles.label)
            {
                fontSize = 10, clipping = TextClipping.Clip,
                normal   = { textColor = C_TextSec },
            };
            StImpHeader = new GUIStyle(EditorStyles.label)
            {
                fontSize  = 13, fontStyle = FontStyle.Bold,
                normal    = { textColor = C_TextPri, background = TexPreviewHeader },
                alignment = TextAnchor.MiddleLeft,
                padding   = new RectOffset(12, 12, 0, 0),
            };
            StImpConfirm = Btn(TexBtnSave, TexBtnSaveH, Color.white);
            StImpCancel  = Btn(TexBtnDngr, TexBtnDngrH, new Color(1f, 0.72f, 0.72f));
        }

        // ── Factory helpers ──────────────────────────────────────────────────────

        private GUIStyle MakeBadge(Texture2D tex, Color textColor)
        {
            const int BADGE_RADIUS = 4;
            var s = new GUIStyle(StBadge)
            {
                border = new RectOffset(BADGE_RADIUS, BADGE_RADIUS, BADGE_RADIUS, BADGE_RADIUS),
                normal = { background = tex, textColor = textColor },
            };
            s.normal.scaledBackgrounds = null;
            return s;
        }

        private static GUIStyle Btn(Texture2D norm, Texture2D hov, Color textColor)
        {
            const int BTN_RADIUS = 6;
            var s = new GUIStyle(GUI.skin.button)
            {
                fontSize  = 11, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                border    = new RectOffset(BTN_RADIUS, BTN_RADIUS, BTN_RADIUS, BTN_RADIUS),
                normal    = { background = norm, textColor = textColor },
                hover     = { background = hov,  textColor = textColor },
                active    = { background = hov,  textColor = textColor },
                focused   = { background = norm, textColor = textColor },
            };
            s.normal.scaledBackgrounds  = null;
            s.hover.scaledBackgrounds   = null;
            s.active.scaledBackgrounds  = null;
            s.focused.scaledBackgrounds = null;
            return s;
        }

        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixel(0, 0, c); t.Apply(); return t;
        }

        private static Texture2D MakeRoundedTex(Color color, int radius)
        {
            int size = radius * 2 + 2;
            var tex  = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags  = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode   = TextureWrapMode.Clamp;
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float qx   = Mathf.Max(0f, Mathf.Max(radius - px, px - (size - radius - 1)));
                    float qy   = Mathf.Max(0f, Mathf.Max(radius - py, py - (size - radius - 1)));
                    float dist = Mathf.Sqrt(qx * qx + qy * qy);
                    float a    = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(px, py, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}