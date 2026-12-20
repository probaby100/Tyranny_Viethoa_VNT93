using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TyrannyVietHoa
{
    /// <summary>
    /// Clean IMGUI overlay (Ctrl+F10, F9, F11) with ZERO heavy calls inside OnGUI().
    /// All state changes enqueue actions drained strictly inside Update().
    /// Stateless input blocking via Harmony Prefixes (never mutates persistent pause/input flags).
    /// </summary>
    public sealed class OverlayUI : MonoBehaviour
    {
        public static OverlayUI Instance { get; private set; }
        public static bool IsVisible { get; private set; }

        private static int _postCloseCooldownFrames = 0;
        private readonly Queue<Action> _pendingActions = new Queue<Action>();
        private int _pendingRefreshDelayFrames = -1;
        private bool _pendingFontRefresh = false;

        private string _toastText = string.Empty;
        private float _toastUntil = 0f;
        private bool _stylesBuilt = false;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _toastStyle;
        private Texture2D _bgTex;
        private Texture2D _btnTex;
        private Texture2D _btnActiveTex;

        private static readonly MethodInfo MiUpdateTimeScale =
            typeof(TimeController).GetMethod("UpdateTimeScale", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);

        public static bool IsBlockingInput
        {
            get { return IsVisible || _postCloseCooldownFrames > 0; }
        }

        public static void ApplyInputHooks(Harmony harmony)
        {
            HarmonyMethod blockVoid = new HarmonyMethod(typeof(OverlayUI), "BlockVoid_Prefix");
            HarmonyMethod blockBool = new HarmonyMethod(typeof(OverlayUI), "BlockBool_Prefix");

            PatchIfPresent(harmony, typeof(UICamera), "ProcessMouse", Type.EmptyTypes, blockVoid);
            PatchIfPresent(harmony, typeof(UICamera), "ProcessTouches", Type.EmptyTypes, blockVoid);
            PatchIfPresent(harmony, typeof(UICamera), "ProcessOthers", Type.EmptyTypes, blockVoid);
            PatchIfPresent(harmony, typeof(CameraControl), "DoUpdate", Type.EmptyTypes, blockVoid);
            PatchIfPresent(harmony, typeof(UIWindowManager), "get_KeyInputAvailable", Type.EmptyTypes, blockBool);

            PatchIfPresent(harmony, typeof(GameInput), "GetControlDown", new Type[] { typeof(MappedControl), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetControlUp", new Type[] { typeof(MappedControl), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetControl", new Type[] { typeof(MappedControl), typeof(bool), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetMouseButtonDown", new Type[] { typeof(int), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetMouseButtonUp", new Type[] { typeof(int), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetKeyDown", new Type[] { typeof(KeyCode), typeof(bool) }, blockBool);
            PatchIfPresent(harmony, typeof(GameInput), "GetKeyUp", new Type[] { typeof(KeyCode), typeof(bool) }, blockBool);

            // Stateless auto-pause while overlay is visible
            MethodInfo mTimeScale = AccessTools.Method(typeof(TimeController), "UpdateTimeScale", Type.EmptyTypes);
            if (mTimeScale != null)
            {
                harmony.Patch(mTimeScale, postfix: new HarmonyMethod(typeof(OverlayUI), "UpdateTimeScale_Postfix"));
            }

            Doorstop.Entrypoint.Log("OverlayUI stateless input & pause hooks applied.");
        }

        private static void PatchIfPresent(Harmony h, Type t, string methodName, Type[] args, HarmonyMethod prefix)
        {
            MethodInfo m = AccessTools.Method(t, methodName, args);
            if (m == null)
            {
                throw new MissingMethodException(t.FullName + "." + methodName);
            }
            h.Patch(m, prefix: prefix);
        }

        public static bool BlockVoid_Prefix()
        {
            return !IsBlockingInput;
        }

        public static bool BlockBool_Prefix(ref bool __result)
        {
            if (IsBlockingInput)
            {
                __result = false;
                return false;
            }
            return true;
        }

        public static void UpdateTimeScale_Postfix()
        {
            if (IsVisible)
            {
                Time.timeScale = 0f;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;

            if (ModBootstrap.Config != null && !ModBootstrap.Config.FirstLaunchPickerShown)
            {
                IsVisible = true;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RequestLocalizationRefresh();
        }

        public void RequestLocalizationRefresh()
        {
            // Defer to Update() by 1 frame so all scene MonoBehaviour.Start() methods finish first
            if (_pendingRefreshDelayFrames < 1)
            {
                _pendingRefreshDelayFrames = 1;
            }
        }

        public void RequestStartupFontAndLabelRefresh()
        {
            _pendingFontRefresh = true;
            RequestLocalizationRefresh();
        }

        private void Update()
        {
            if (_postCloseCooldownFrames > 0)
            {
                _postCloseCooldownFrames--;
            }

            if (_pendingRefreshDelayFrames >= 0)
            {
                if (_pendingRefreshDelayFrames == 0)
                {
                    _pendingRefreshDelayFrames = -1;
                    if (_pendingFontRefresh)
                    {
                        _pendingFontRefresh = false;
                        FontPatches.ApplyActiveFontLive();
                    }
                    LocalizationPatches.RefreshAllLocalizedLabels();
                }
                else
                {
                    _pendingRefreshDelayFrames--;
                }
            }

            // Drain actions queued from OnGUI strictly inside Update() (safe from Job/Render races!)
            while (_pendingActions.Count > 0)
            {
                Action act = _pendingActions.Dequeue();
                try
                {
                    if (act != null) act();
                }
                catch (Exception ex)
                {
                    Doorstop.Entrypoint.Log("OverlayUI queued action error: " + ex);
                }
            }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (ctrl && Input.GetKeyDown(KeyCode.F10))
            {
                ToggleOverlay();
                return;
            }

            if (IsVisible && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseOverlay();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                ModConfig cfg = ModBootstrap.Config;
                if (cfg != null)
                {
                    if (cfg.Mode == TranslationMode.English)
                        ApplyMode(cfg.LastVietnameseMode);
                    else
                        ApplyMode(TranslationMode.English);
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.F11))
            {
                ModBootstrap.ReloadDictionary();
                LocalizationPatches.RefreshLiveLocalization();
                ShowToast("Đã tải lại từ điển tiếng Việt!");
            }
        }

        private void ToggleOverlay()
        {
            if (IsVisible) CloseOverlay();
            else
            {
                FontPatches.ResolveOverlayFontsOnce();
                IsVisible = true;
            }
        }

        private void CloseOverlay()
        {
            IsVisible = false;
            _postCloseCooldownFrames = 3;
            if (ModBootstrap.Config != null && !ModBootstrap.Config.FirstLaunchPickerShown)
            {
                ModBootstrap.Config.FirstLaunchPickerShown = true;
                ModBootstrap.Config.Save();
            }
            if (TimeController.Instance != null && MiUpdateTimeScale != null)
            {
                MiUpdateTimeScale.Invoke(TimeController.Instance, null);
            }
        }

        private void ApplyMode(TranslationMode newMode)
        {
            ModConfig cfg = ModBootstrap.Config;
            if (cfg == null) return;
            cfg.Mode = newMode;
            if (newMode != TranslationMode.English)
            {
                cfg.LastVietnameseMode = newMode;
            }
            cfg.Save();
            LocalizationPatches.RefreshLiveLocalization();

            string label = newMode == TranslationMode.Vi100 ? "TIẾNG VIỆT 100%"
                : (newMode == TranslationMode.Vi50 ? "TIẾNG VIỆT 50%" : "TIẾNG ANH GỐC");
            ShowToast("Chế độ hiển thị: " + label);
        }

        private void ApplyFontPack(string packId)
        {
            ModConfig cfg = ModBootstrap.Config;
            if (cfg == null) return;
            cfg.FontPack = packId;
            cfg.Save();
            FontPatches.ApplyActiveFontLive();
            ShowToast("Phông chữ: " + (packId == "BeVietnamPro" ? "Be Vietnam Pro" : "Lora (Gốc)"));
        }

        private void ApplyLineSpacing(float ratio, string label)
        {
            ModConfig cfg = ModBootstrap.Config;
            if (cfg == null) return;
            cfg.LineSpacingRatio = ratio;
            cfg.Save();
            FontPatches.RefreshAllLabelsLayout();
            ShowToast("Giãn dòng đoạn văn: " + label);
        }

        public void ShowToast(string msg)
        {
            _toastText = msg;
            _toastUntil = Time.realtimeSinceStartup + 3.0f;
        }

        private void EnsureStyles()
        {
            if (_stylesBuilt) return;
            _stylesBuilt = true;

            _bgTex = MakeSolidTex(new Color(0.11f, 0.08f, 0.06f, 0.94f));
            _btnTex = MakeSolidTex(new Color(0.22f, 0.16f, 0.12f, 0.95f));
            _btnActiveTex = MakeSolidTex(new Color(0.55f, 0.34f, 0.14f, 0.98f));

            Font reg = FontPatches.GetOverlayRegularFont();
            Font bold = FontPatches.GetOverlayBoldFont();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _bgTex;
            _boxStyle.padding = new RectOffset(16, 16, 14, 14);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 18;
            _titleStyle.fontStyle = bold != null ? FontStyle.Normal : FontStyle.Bold;
            _titleStyle.alignment = TextAnchor.MiddleCenter;
            _titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.55f, 1f);
            if (bold != null) _titleStyle.font = bold;

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 14;
            _labelStyle.normal.textColor = new Color(0.92f, 0.89f, 0.83f, 1f);
            if (reg != null) _labelStyle.font = reg;

            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.fontSize = 14;
            _buttonStyle.normal.background = _btnTex;
            _buttonStyle.hover.background = _btnActiveTex;
            _buttonStyle.normal.textColor = Color.white;
            if (reg != null) _buttonStyle.font = reg;

            _activeButtonStyle = new GUIStyle(_buttonStyle);
            _activeButtonStyle.normal.background = _btnActiveTex;
            _activeButtonStyle.normal.textColor = new Color(1f, 0.96f, 0.85f, 1f);
            if (bold != null) _activeButtonStyle.font = bold;

            _toastStyle = new GUIStyle(GUI.skin.box);
            _toastStyle.normal.background = _bgTex;
            _toastStyle.normal.textColor = new Color(0.96f, 0.85f, 0.58f, 1f);
            _toastStyle.fontSize = 15;
            _toastStyle.alignment = TextAnchor.MiddleCenter;
            if (reg != null) _toastStyle.font = reg;
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            Texture2D t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            t.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            return t;
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (!string.IsNullOrEmpty(_toastText) && Time.realtimeSinceStartup < _toastUntil)
            {
                Rect tr = new Rect((Screen.width - 420f) * 0.5f, 24f, 420f, 36f);
                GUI.Box(tr, _toastText, _toastStyle);
            }

            if (!IsVisible) return;

            ModConfig cfg = ModBootstrap.Config;
            if (cfg == null) return;

            float w = 480f;
            float h = 408f;
            Rect panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(panel, string.Empty, _boxStyle);

            GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 14f, panel.width - 36f, panel.height - 28f));
            GUILayout.Label("TYRANNY — VIỆT HÓA", _titleStyle);
            GUILayout.Space(10f);

            GUILayout.Label("Chế độ hiển thị ngôn ngữ:", _labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("TIẾNG VIỆT 100%", cfg.Mode == TranslationMode.Vi100 ? _activeButtonStyle : _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { ApplyMode(TranslationMode.Vi100); });
            }
            if (GUILayout.Button("TIẾNG VIỆT 50%", cfg.Mode == TranslationMode.Vi50 ? _activeButtonStyle : _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { ApplyMode(TranslationMode.Vi50); });
            }
            if (GUILayout.Button("ENGLISH", cfg.Mode == TranslationMode.English ? _activeButtonStyle : _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { ApplyMode(TranslationMode.English); });
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(12f);
            GUILayout.Label("Phông chữ hiển thị:", _labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lora (Phông gốc)", cfg.FontPack == "Lora_VH" ? _activeButtonStyle : _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { ApplyFontPack("Lora_VH"); });
            }
            if (GUILayout.Button("Be Vietnam Pro", cfg.FontPack == "BeVietnamPro" ? _activeButtonStyle : _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { ApplyFontPack("BeVietnamPro"); });
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(12f);
            GUILayout.Label("Giãn dòng đoạn văn:", _labelStyle);
            GUILayout.BeginHorizontal();
            bool isTight = cfg.LineSpacingRatio < 0.10f;
            bool isWide = cfg.LineSpacingRatio >= 0.32f;
            bool isStd = !isTight && !isWide;
            if (GUILayout.Button("Gọn (Gốc)", isTight ? _activeButtonStyle : _buttonStyle, GUILayout.Height(32f)))
            {
                _pendingActions.Enqueue(delegate { ApplyLineSpacing(0.00f, "Gọn (Gốc)"); });
            }
            if (GUILayout.Button("Chuẩn (+26%)", isStd ? _activeButtonStyle : _buttonStyle, GUILayout.Height(32f)))
            {
                _pendingActions.Enqueue(delegate { ApplyLineSpacing(0.26f, "Chuẩn (+26%)"); });
            }
            if (GUILayout.Button("Thoáng (+36%)", isWide ? _activeButtonStyle : _buttonStyle, GUILayout.Height(32f)))
            {
                _pendingActions.Enqueue(delegate { ApplyLineSpacing(0.36f, "Thoáng (+36%)"); });
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(14f);
            TvhStore st = ModBootstrap.Store;
            string info = st != null
                ? ("Gói từ điển: " + st.BuildTag + " (" + st.EntryCount + " chuỗi, " + st.CreditCount + " credits)")
                : "Chưa nạp được tệp tyranny_viethoa.tvh";
            GUILayout.Label(info, _labelStyle);
            GUILayout.Label("Phím tắt: Ctrl+F10 (Bảng chọn)  •  F9 (Đảo Việt/Anh)  •  F11 (Tải lại)", _labelStyle);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Đóng bảng điều khiển (ESC)", _buttonStyle, GUILayout.Height(34f)))
            {
                _pendingActions.Enqueue(delegate { CloseOverlay(); });
            }
            GUILayout.EndArea();
        }
    }
}
