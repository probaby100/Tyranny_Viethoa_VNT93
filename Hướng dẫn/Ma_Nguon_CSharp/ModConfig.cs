using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace TyrannyVietHoa
{
    public enum TranslationMode
    {
        Vi100 = 0,
        Vi50 = 1,
        English = 2
    }

    public sealed class ModConfig
    {
        public TranslationMode Mode = TranslationMode.Vi100;
        public TranslationMode LastVietnameseMode = TranslationMode.Vi100;
        public string FontPack = "Lora_VH";
        public float FontScaleMultiplier = 1.00f;
        public float LineSpacingRatio = 0.26f;
        public bool FirstLaunchPickerShown = false;
        public bool ShowHotkeyHint = true;

        private string _configPath;

        public static ModConfig Load(string modDir)
        {
            ModConfig cfg = new ModConfig();
            cfg._configPath = Path.Combine(modDir, "config.ini");
            if (!File.Exists(cfg._configPath))
            {
                cfg.Save();
                return cfg;
            }

            try
            {
                string[] lines = File.ReadAllLines(cfg._configPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i].Trim();
                    if (raw.Length == 0 || raw[0] == '#' || raw[0] == ';' || raw[0] == '[') continue;
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = raw.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = raw.Substring(eq + 1).Trim();

                    if (key == "mode")
                    {
                        cfg.Mode = ParseMode(val, TranslationMode.Vi100);
                        if (cfg.Mode != TranslationMode.English) cfg.LastVietnameseMode = cfg.Mode;
                    }
                    else if (key == "last_vi_mode")
                    {
                        TranslationMode m = ParseMode(val, TranslationMode.Vi100);
                        if (m != TranslationMode.English) cfg.LastVietnameseMode = m;
                    }
                    else if (key == "font_pack")
                    {
                        if (string.Equals(val, "BeVietnamPro", StringComparison.OrdinalIgnoreCase))
                            cfg.FontPack = "BeVietnamPro";
                        else
                            cfg.FontPack = "Lora_VH";
                    }
                    else if (key == "font_scale")
                    {
                        float f;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out f))
                        {
                            if (f < 0.80f) f = 0.80f;
                            if (f > 1.35f) f = 1.35f;
                            cfg.FontScaleMultiplier = f;
                        }
                    }
                    else if (key == "line_spacing_ratio")
                    {
                        float ls;
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out ls))
                        {
                            if (ls < 0.00f) ls = 0.00f;
                            if (ls > 0.50f) ls = 0.50f;
                            cfg.LineSpacingRatio = ls;
                        }
                    }
                    else if (key == "first_launch_shown")
                    {
                        cfg.FirstLaunchPickerShown = string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) || val == "1";
                    }
                    else if (key == "show_hotkey_hint")
                    {
                        cfg.ShowHotkeyHint = !(string.Equals(val, "false", StringComparison.OrdinalIgnoreCase) || val == "0");
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModConfig.Load warning: " + ex.Message);
            }

            return cfg;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(_configPath)) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Tyranny Viet Hoa - Cau hinh hien thi");
                sb.AppendLine("# mode: vi100 | vi50 | en");
                sb.AppendLine("# font_pack: Lora_VH | BeVietnamPro");
                sb.AppendLine("[General]");
                sb.AppendLine("mode=" + ModeToString(Mode));
                sb.AppendLine("last_vi_mode=" + ModeToString(LastVietnameseMode));
                sb.AppendLine("font_pack=" + FontPack);
                sb.AppendLine("font_scale=" + FontScaleMultiplier.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("line_spacing_ratio=" + LineSpacingRatio.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("first_launch_shown=" + (FirstLaunchPickerShown ? "true" : "false"));
                sb.AppendLine("show_hotkey_hint=" + (ShowHotkeyHint ? "true" : "false"));
                File.WriteAllText(_configPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModConfig.Save warning: " + ex.Message);
            }
        }

        public static string ModeToString(TranslationMode m)
        {
            if (m == TranslationMode.Vi50) return "vi50";
            if (m == TranslationMode.English) return "en";
            return "vi100";
        }

        public static TranslationMode ParseMode(string s, TranslationMode fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            string low = s.Trim().ToLowerInvariant();
            if (low == "vi100" || low == "100") return TranslationMode.Vi100;
            if (low == "vi50" || low == "50") return TranslationMode.Vi50;
            if (low == "en" || low == "english" || low == "0") return TranslationMode.English;
            return fallback;
        }
    }
}
