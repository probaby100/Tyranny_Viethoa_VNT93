using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TyrannyVietHoa
{
    public static class LocalizationPatches
    {
        public static bool BypassEnglishLookup = false;
        private static bool _inVoFallback = false;

        private static readonly Dictionary<string, GlossaryEntry> EnglishGlossaryAliasMap =
            new Dictionary<string, GlossaryEntry>(StringComparer.OrdinalIgnoreCase);

        private static readonly FieldInfo FiCreditsObjects =
            typeof(Credits).GetField("m_CreditObjects", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo FiOnLanguageChanged =
            typeof(StringTableManager).GetField("OnLanguageChanged", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly MethodInfo MiBuildEntries =
            typeof(Game.Terminology).GetMethod("BuildEntries", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static void Apply(Harmony harmony)
        {
            // 1. Primary string lookup choke point (all 4 GetText overloads route here)
            MethodInfo mGetText = AccessTools.Method(
                typeof(StringTableManager),
                "GetText",
                new Type[] { typeof(string), typeof(int), typeof(Gender) }
            );
            if (mGetText == null) throw new MissingMethodException("StringTableManager.GetText(string, int, Gender)");
            harmony.Patch(mGetText, postfix: new HarmonyMethod(typeof(LocalizationPatches), "GetText_Postfix"));

            // 2. Female VO protection fallback (NEVER mutate FemaleVersionExists!)
            MethodInfo mGetVo = AccessTools.Method(
                typeof(Game.GameResources),
                "GetVOAssetForConversation",
                new Type[] { typeof(string), typeof(int), typeof(bool) }
            );
            if (mGetVo == null) throw new MissingMethodException("Game.GameResources.GetVOAssetForConversation");
            harmony.Patch(mGetVo, postfix: new HarmonyMethod(typeof(LocalizationPatches), "GetVOAsset_Postfix"));

            // 3. Glossary English Alias Map so all 20,660 [url=glossary:<en_key>] tags stay 100% immutable!
            MethodInfo mBuildEntries = AccessTools.Method(typeof(Game.Terminology), "BuildEntries", Type.EmptyTypes);
            if (mBuildEntries == null) throw new MissingMethodException("Game.Terminology.BuildEntries");
            harmony.Patch(mBuildEntries, postfix: new HarmonyMethod(typeof(LocalizationPatches), "BuildEntries_Postfix"));

            MethodInfo mGetGloss = AccessTools.Method(typeof(Game.Terminology), "GetGlossaryEntryByName", new Type[] { typeof(string) });
            if (mGetGloss == null) throw new MissingMethodException("Game.Terminology.GetGlossaryEntryByName");
            harmony.Patch(mGetGloss, postfix: new HarmonyMethod(typeof(LocalizationPatches), "GetGlossaryEntryByName_Postfix"));

            // 4. Credits <localized_text> translation
            MethodInfo mLoadCredits = AccessTools.Method(typeof(Credits), "LoadCredits", Type.EmptyTypes);
            if (mLoadCredits == null) throw new MissingMethodException("Credits.LoadCredits");
            harmony.Patch(mLoadCredits, postfix: new HarmonyMethod(typeof(LocalizationPatches), "LoadCredits_Postfix"));

            Doorstop.Entrypoint.Log("LocalizationPatches applied (5 Harmony hooks).");
        }

        public static void GetText_Postfix(string stringTableFilename, int stringID, Gender gender, ref string __result)
        {
            if (BypassEnglishLookup) return;
            TvhStore store = ModBootstrap.Store;
            ModConfig cfg = ModBootstrap.Config;
            if (store == null || cfg == null || cfg.Mode == TranslationMode.English) return;

            string translated;
            if (store.TryGetText(stringTableFilename, stringID, gender == Gender.Female, cfg.Mode, out translated))
            {
                __result = translated;
            }
        }

        public static void GetVOAsset_Postfix(string dialogueName, int nodeID, bool useFemale, ref VOAsset __result)
        {
            if (!useFemale || __result != null || _inVoFallback) return;
            try
            {
                _inVoFallback = true;
                __result = Game.GameResources.GetVOAssetForConversation(dialogueName, nodeID, false);
            }
            catch
            {
            }
            finally
            {
                _inVoFallback = false;
            }
        }

        public static void BuildEntries_Postfix(Game.Terminology __instance)
        {
            EnglishGlossaryAliasMap.Clear();
            if (__instance == null || __instance.GlossaryEntries == null || __instance.GlossaryEntries.Entries == null)
            {
                return;
            }

            try
            {
                BypassEnglishLookup = true;
                Term[] entries = __instance.GlossaryEntries.Entries;
                for (int i = 0; i < entries.Length; i++)
                {
                    GlossaryEntry ge = entries[i] as GlossaryEntry;
                    if (ge == null || ge.Title == null || ge.Title.StringID < 0) continue;

                    string rawEn = ge.Title.GetText();
                    if (string.IsNullOrEmpty(rawEn)) continue;
                    string stripped = Game.Terminology.StripGlossaryUrlTags(rawEn);
                    if (string.IsNullOrEmpty(stripped)) continue;
                    string key = stripped.Trim().ToLowerInvariant();
                    if (!EnglishGlossaryAliasMap.ContainsKey(key))
                    {
                        EnglishGlossaryAliasMap[key] = ge;
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("BuildEntries_Postfix warning: " + ex.Message);
            }
            finally
            {
                BypassEnglishLookup = false;
            }

            Doorstop.Entrypoint.Log("Terminology English alias map indexed: " + EnglishGlossaryAliasMap.Count + " entries.");
        }

        public static void GetGlossaryEntryByName_Postfix(string name, ref GlossaryEntry __result)
        {
            if (__result != null || string.IsNullOrEmpty(name)) return;
            GlossaryEntry found;
            if (EnglishGlossaryAliasMap.TryGetValue(name.Trim().ToLowerInvariant(), out found))
            {
                __result = found;
            }
        }

        public static void LoadCredits_Postfix(Credits __instance)
        {
            TvhStore store = ModBootstrap.Store;
            ModConfig cfg = ModBootstrap.Config;
            if (__instance == null || store == null || cfg == null || cfg.Mode == TranslationMode.English) return;
            if (FiCreditsObjects == null) return;

            try
            {
                List<GameObject> objs = FiCreditsObjects.GetValue(__instance) as List<GameObject>;
                if (objs == null) return;
                for (int i = 0; i < objs.Count; i++)
                {
                    GameObject go = objs[i];
                    if (go == null) continue;
                    UILabel lbl = go.GetComponent<UILabel>();
                    if (lbl == null || string.IsNullOrEmpty(lbl.text)) continue;
                    string tr;
                    if (store.TryGetCredit(lbl.text, cfg.Mode, out tr))
                    {
                        lbl.text = tr;
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("LoadCredits_Postfix warning: " + ex.Message);
            }
        }

        /// <summary>
        /// Refreshes all active static localized UI label components in the current scene.
        /// Must ONLY be called from MonoBehaviour.Update() or Start() (never from OnGUI!).
        /// </summary>
        public static void RefreshAllLocalizedLabels()
        {
            try
            {
                GUIStringLabel[] guiLabels = UnityEngine.Object.FindObjectsOfType<GUIStringLabel>();
                if (guiLabels != null)
                {
                    for (int i = 0; i < guiLabels.Length; i++)
                    {
                        GUIStringLabel gl = guiLabels[i];
                        if (gl != null && gl.DatabaseString != null && gl.DatabaseString.IsValidString)
                        {
                            try { gl.RefreshText(); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllLocalizedLabels (GUIStringLabel) warning: " + ex.Message);
            }

            try
            {
                DatabaseStringLabel[] dbLabels = UnityEngine.Object.FindObjectsOfType<DatabaseStringLabel>();
                if (dbLabels != null)
                {
                    for (int i = 0; i < dbLabels.Length; i++)
                    {
                        DatabaseStringLabel dl = dbLabels[i];
                        if (dl != null && dl.DatabaseString != null && dl.DatabaseString.IsValidString)
                        {
                            try { dl.RefreshText(); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllLocalizedLabels (DatabaseStringLabel) warning: " + ex.Message);
            }

            try
            {
                UnityUILocalizedText[] uguiLabels = UnityEngine.Object.FindObjectsOfType<UnityUILocalizedText>();
                if (uguiLabels != null)
                {
                    for (int i = 0; i < uguiLabels.Length; i++)
                    {
                        UnityUILocalizedText ul = uguiLabels[i];
                        if (ul != null && ul.DatabaseString != null && ul.DatabaseString.IsValidString)
                        {
                            try { ul.RefreshText(); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllLocalizedLabels (UnityUILocalizedText) warning: " + ex.Message);
            }

            try
            {
                UILocalize[] nguiLocs = UnityEngine.Object.FindObjectsOfType<UILocalize>();
                if (nguiLocs != null)
                {
                    for (int i = 0; i < nguiLocs.Length; i++)
                    {
                        UILocalize loc = nguiLocs[i];
                        if (loc != null)
                        {
                            try { loc.Localize(); } catch { }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllLocalizedLabels (UILocalize) warning: " + ex.Message);
            }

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
                Doorstop.Entrypoint.Log("RefreshAllLocalizedLabels (UILabel.MarkAsChanged) warning: " + ex.Message);
            }
        }

        /// <summary>
        /// Must ONLY be called from MonoBehaviour.Update() (never from OnGUI!).
        /// </summary>
        public static void RefreshLiveLocalization()
        {
            try
            {
                // 1. Rebuild Terminology glossary + English alias map
                if (Game.Terminology.Instance != null && MiBuildEntries != null)
                {
                    MiBuildEntries.Invoke(Game.Terminology.Instance, null);
                }

                // 2. Notify StringTableManager.OnLanguageChanged listeners while keeping CurrentLanguage = "english"
                if (FiOnLanguageChanged != null && StringTableManager.CurrentLanguage != null)
                {
                    StringTableManager.LanguageChanged cb = FiOnLanguageChanged.GetValue(null) as StringTableManager.LanguageChanged;
                    if (cb != null)
                    {
                        cb(StringTableManager.CurrentLanguage);
                    }
                }

                // 3. Explicitly refresh static GUIStringLabel / DatabaseStringLabel / UnityUILocalizedText / UILocalize
                RefreshAllLocalizedLabels();

                // 4. Refresh active conversation or World Map Event window if open
                if (UIConversationManager.Instance != null && UIConversationManager.IsInConversation())
                {
                    UIConversationManager.Instance.ForceRefresh = true;
                    UIConversationManager.Instance.CheckRecreateContent();
                }
                if (UIWMEConversationManager.Instance != null && UIWMEConversationManager.IsInConversation())
                {
                    UIWMEConversationManager.Instance.ForceRefresh = true;
                    UIWMEConversationManager.Instance.CheckRecreateContent();
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshLiveLocalization warning: " + ex.Message);
            }
        }
    }
}
