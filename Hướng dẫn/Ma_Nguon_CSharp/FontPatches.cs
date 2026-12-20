using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TyrannyVietHoa
{
    public static class FontPatches
    {
        public sealed class FontPack
        {
            public string Id;
            public AssetBundle Bundle;
            public Font Regular;
            public Font Italic;
            public Font Bold;
            public Font BoldItalic;
            public Font Vermont;
            public Font VermontItalic;
            public Font VermontBold;
            public Font VermontBoldItalic;
            public bool Valid;
        }

        private static readonly Dictionary<string, FontPack> LoadedPacks =
            new Dictionary<string, FontPack>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> LoadAttempted =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Maps "<targetFontId>:<rootOrigMatId>" -> single reused cloned Material (bounded to <= ~10 total)
        private static readonly Dictionary<string, Material> ClonedMaterialCache =
            new Dictionary<string, Material>(StringComparer.Ordinal);

        // Maps cloned Material instanceID -> root original Material (prevents M1 -> M2 -> M3 cloning chains!)
        private static readonly Dictionary<int, Material> CloneToRootMaterial =
            new Dictionary<int, Material>();

        // Maps cloned Material instanceID -> target Font instanceID (fast O(1) check)
        private static readonly Dictionary<int, int> CloneToTargetFontId =
            new Dictionary<int, int>();

        // Maps target Font instanceID -> list of cloned Materials using that Font (fast O(1) texture sync)
        private static readonly Dictionary<int, List<Material>> ClonesByFontId =
            new Dictionary<int, List<Material>>();

        private static readonly List<Font> PinnedFonts = new List<Font>();
        private static readonly List<Material> PinnedMaterials = new List<Material>();
        private static readonly List<Texture> PinnedTextures = new List<Texture>();

        private static Font _overlayRegular;
        private static Font _overlayBold;
        private static bool _overlayFontsResolved;
        private static bool _textureRebuiltSubscribed;
        private static bool _inTextureRebuilt;

        private static readonly MethodInfo MiCapitularPrepare =
            typeof(UICapitularLabel).GetMethod("Prepare", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly MethodInfo MiCapitularRefresh =
            typeof(UICapitularLabel).GetMethod("RefreshLabels", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly FieldInfo FiFontSpacingY =
            typeof(UIFont).GetField("mSpacingY", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiFontReplacement =
            typeof(UIFont).GetField("mReplacement", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiLabelFont =
            typeof(UILabel).GetField("mFont", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiLabelSize =
            typeof(UILabel).GetField("mSize", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiLabelProcessedText =
            typeof(UILabel).GetField("mProcessedText", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiLabelLastScale =
            typeof(UILabel).GetField("mLastScale", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly HashSet<int> ConquestBannerLabelIds = new HashSet<int>();
        private static readonly HashSet<int> AutoFitShrunkLabelIds = new HashSet<int>();

        private static int _spacingDepth = 0;

        public struct SpacingScope
        {
            public UIFont Font;
            public int OrigSpacingY;
        }

        public static void Apply(Harmony harmony)
        {
            // 1. Dynamic font manager Get(...) — O(1) idempotent Vietnamese face swap (NO MarkAsDirty, NO leak!)
            MethodInfo mGetFont = AccessTools.Method(
                typeof(UIDynamicFontManager),
                "Get",
                new Type[]
                {
                    typeof(UIDynamicFontSize),
                    typeof(UIDynamicFontManager.FontClass),
                    typeof(FontStyle),
                    typeof(int),
                    typeof(bool),
                    typeof(bool)
                }
            );
            if (mGetFont == null) throw new MissingMethodException("UIDynamicFontManager.Get(...)");
            harmony.Patch(mGetFont, postfix: new HarmonyMethod(typeof(FontPatches), "DynamicFontGet_Postfix"));

            // 2. Dynamic font manager Awake — subscribe texture rebuild & warm-load active pack
            MethodInfo mAwake = AccessTools.Method(typeof(UIDynamicFontManager), "Awake", Type.EmptyTypes);
            if (mAwake == null) throw new MissingMethodException("UIDynamicFontManager.Awake");
            harmony.Patch(mAwake, postfix: new HarmonyMethod(typeof(FontPatches), "DynamicFontAwake_Postfix"));

            // 3. Vietnamese Drop-Cap fix on UICapitularLabel.set_text (handles Đ, Ă, Â, Ê, Ô, Ơ, Ư, Á..Ý)
            MethodInfo mCapSetText = AccessTools.Method(typeof(UICapitularLabel), "set_text", new Type[] { typeof(string) });
            if (mCapSetText == null) throw new MissingMethodException("UICapitularLabel.set_text");
            harmony.Patch(mCapSetText, postfix: new HarmonyMethod(typeof(FontPatches), "CapitularSetText_Postfix"));

            // 4-9. Multi-line Vietnamese leading (strictly preserves 0px shift on single-line buttons/headers!)
            HarmonyMethod hmSpacingPre = new HarmonyMethod(typeof(FontPatches), "UIFontSpacing_Prefix");
            HarmonyMethod hmSpacingFin = new HarmonyMethod(typeof(FontPatches), "UIFontSpacing_Finalizer");

            MethodInfo mPrint = AccessTools.Method(
                typeof(UIFont),
                "Print",
                new Type[]
                {
                    typeof(string),
                    typeof(Color32),
                    typeof(BetterList<Vector3>),
                    typeof(BetterList<Vector2>),
                    typeof(BetterList<Color32>),
                    typeof(bool),
                    typeof(UIFont.SymbolStyle),
                    typeof(UIFont.Alignment),
                    typeof(int),
                    typeof(bool),
                    typeof(UIFont.IndentationData)
                }
            );
            if (mPrint == null) throw new MissingMethodException("UIFont.Print(11)");
            harmony.Patch(mPrint, prefix: hmSpacingPre, finalizer: hmSpacingFin);

            MethodInfo mCalcSize = AccessTools.Method(
                typeof(UIFont),
                "CalculatePrintedSize",
                new Type[] { typeof(string), typeof(bool), typeof(UIFont.SymbolStyle) }
            );
            if (mCalcSize == null) throw new MissingMethodException("UIFont.CalculatePrintedSize(3)");
            harmony.Patch(mCalcSize, prefix: hmSpacingPre, finalizer: hmSpacingFin);

            MethodInfo mExactPos = AccessTools.Method(
                typeof(UIFont),
                "PrintExactCharacterPositions",
                new Type[]
                {
                    typeof(string),
                    typeof(BetterList<Vector3>),
                    typeof(BetterList<int>),
                    typeof(bool),
                    typeof(UIFont.SymbolStyle),
                    typeof(UIFont.Alignment),
                    typeof(int),
                    typeof(bool),
                    typeof(UIFont.IndentationData)
                }
            );
            if (mExactPos == null) throw new MissingMethodException("UIFont.PrintExactCharacterPositions(9)");
            harmony.Patch(mExactPos, prefix: hmSpacingPre, finalizer: hmSpacingFin);

            MethodInfo mConsoleLineH = AccessTools.Method(typeof(UIConsoleText), "get_LineHeight", Type.EmptyTypes);
            if (mConsoleLineH == null) throw new MissingMethodException("UIConsoleText.get_LineHeight()");
            harmony.Patch(mConsoleLineH, postfix: new HarmonyMethod(typeof(FontPatches), "ConsoleTextLineHeight_Postfix"));

            MethodInfo mConvRecreate = AccessTools.Method(typeof(UIConversationManager), "CheckRecreateContent", Type.EmptyTypes);
            if (mConvRecreate == null) throw new MissingMethodException("UIConversationManager.CheckRecreateContent()");
            harmony.Patch(
                mConvRecreate,
                prefix: new HarmonyMethod(typeof(FontPatches), "ConvCheckRecreate_Prefix"),
                finalizer: new HarmonyMethod(typeof(FontPatches), "ConvCheckRecreate_Finalizer")
            );

            MethodInfo mWmeConvRecreate = AccessTools.Method(typeof(UIWMEConversationManager), "CheckRecreateContent", Type.EmptyTypes);
            if (mWmeConvRecreate == null) throw new MissingMethodException("UIWMEConversationManager.CheckRecreateContent()");
            harmony.Patch(
                mWmeConvRecreate,
                prefix: new HarmonyMethod(typeof(FontPatches), "WmeConvCheckRecreate_Prefix"),
                finalizer: new HarmonyMethod(typeof(FontPatches), "ConvCheckRecreate_Finalizer")
            );

            // 10-11. Single-line auto-fit guard for Conquest year splash & large (>=36px) unbounded single-line titles
            MethodInfo mConquestYearShow = AccessTools.Method(
                typeof(UIConquestYearInfo),
                "Show",
                new Type[] { typeof(int), typeof(int), typeof(Color) }
            );
            if (mConquestYearShow == null) throw new MissingMethodException("UIConquestYearInfo.Show(int,int,Color)");
            harmony.Patch(
                mConquestYearShow,
                prefix: new HarmonyMethod(typeof(FontPatches), "ConquestYearInfoShow_Prefix"),
                postfix: new HarmonyMethod(typeof(FontPatches), "ConquestYearInfoShow_Postfix")
            );

            MethodInfo mLabelProcessText = AccessTools.Method(typeof(UILabel), "ProcessText", Type.EmptyTypes);
            if (mLabelProcessText == null) throw new MissingMethodException("UILabel.ProcessText()");
            harmony.Patch(
                mLabelProcessText,
                postfix: new HarmonyMethod(typeof(FontPatches), "UILabelProcessText_Postfix")
            );

            EnsureTextureRebuiltSubscribed();
            Doorstop.Entrypoint.Log("FontPatches applied (11 Harmony hooks incl. multi-line Vietnamese leading + banner auto-fit + Font.textureRebuilt, O(1) cache-safe).");
        }

        private static bool IsMultiLineText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int nl = text.IndexOf('\n');
            if (nl < 0) return false;
            for (int i = nl + 1; i < text.Length; i++)
            {
                char c = text[i];
                if (c != ' ' && c != '\r' && c != '\n' && c != '\t')
                {
                    return true;
                }
            }
            return false;
        }

        private static UIFont GetLeafFont(UIFont f)
        {
            if (f == null || FiFontReplacement == null) return f;
            int guard = 0;
            while (f != null && guard < 8)
            {
                UIFont rep = FiFontReplacement.GetValue(f) as UIFont;
                if (rep == null) return f;
                f = rep;
                guard++;
            }
            return f;
        }

        private static int GetExtraLineSpacing(UIFont leafFont)
        {
            if (leafFont == null || !leafFont.isDynamic) return 0;
            ModConfig cfg = ModBootstrap.Config;
            if (cfg != null)
            {
                if (cfg.Mode == TranslationMode.English) return 0;
                if (cfg.LineSpacingRatio <= 0.001f) return 0;
            }
            float ratio = (cfg != null) ? cfg.LineSpacingRatio : 0.26f;
            int sz = leafFont.size;
            if (sz <= 0) return 0;
            int extra = Mathf.RoundToInt(sz * ratio);
            if (extra < 2) extra = 2;
            if (extra > 16) extra = 16;
            return extra;
        }

        public static void UIFontSpacing_Prefix(UIFont __instance, string __0, out int __state)
        {
            __state = int.MinValue;
            if (_spacingDepth > 0 || __instance == null || FiFontSpacingY == null || FiFontReplacement == null) return;
            if (FiFontReplacement.GetValue(__instance) != null) return;
            if (!IsMultiLineText(__0)) return;
            int extra = GetExtraLineSpacing(__instance);
            if (extra <= 0) return;

            int orig = (int)FiFontSpacingY.GetValue(__instance);
            __state = orig;
            _spacingDepth++;
            FiFontSpacingY.SetValue(__instance, orig + extra);
        }

        public static Exception UIFontSpacing_Finalizer(Exception __exception, UIFont __instance, int __state)
        {
            if (__state != int.MinValue)
            {
                if (__instance != null && FiFontSpacingY != null)
                {
                    FiFontSpacingY.SetValue(__instance, __state);
                }
                if (_spacingDepth > 0) _spacingDepth--;
            }
            return __exception;
        }

        public static void ConsoleTextLineHeight_Postfix(UIConsoleText __instance, ref float __result)
        {
            if (__instance == null || __instance.textLabel == null || __instance.textLabel.font == null) return;
            if (_spacingDepth > 0) return;
            UIFont leaf = GetLeafFont(__instance.textLabel.font);
            int extra = GetExtraLineSpacing(leaf);
            if (extra > 0)
            {
                __result += extra;
            }
        }

        private static SpacingScope BeginFontSpacingScope(UIConsoleText list)
        {
            SpacingScope sc = new SpacingScope();
            if (_spacingDepth > 0 || list == null || list.textLabel == null || list.textLabel.font == null || FiFontSpacingY == null)
            {
                return sc;
            }
            UIFont leaf = GetLeafFont(list.textLabel.font);
            int extra = GetExtraLineSpacing(leaf);
            if (extra <= 0) return sc;

            int orig = (int)FiFontSpacingY.GetValue(leaf);
            sc.Font = leaf;
            sc.OrigSpacingY = orig;
            _spacingDepth++;
            FiFontSpacingY.SetValue(leaf, orig + extra);
            return sc;
        }

        public static void ConvCheckRecreate_Prefix(UIConversationManager __instance, out SpacingScope __state)
        {
            __state = (__instance != null) ? BeginFontSpacingScope(__instance.ConversationTextList) : new SpacingScope();
        }

        public static void WmeConvCheckRecreate_Prefix(UIWMEConversationManager __instance, out SpacingScope __state)
        {
            __state = (__instance != null) ? BeginFontSpacingScope(__instance.ConversationTextList) : new SpacingScope();
        }

        public static Exception ConvCheckRecreate_Finalizer(Exception __exception, SpacingScope __state)
        {
            if (__state.Font != null)
            {
                if (FiFontSpacingY != null)
                {
                    FiFontSpacingY.SetValue(__state.Font, __state.OrigSpacingY);
                }
                if (_spacingDepth > 0) _spacingDepth--;
            }
            return __exception;
        }

        public static void RefreshAllLabelsLayout()
        {
            try
            {
                if (UILabel.AllLabels != null)
                {
                    for (int i = 0; i < UILabel.AllLabels.Count; i++)
                    {
                        UILabel lbl = UILabel.AllLabels[i];
                        if (lbl != null && lbl.enabled && lbl.gameObject != null && lbl.gameObject.activeInHierarchy)
                        {
                            lbl.MarkAsChanged();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllLabelsLayout warning: " + ex.Message);
            }
        }

        private static void RegisterConquestBannerLabel(UILabel lbl, bool forceSingleLine)
        {
            if (lbl == null) return;
            if (ConquestBannerLabelIds.Count > 64) ConquestBannerLabelIds.Clear();
            ConquestBannerLabelIds.Add(lbl.GetInstanceID());
            if (forceSingleLine)
            {
                if (lbl.lineWidth != 0) lbl.lineWidth = 0;
                if (lbl.maxLineCount != 1) lbl.maxLineCount = 1;
            }
        }

        public static void ConquestYearInfoShow_Prefix(UIConquestYearInfo __instance)
        {
            if (__instance == null) return;
            RegisterConquestBannerLabel(__instance.InfoLabel, true);
            RegisterConquestBannerLabel(__instance.YearLabel, false);
        }

        public static void ConquestYearInfoShow_Postfix(UIConquestYearInfo __instance)
        {
            if (__instance == null) return;
            FitSingleLineBannerLabel(__instance.InfoLabel, true, true);
            FitSingleLineBannerLabel(__instance.YearLabel, true, true);
        }

        public static void UILabelProcessText_Postfix(UILabel __instance)
        {
            FitSingleLineBannerLabel(__instance, false, false);
        }

        private static float GetParentScaleX(Transform t, Transform rootTransform)
        {
            float sx = 1f;
            if (t == null) return sx;
            Transform cur = t.parent;
            int guard = 0;
            while (cur != null && cur != rootTransform && guard < 32)
            {
                float ax = Mathf.Abs(cur.localScale.x);
                if (ax > 0.0001f) sx *= ax;
                cur = cur.parent;
                guard++;
            }
            return sx;
        }

        private static bool RestoreAutoFitScale(UILabel label, int id, float baseScale)
        {
            AutoFitShrunkLabelIds.Remove(id);
            Transform tr = label.cachedTransform;
            if (tr == null) return false;
            Vector3 cur = tr.localScale;
            if (Mathf.Abs(cur.x - baseScale) > 0.01f || Mathf.Abs(cur.y - baseScale) > 0.01f)
            {
                Vector3 next = new Vector3(baseScale, baseScale, cur.z);
                tr.localScale = next;
                if (FiLabelLastScale != null)
                {
                    FiLabelLastScale.SetValue(label, next);
                }
                return true;
            }
            return false;
        }

        private static void FitSingleLineBannerLabel(UILabel label, bool forceBanner, bool markChangedOnResize)
        {
            if (label == null || FiLabelFont == null || FiLabelSize == null || FiLabelProcessedText == null) return;

            UIFont f = FiLabelFont.GetValue(label) as UIFont;
            if (f == null) return;
            UIFont leaf = GetLeafFont(f);
            if (leaf == null || !leaf.isDynamic) return;

            int id = label.GetInstanceID();
            bool isConquestBanner = forceBanner || ConquestBannerLabelIds.Contains(id);
            bool wasShrunk = AutoFitShrunkLabelIds.Contains(id);

            float pixelSize = (leaf.pixelSize > 0.0001f) ? leaf.pixelSize : 1f;
            float baseScale = leaf.size * pixelSize;
            if (baseScale <= 0.001f) return;

            // Fast O(1) early exit for normal UI / dialogue / tooltip labels
            if (!isConquestBanner && !wasShrunk && (baseScale < 36f || label.lineWidth > 0 || label.shrinkToFit))
            {
                return;
            }

            string processed = FiLabelProcessedText.GetValue(label) as string;
            if (string.IsNullOrEmpty(processed) || processed.IndexOf('\n') >= 0)
            {
                if (wasShrunk && RestoreAutoFitScale(label, id, baseScale) && markChangedOnResize)
                {
                    label.MarkAsChanged();
                }
                return;
            }

            Vector2 sz = (Vector2)FiLabelSize.GetValue(label);
            if (sz.x <= 0.001f) return;

            UIRoot root = (label.gameObject != null) ? NGUITools.FindInParents<UIRoot>(label.gameObject) : null;
            float aspect = (Screen.height > 0) ? ((float)Screen.width / (float)Screen.height) : (16f / 9f);
            float viewportWidth = (root != null && root.activeHeight > 0)
                ? (root.activeHeight * aspect)
                : ((Screen.width > 0) ? (float)Screen.width : 1920f);

            float parentScaleX = GetParentScaleX(label.cachedTransform, root != null ? root.transform : null);
            float unscaledWidth = sz.x / pixelSize;
            float denom = unscaledWidth * parentScaleX;
            if (denom <= 0.001f) return;

            float rawWidth = denom * baseScale;
            float widthFraction = isConquestBanner ? 0.86f : 0.88f;
            float maxAllowedWidth = viewportWidth * widthFraction;

            if (rawWidth > maxAllowedWidth)
            {
                float fitScale = Mathf.Floor(maxAllowedWidth / denom);
                if (fitScale < 12f) fitScale = 12f;
                if (fitScale > baseScale) fitScale = baseScale;

                bool resized = false;
                Transform tr = label.cachedTransform;
                if (tr != null)
                {
                    Vector3 cur = tr.localScale;
                    if (Mathf.Abs(cur.x - fitScale) > 0.01f || Mathf.Abs(cur.y - fitScale) > 0.01f)
                    {
                        Vector3 next = new Vector3(fitScale, fitScale, cur.z);
                        tr.localScale = next;
                        if (FiLabelLastScale != null)
                        {
                            FiLabelLastScale.SetValue(label, next);
                        }
                        resized = true;
                    }
                }
                if (AutoFitShrunkLabelIds.Count > 256) AutoFitShrunkLabelIds.Clear();
                AutoFitShrunkLabelIds.Add(id);
                if (resized && markChangedOnResize)
                {
                    label.MarkAsChanged();
                }
            }
            else if (wasShrunk)
            {
                if (RestoreAutoFitScale(label, id, baseScale) && markChangedOnResize)
                {
                    label.MarkAsChanged();
                }
            }
        }

        private static void EnsureTextureRebuiltSubscribed()
        {
            if (_textureRebuiltSubscribed) return;
            _textureRebuiltSubscribed = true;
            Font.textureRebuilt += OnFontTextureRebuilt;
        }

        private static void OnFontTextureRebuilt(Font rebuiltFont)
        {
            if (_inTextureRebuilt || rebuiltFont == null || rebuiltFont.material == null) return;
            Texture newTex = rebuiltFont.material.mainTexture;
            if (newTex == null) return;

            _inTextureRebuilt = true;
            try
            {
                List<Material> mats;
                if (ClonesByFontId.TryGetValue(rebuiltFont.GetInstanceID(), out mats) && mats != null)
                {
                    for (int i = 0; i < mats.Count; i++)
                    {
                        Material m = mats[i];
                        if (m != null && m.mainTexture != newTex)
                        {
                            m.mainTexture = newTex;
                        }
                    }
                }

                UILabel.MarkAllChanged(rebuiltFont);
            }
            catch
            {
            }
            finally
            {
                _inTextureRebuilt = false;
            }
        }

        public static void WarmLoadPacks()
        {
            EnsureTextureRebuiltSubscribed();
            GetActivePack();
            EnsurePackLoaded("BeVietnamPro");
            ResolveOverlayFontsOnce();
        }

        public static FontPack EnsurePackLoaded(string packId)
        {
            if (string.IsNullOrEmpty(packId)) packId = "Lora_VH";
            FontPack existing;
            if (LoadedPacks.TryGetValue(packId, out existing))
            {
                return existing.Valid ? existing : null;
            }
            if (LoadAttempted.Contains(packId)) return null;
            LoadAttempted.Add(packId);

            string bundlePath = Path.Combine(Path.Combine(Path.Combine(ModBootstrap.ModDir, "fonts"), packId), "fonts.bundle");
            if (!File.Exists(bundlePath))
            {
                Doorstop.Entrypoint.Log("Font pack bundle missing: " + bundlePath);
                return null;
            }

            try
            {
                AssetBundle ab = AssetBundle.LoadFromFile(bundlePath);
                if (ab == null)
                {
                    Doorstop.Entrypoint.Log("AssetBundle.LoadFromFile returned null: " + bundlePath);
                    return null;
                }
                PinAsset(ab);

                FontPack pack = new FontPack();
                pack.Id = packId;
                pack.Bundle = ab;
                pack.Regular = LoadAndValidateFace(ab, "lora-regular", true);
                pack.Italic = LoadAndValidateFace(ab, "lora-italic", false) ?? pack.Regular;
                pack.Bold = LoadAndValidateFace(ab, "lora-bold", false) ?? pack.Regular;
                pack.BoldItalic = LoadAndValidateFace(ab, "lora-bolditalic", false) ?? pack.Bold;
                pack.Vermont = LoadAndValidateFace(ab, "lora-vermont-regular", false) ?? pack.Regular;
                pack.VermontItalic = LoadAndValidateFace(ab, "lora-vermont-italic", false) ?? pack.Vermont;
                pack.VermontBold = LoadAndValidateFace(ab, "lora-vermont-bold", false) ?? pack.Vermont;
                pack.VermontBoldItalic = LoadAndValidateFace(ab, "lora-vermont-bolditalic", false) ?? pack.VermontBold;
                pack.Valid = (pack.Regular != null);

                LoadedPacks[packId] = pack;
                Doorstop.Entrypoint.Log("Loaded font pack '" + packId + "': Valid=" + pack.Valid +
                    " Reg=" + (pack.Regular != null ? pack.Regular.name : "null") +
                    " Verm=" + (pack.Vermont != null ? pack.Vermont.name : "null") +
                    " VermBold=" + (pack.VermontBold != null ? pack.VermontBold.name : "null"));
                return pack.Valid ? pack : null;
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("EnsurePackLoaded(" + packId + ") error: " + ex);
                return null;
            }
        }

        private static Font LoadAndValidateFace(AssetBundle ab, string containerKey, bool requireBody)
        {
            Font f = ab.LoadAsset<Font>(containerKey);
            if (f == null)
            {
                Font[] all = ab.LoadAllAssets<Font>();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].name.IndexOf(containerKey, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            f = all[i];
                            break;
                        }
                    }
                }
            }
            string failReason;
            if (!ValidateLoadedFont(f, requireBody, out failReason))
            {
                Doorstop.Entrypoint.Log("Font validation failed for key '" + containerKey + "': " + failReason);
                return null;
            }

            PinAsset(f);
            PinnedFonts.Add(f);
            if (f.material != null)
            {
                PinAsset(f.material);
                PinnedMaterials.Add(f.material);
                if (f.material.mainTexture != null)
                {
                    PinAsset(f.material.mainTexture);
                    PinnedTextures.Add(f.material.mainTexture);
                }
            }
            return f;
        }

        private static bool ValidateLoadedFont(Font f, bool requireBody, out string failReason)
        {
            failReason = null;
            if (f == null) { failReason = "Font asset is null"; return false; }
            if (!f.dynamic) { failReason = "Font '" + f.name + "' is not dynamic"; return false; }
            if (f.material == null) { failReason = "Font '" + f.name + "' material is null"; return false; }
            if (!f.HasCharacter('A') || !f.HasCharacter('\u0110')) { failReason = "Font '" + f.name + "' missing A or Đ"; return false; }
            if (requireBody && (!f.HasCharacter('\u0111') || !f.HasCharacter('\u1EC7'))) { failReason = "Font '" + f.name + "' missing đ or ệ"; return false; }

            try
            {
                f.RequestCharactersInTexture("A\u0110\u0111\u1EC7", 24, FontStyle.Normal);
                CharacterInfo ci;
                if (!f.GetCharacterInfo('\u0110', out ci, 24, FontStyle.Normal)) { failReason = "Font '" + f.name + "' GetCharacterInfo(Đ) returned false"; return false; }
                if (f.material.mainTexture == null || f.material.mainTexture.width <= 0) { failReason = "Font '" + f.name + "' mainTexture null or 0-width"; return false; }
            }
            catch (Exception ex)
            {
                failReason = "Font '" + f.name + "' exception: " + ex.Message;
                return false;
            }
            return true;
        }

        /// <summary>
        /// Pins non-GameObject Unity assets (Font, Material, Texture, AssetBundle) permanently across scene loads.
        /// NEVER call DontDestroyOnLoad on assets — Unity 5.4 logs errors for non-root-GameObject calls!
        /// </summary>
        private static void PinAsset(UnityEngine.Object obj)
        {
            if (obj == null) return;
            obj.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        public static FontPack GetActivePack()
        {
            ModConfig cfg = ModBootstrap.Config;
            string packId = (cfg != null && !string.IsNullOrEmpty(cfg.FontPack)) ? cfg.FontPack : "Lora_VH";
            FontPack p = EnsurePackLoaded(packId);
            if (p == null && !string.Equals(packId, "Lora_VH", StringComparison.OrdinalIgnoreCase))
            {
                p = EnsurePackLoaded("Lora_VH");
            }
            return p;
        }

        private static Font SelectFace(FontPack pack, string origFontName, FontStyle style, out bool isDedicatedStyledFace)
        {
            isDedicatedStyledFace = false;
            if (pack == null || !pack.Valid) return null;

            bool isVermont = !string.IsNullOrEmpty(origFontName) &&
                             origFontName.IndexOf("Vermont", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isVermont && pack.Vermont != null)
            {
                if (style == FontStyle.BoldAndItalic && pack.VermontBoldItalic != null)
                {
                    isDedicatedStyledFace = (pack.VermontBoldItalic != pack.Vermont);
                    return pack.VermontBoldItalic;
                }
                if (style == FontStyle.Bold && pack.VermontBold != null)
                {
                    isDedicatedStyledFace = (pack.VermontBold != pack.Vermont);
                    return pack.VermontBold;
                }
                if (style == FontStyle.Italic && pack.VermontItalic != null)
                {
                    isDedicatedStyledFace = (pack.VermontItalic != pack.Vermont);
                    return pack.VermontItalic;
                }
                return pack.Vermont;
            }

            if (style == FontStyle.BoldAndItalic && pack.BoldItalic != null)
            {
                isDedicatedStyledFace = (pack.BoldItalic != pack.Regular);
                return pack.BoldItalic;
            }
            if (style == FontStyle.Bold && pack.Bold != null)
            {
                isDedicatedStyledFace = (pack.Bold != pack.Regular);
                return pack.Bold;
            }
            if (style == FontStyle.Italic && pack.Italic != null)
            {
                isDedicatedStyledFace = (pack.Italic != pack.Regular);
                return pack.Italic;
            }
            return pack.Regular;
        }

        private static Material GetOrCloneMaterial(Material currentMat, Font targetFont)
        {
            if (targetFont == null) return currentMat;
            if (currentMat == null) return targetFont.material;

            int targetFontId = targetFont.GetInstanceID();
            int curMatId = currentMat.GetInstanceID();

            // Fast-path: if currentMat is ALREADY our cached clone for this exact targetFont, reuse directly!
            int existingFontId;
            if (CloneToTargetFontId.TryGetValue(curMatId, out existingFontId) && existingFontId == targetFontId)
            {
                if (targetFont.material != null && targetFont.material.mainTexture != null &&
                    currentMat.mainTexture != targetFont.material.mainTexture)
                {
                    currentMat.mainTexture = targetFont.material.mainTexture;
                }
                return currentMat;
            }

            // If currentMat was a clone for a previous font pack, unwrap back to the root original material
            Material rootOrigMat = currentMat;
            Material unwrapped;
            if (CloneToRootMaterial.TryGetValue(curMatId, out unwrapped) && unwrapped != null)
            {
                rootOrigMat = unwrapped;
            }

            string key = targetFontId.ToString() + ":" + rootOrigMat.GetInstanceID().ToString();
            Material cached;
            if (ClonedMaterialCache.TryGetValue(key, out cached) && cached != null)
            {
                if (targetFont.material != null && targetFont.material.mainTexture != null &&
                    cached.mainTexture != targetFont.material.mainTexture)
                {
                    cached.mainTexture = targetFont.material.mainTexture;
                }
                return cached;
            }

            Material clone = new Material(rootOrigMat);
            clone.name = rootOrigMat.name + " [" + targetFont.name + "]";
            if (targetFont.material != null && targetFont.material.mainTexture != null)
            {
                clone.mainTexture = targetFont.material.mainTexture;
            }
            PinAsset(clone);
            PinnedMaterials.Add(clone);

            int cloneId = clone.GetInstanceID();
            ClonedMaterialCache[key] = clone;
            CloneToRootMaterial[cloneId] = rootOrigMat;
            CloneToTargetFontId[cloneId] = targetFontId;

            List<Material> list;
            if (!ClonesByFontId.TryGetValue(targetFontId, out list))
            {
                list = new List<Material>();
                ClonesByFontId[targetFontId] = list;
            }
            list.Add(clone);
            return clone;
        }

        /// <summary>
        /// Strictly O(1), allocation-free on cache hit, and NEVER calls UIFont.MarkAsDirty()
        /// (which would scan all 12,000+ scene objects via FindActive&lt;UILabel&gt; on every font lookup!).
        /// </summary>
        private static void ApplyFaceToUIFont(UIFont uiFont, FontPack pack, FontStyle requestedStyle)
        {
            if (uiFont == null || !uiFont.isDynamic || pack == null || !pack.Valid) return;

            Font cur = uiFont.dynamicFont;
            string curName = cur != null ? cur.name : string.Empty;
            bool dedicated;
            Font target = SelectFace(pack, curName, requestedStyle, out dedicated);
            if (target == null) return;

            FontStyle targetStyle = dedicated ? FontStyle.Normal : requestedStyle;
            Material origMat = uiFont.material;
            Material targetMat = (origMat != null) ? GetOrCloneMaterial(origMat, target) : target.material;

            // Idempotent O(1) early exit — zero work on repeat UIDynamicFontManager.Get() cache hits!
            if (cur == target && uiFont.dynamicFontStyle == targetStyle && origMat == targetMat)
            {
                return;
            }

            if (cur != target)
            {
                uiFont.dynamicFont = target;
            }
            if (uiFont.dynamicFontStyle != targetStyle)
            {
                uiFont.dynamicFontStyle = targetStyle;
            }
            if (targetMat != null && uiFont.material != targetMat)
            {
                uiFont.material = targetMat;
            }
        }

        public static void DynamicFontAwake_Postfix(UIDynamicFontManager __instance)
        {
            WarmLoadPacks();
        }

        public static void DynamicFontGet_Postfix(FontStyle style, ref UIFont __result)
        {
            if (__result == null) return;
            FontPack pack = GetActivePack();
            if (pack == null) return;
            ApplyFaceToUIFont(__result, pack, style);
        }

        public static void CapitularSetText_Postfix(UICapitularLabel __instance, string value)
        {
            if (__instance == null || string.IsNullOrEmpty(value)) return;
            try
            {
                string prepared = value;
                if (MiCapitularPrepare != null)
                {
                    prepared = MiCapitularPrepare.Invoke(__instance, new object[] { value }) as string;
                }
                if (string.IsNullOrEmpty(prepared)) return;

                char first = prepared[0];
                // Vanilla UICapitularLabel only treats ASCII A-Z/a-z/0-9 as drop-cap initials.
                // Fix for Vietnamese accented/Đ letters (codepoint > 127 && char.IsLetter):
                if (first > 127 && char.IsLetter(first))
                {
                    if (__instance.CapitalLabel != null)
                    {
                        __instance.CapitalLabel.text = char.ToUpper(first).ToString();
                    }
                    if (__instance.LowerLabel != null)
                    {
                        __instance.LowerLabel.text = string.Empty;
                    }
                    if (__instance.LowerLabel2 != null)
                    {
                        __instance.LowerLabel2.text = string.Empty;
                    }
                    if (__instance.TextLabel != null)
                    {
                        __instance.TextLabel.text = prepared.Length > 1 ? prepared.Substring(1) : string.Empty;
                    }
                    if (MiCapitularRefresh != null)
                    {
                        MiCapitularRefresh.Invoke(__instance, null);
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Live hot-swap of active Vietnamese font pack. MUST ONLY be called from Update()!
        /// Strictly O(N) — calls ReloadAllFonts() once (which handles ClearFontCache internally),
        /// sweeps standalone UIFonts without O(N^2) MarkAsDirty, then marks active UILabels changed once.
        /// </summary>
        public static void ApplyActiveFontLive()
        {
            FontPack pack = GetActivePack();
            if (pack == null) return;

            try
            {
                // 1. Update base EspRegular font template
                if (UIDynamicFontManager.Instance != null && UIDynamicFontManager.Instance.EspRegular != null)
                {
                    ApplyFaceToUIFont(UIDynamicFontManager.Instance.EspRegular, pack, FontStyle.Normal);
                }

                // 2. Reload all UIDynamicFontSize labels (internally calls ClearFontCache once + SetFont)
                UIDynamicFontSize.ReloadAllFonts();

                // 3. Sweep standalone UIFont objects lacking UIDynamicFontSize (no per-font MarkAsDirty!)
                UIFont[] allUiFonts = Resources.FindObjectsOfTypeAll<UIFont>();
                if (allUiFonts != null)
                {
                    for (int i = 0; i < allUiFonts.Length; i++)
                    {
                        UIFont uf = allUiFonts[i];
                        if (uf != null && uf.isDynamic && uf.dynamicFont != null)
                        {
                            ApplyFaceToUIFont(uf, pack, uf.dynamicFontStyle);
                        }
                    }
                }

                // 4. Single O(N) pass marking active UILabels changed
                if (UILabel.AllLabels != null)
                {
                    for (int i = 0; i < UILabel.AllLabels.Count; i++)
                    {
                        UILabel lbl = UILabel.AllLabels[i];
                        if (lbl != null && lbl.enabled && lbl.gameObject != null && lbl.gameObject.activeInHierarchy)
                        {
                            lbl.MarkAsChanged();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ApplyActiveFontLive warning: " + ex.Message);
            }
        }

        public static void ResolveOverlayFontsOnce()
        {
            if (_overlayFontsResolved) return;
            _overlayFontsResolved = true;

            FontPack bvp = EnsurePackLoaded("BeVietnamPro");
            if (bvp != null && bvp.Valid)
            {
                _overlayRegular = bvp.Regular;
                _overlayBold = bvp.Bold ?? bvp.Regular;
                return;
            }

            FontPack lora = EnsurePackLoaded("Lora_VH");
            if (lora != null && lora.Valid)
            {
                _overlayRegular = lora.Regular;
                _overlayBold = lora.Bold ?? lora.Regular;
            }
        }

        public static Font GetOverlayRegularFont()
        {
            return _overlayRegular;
        }

        public static Font GetOverlayBoldFont()
        {
            return _overlayBold ?? _overlayRegular;
        }
    }
}
