using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace TyrannyVietHoa
{
    public static class ModBootstrap
    {
        public static string ModDir { get; private set; }
        public static ModConfig Config { get; private set; }
        public static TvhStore Store { get; private set; }

        private static bool _initialized;
        private static Harmony _harmony;

        public static void Initialize(string modDir)
        {
            if (_initialized) return;
            _initialized = true;
            ModDir = modDir;

            try
            {
                Config = ModConfig.Load(modDir);
                Doorstop.Entrypoint.Log("Config loaded: Mode=" + Config.Mode + ", FontPack=" + Config.FontPack);

                ReloadDictionary();

                _harmony = new Harmony("com.tyranny.viethoa.ram");
                LocalizationPatches.Apply(_harmony);
                FontPatches.Apply(_harmony);
                OverlayUI.ApplyInputHooks(_harmony);

                // Attach OverlayUI host once UIMainMenuManager awakes, and schedule label refresh on Start
                System.Reflection.MethodInfo mMainAwake = AccessTools.Method(typeof(UIMainMenuManager), "Awake", Type.EmptyTypes);
                if (mMainAwake != null)
                {
                    _harmony.Patch(mMainAwake, postfix: new HarmonyMethod(typeof(ModBootstrap), "EnsureOverlayHost_Postfix"));
                }

                System.Reflection.MethodInfo mMainStart = AccessTools.Method(typeof(UIMainMenuManager), "Start", Type.EmptyTypes);
                if (mMainStart != null)
                {
                    _harmony.Patch(mMainStart, postfix: new HarmonyMethod(typeof(ModBootstrap), "OnMainMenuStart_Postfix"));
                }

                Doorstop.Entrypoint.Log("TyrannyVietHoa initialized successfully.");
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModBootstrap.Initialize error: " + ex);
            }
        }

        public static void ReloadDictionary()
        {
            string tvhPath = Path.Combine(ModDir, "tyranny_viethoa.tvh");
            try
            {
                if (File.Exists(tvhPath))
                {
                    Store = TvhStore.Load(tvhPath);
                    Doorstop.Entrypoint.Log("Loaded TVH dictionary: tag=" + Store.BuildTag +
                        ", tables=" + Store.TableCount + ", entries=" + Store.EntryCount + ", credits=" + Store.CreditCount);
                }
                else
                {
                    Doorstop.Entrypoint.Log("TVH dictionary not found at " + tvhPath);
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ReloadDictionary error: " + ex);
            }
        }

        public static void EnsureOverlayHost_Postfix()
        {
            try
            {
                if (OverlayUI.Instance == null)
                {
                    GameObject go = new GameObject("TyrannyVietHoa_OverlayHost");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    go.AddComponent<OverlayUI>();
                    Doorstop.Entrypoint.Log("OverlayUI host spawned on UIMainMenuManager.Awake.");
                }
                FontPatches.WarmLoadPacks();
                if (OverlayUI.Instance != null)
                {
                    OverlayUI.Instance.RequestStartupFontAndLabelRefresh();
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("EnsureOverlayHost_Postfix warning: " + ex.Message);
            }
        }

        public static void OnMainMenuStart_Postfix()
        {
            try
            {
                if (Store == null)
                {
                    ReloadDictionary();
                }
                if (OverlayUI.Instance != null)
                {
                    OverlayUI.Instance.RequestLocalizationRefresh();
                }
                else
                {
                    LocalizationPatches.RefreshAllLocalizedLabels();
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("OnMainMenuStart_Postfix warning: " + ex.Message);
            }
        }
    }
}
