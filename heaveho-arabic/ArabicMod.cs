// Heave Ho Arabic translation (BepInEx 5 plugin).
// Replaces the English language with Arabic: texts from ar.txt, an OS font with Arabic glyphs,
// letter joining (presentation forms) and right-to-left line layout for legacy UnityEngine.UI.Text.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HeaveHoArabic
{
    [BepInPlugin("heaveho.arabic", "Heave Ho Arabic", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin Instance;
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<string> FontNames;
        public static ConfigEntry<float> FontScale;
        public static ConfigEntry<bool> BoldTitles;
        public static Dictionary<string, string> Texts = new Dictionary<string, string>();
        static Dictionary<string, string> shapedCache = new Dictionary<string, string>();
        static Font font;

        void Awake()
        {
            Instance = this;
            Enabled = Config.Bind("General", "Enabled", true, "Show Arabic instead of English (choose English in the game's language menu).");
            FontNames = Config.Bind("General", "FontNames", "Tahoma,Arial,Segoe UI,Microsoft YaHei,Malgun Gothic,Yu Gothic", "Windows fonts to use, first one that exists wins (must contain Arabic letters).");
            FontScale = Config.Bind("General", "FontScale", 1.0f, "Text size multiplier for Arabic.");
            BoldTitles = Config.Bind("General", "BoldTitles", true, "Use bold for big titles.");
            LoadTexts();
            new Harmony("heaveho.arabic").PatchAll();
            Logger.LogInfo("Arabic loaded: " + Texts.Count + " texts");
        }

        void LoadTexts()
        {
            string path = Path.Combine(Path.GetDirectoryName(Info.Location), "ar.txt");
            if (!File.Exists(path)) { Logger.LogError("ar.txt not found at " + path); return; }
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                Texts[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Replace("\\n", "\n");
            }
        }

        public static bool Active
        {
            get
            {
                if (!Enabled.Value || GameManager.Instance == null) return false;
                LocalizationManager lm = GameManager.Instance.GetLocalizationManager();
                return lm != null && lm.GetCurrentLanguage() == LocalizationManager.eLanguage.EN;
            }
        }

        public static string GetShaped(string key)
        {
            string s;
            if (shapedCache.TryGetValue(key, out s)) return s;
            string t;
            if (!Texts.TryGetValue(key, out t)) return null;
            s = Arabic.Shape(t);
            shapedCache[key] = s;
            return s;
        }

        public static void Log(string m) { Instance.Logger.LogInfo(m); }
        public static Font GetFont()
        {
            if (font == null)
            {
                Log("creating font");
                string[] names = FontNames.Value.Split(',');
                for (int i = 0; i < names.Length; i++) names[i] = names[i].Trim();
                font = Font.CreateDynamicFontFromOSFont(names, 32);
                font.name = "ArabicOSFont";
                Log("font created");
            }
            return font;
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetTextFromLoca")]
    static class GetTextPatch
    {
        static bool Prefix(string key, ref string __result)
        {
            if (!Plugin.Active || key == null) return true;
            string s = Plugin.GetShaped(key);
            if (s == null) return true;
            __result = s;
            return false;
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetCurrentLanguageFont")]
    static class GetFontPatch
    {
        static bool Prefix(ref Font __result)
        {
            if (!Plugin.Active) return true;
            __result = Plugin.GetFont();
            return false;
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetFontRatio")]
    static class GetFontRatioPatch
    {
        static void Postfix(ref float __result)
        {
            if (Plugin.Active) __result *= Plugin.FontScale.Value;
        }
    }

    // After the game writes a localized string into a Text, lay it out right-to-left.
    [HarmonyPatch(typeof(Localization), "SetText")]
    static class SetTextPatch
    {
        static void Postfix(Localization __instance)
        {
            Text t = __instance.GetComponent<Text>();
            if (t == null) return;
            RtlText r = __instance.GetComponent<RtlText>();
            bool arabic = Plugin.Active && Arabic.HasArabic(t.text);
            if (!arabic)
            {
                if (r != null) r.Disable();
                return;
            }
            if (r == null) r = __instance.gameObject.AddComponent<RtlText>();
            r.Set(t, t.text, __instance.FontType == LocalizationManager.eFontType.BIG);
        }
    }

    public class RtlText : MonoBehaviour
    {
        Text text;
        string logical;
        bool active;
        bool saved;
        int origMax;
        FontStyle origStyle;
        TextAnchor origAlign;
        Vector2 lastSize = new Vector2(-1, -1);
        string lastOut;

        public void Set(Text t, string logicalText, bool big)
        {
            text = t;
            if (!saved)
            {
                origMax = t.resizeTextMaxSize;
                origStyle = t.fontStyle;
                origAlign = t.alignment;
                saved = true;
            }
            if (big && Plugin.BoldTitles.Value && origStyle == FontStyle.Normal) t.fontStyle = FontStyle.Bold;
            if (origAlign == TextAnchor.UpperLeft) t.alignment = TextAnchor.UpperRight;
            else if (origAlign == TextAnchor.MiddleLeft) t.alignment = TextAnchor.MiddleRight;
            else if (origAlign == TextAnchor.LowerLeft) t.alignment = TextAnchor.LowerRight;
            logical = logicalText;
            active = true;
            Apply();
        }

        public void Disable()
        {
            if (!active) return;
            active = false;
            if (text != null && saved)
            {
                text.resizeTextMaxSize = origMax;
                text.fontStyle = origStyle;
                text.alignment = origAlign;
            }
        }

        void LateUpdate()
        {
            if (!active || text == null) return;
            if (text.text != lastOut) { active = false; return; } // someone else replaced the text
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size != lastSize) Apply();
        }

        void Apply()
        {
            RectTransform rt = (RectTransform)transform;
            Vector2 size = rt.rect.size;
            lastSize = size;
            List<string> lines = new List<string>();
            bool wraps = text.horizontalOverflow == HorizontalWrapMode.Wrap && size.x > 1f;
            if (text.resizeTextForBestFit) text.resizeTextMaxSize = origMax;
            if (wraps || text.resizeTextForBestFit)
            {
                TextGenerationSettings s = text.GetGenerationSettings(size);
                TextGenerator gen = new TextGenerator();
                gen.Populate(logical, s);
                IList<UILineInfo> infos = gen.lines;
                if (wraps && infos.Count > 0)
                {
                    for (int i = 0; i < infos.Count; i++)
                    {
                        int start = infos[i].startCharIdx;
                        int end = i + 1 < infos.Count ? infos[i + 1].startCharIdx : logical.Length;
                        if (start > logical.Length) start = logical.Length;
                        if (end > logical.Length) end = logical.Length;
                        if (end < start) end = start;
                        lines.Add(logical.Substring(start, end - start).Trim(' ', '\n'));
                    }
                }
                if (text.resizeTextForBestFit && lines.Count > 1 && s.scaleFactor > 0f && gen.fontSizeUsedForBestFit > 0)
                {
                    int used = Mathf.FloorToInt(gen.fontSizeUsedForBestFit / s.scaleFactor);
                    if (used < text.resizeTextMinSize) used = text.resizeTextMinSize;
                    if (used < origMax) text.resizeTextMaxSize = used;
                }
            }
            if (lines.Count == 0) lines.AddRange(logical.Split('\n'));
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(Arabic.Visual(lines[i]));
            }
            lastOut = sb.ToString();
            text.text = lastOut;
        }
    }

    public static class Arabic
    {
        // isolated, final, initial, medial (0 = none). Index = char - 0x0621.
        static readonly int[,] Forms = new int[,]
        {
            {0xFE80,0,0,0},           // 0621 hamza
            {0xFE81,0xFE82,0,0},      // 0622 alef madda
            {0xFE83,0xFE84,0,0},      // 0623 alef hamza above
            {0xFE85,0xFE86,0,0},      // 0624 waw hamza
            {0xFE87,0xFE88,0,0},      // 0625 alef hamza below
            {0xFE89,0xFE8A,0xFE8B,0xFE8C}, // 0626 yeh hamza
            {0xFE8D,0xFE8E,0,0},      // 0627 alef
            {0xFE8F,0xFE90,0xFE91,0xFE92}, // 0628 beh
            {0xFE93,0xFE94,0,0},      // 0629 teh marbuta
            {0xFE95,0xFE96,0xFE97,0xFE98}, // 062A teh
            {0xFE99,0xFE9A,0xFE9B,0xFE9C}, // 062B theh
            {0xFE9D,0xFE9E,0xFE9F,0xFEA0}, // 062C jeem
            {0xFEA1,0xFEA2,0xFEA3,0xFEA4}, // 062D hah
            {0xFEA5,0xFEA6,0xFEA7,0xFEA8}, // 062E khah
            {0xFEA9,0xFEAA,0,0},      // 062F dal
            {0xFEAB,0xFEAC,0,0},      // 0630 thal
            {0xFEAD,0xFEAE,0,0},      // 0631 reh
            {0xFEAF,0xFEB0,0,0},      // 0632 zain
            {0xFEB1,0xFEB2,0xFEB3,0xFEB4}, // 0633 seen
            {0xFEB5,0xFEB6,0xFEB7,0xFEB8}, // 0634 sheen
            {0xFEB9,0xFEBA,0xFEBB,0xFEBC}, // 0635 sad
            {0xFEBD,0xFEBE,0xFEBF,0xFEC0}, // 0636 dad
            {0xFEC1,0xFEC2,0xFEC3,0xFEC4}, // 0637 tah
            {0xFEC5,0xFEC6,0xFEC7,0xFEC8}, // 0638 zah
            {0xFEC9,0xFECA,0xFECB,0xFECC}, // 0639 ain
            {0xFECD,0xFECE,0xFECF,0xFED0}, // 063A ghain
            {0,0,0,0},{0,0,0,0},{0,0,0,0},{0,0,0,0},{0,0,0,0}, // 063B-063F
            {0x0640,0x0640,0x0640,0x0640}, // 0640 tatweel
            {0xFED1,0xFED2,0xFED3,0xFED4}, // 0641 feh
            {0xFED5,0xFED6,0xFED7,0xFED8}, // 0642 qaf
            {0xFED9,0xFEDA,0xFEDB,0xFEDC}, // 0643 kaf
            {0xFEDD,0xFEDE,0xFEDF,0xFEE0}, // 0644 lam
            {0xFEE1,0xFEE2,0xFEE3,0xFEE4}, // 0645 meem
            {0xFEE5,0xFEE6,0xFEE7,0xFEE8}, // 0646 noon
            {0xFEE9,0xFEEA,0xFEEB,0xFEEC}, // 0647 heh
            {0xFEED,0xFEEE,0,0},      // 0648 waw
            {0xFEEF,0xFEF0,0,0},      // 0649 alef maksura
            {0xFEF1,0xFEF2,0xFEF3,0xFEF4}, // 064A yeh
        };

        static bool IsLetter(char c) { return c >= 0x0621 && c <= 0x064A && Forms[c - 0x0621, 0] != 0; }
        static bool IsMark(char c) { return (c >= 0x064B && c <= 0x065F) || c == 0x0670; }
        static bool JoinsNext(char c) { return IsLetter(c) && Forms[c - 0x0621, 2] != 0; }

        public static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (IsRtl(c)) return true;
            return false;
        }

        static bool IsRtl(char c)
        {
            return (c >= 0x0590 && c <= 0x08FF) || (c >= 0xFB1D && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF);
        }

        static int LamAlef(char alef)
        {
            switch ((int)alef)
            {
                case 0x0622: return 0xFEF5;
                case 0x0623: return 0xFEF7;
                case 0x0625: return 0xFEF9;
                case 0x0627: return 0xFEFB;
            }
            return 0;
        }

        // Logical-order text -> logical-order presentation forms (letters joined, marks removed).
        public static string Shape(string input)
        {
            StringBuilder clean = new StringBuilder(input.Length);
            foreach (char c in input) if (!IsMark(c)) clean.Append(c);
            string s = clean.ToString();
            StringBuilder o = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!IsLetter(c)) { o.Append(c); continue; }
                bool prev = i > 0 && JoinsNext(s[i - 1]);
                char next = i + 1 < s.Length ? s[i + 1] : '\0';
                int idx = c - 0x0621;
                if (c == 0x0644 && LamAlef(next) != 0)
                {
                    o.Append((char)(LamAlef(next) + (prev ? 1 : 0)));
                    i++;
                    continue;
                }
                bool nxt = IsLetter(next) && Forms[idx, 2] != 0;
                int form;
                if (prev && nxt) form = Forms[idx, 3];
                else if (prev) form = Forms[idx, 1];
                else if (nxt) form = Forms[idx, 2];
                else form = Forms[idx, 0];
                if (form == 0) form = Forms[idx, 0];
                o.Append((char)form);
            }
            return o.ToString();
        }

        static bool IsLtr(char c)
        {
            if (IsRtl(c)) return false;
            return char.IsLetterOrDigit(c) || c == '#' || c == '%' || c == '$' || c == '+';
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '«': return '»';
                case '»': return '«';
            }
            return c;
        }

        // One line, logical order -> visual left-to-right order for an RTL paragraph.
        public static string Visual(string line)
        {
            if (!HasArabic(line)) return line;
            // Split into segments: LTR runs (Latin/digits incl. neutrals between them, rich-text tags) and RTL chars.
            List<string> segs = new List<string>();
            List<bool> ltr = new List<bool>();
            int i = 0, n = line.Length;
            StringBuilder rtl = new StringBuilder();
            while (i < n)
            {
                char c = line[i];
                bool tag = c == '<' && line.IndexOf('>', i) > i;
                if (tag || IsLtr(c))
                {
                    // extend LTR run as far as the last LTR char/tag reachable without crossing RTL
                    int j = i, lastEnd = i;
                    while (j < n)
                    {
                        char d = line[j];
                        if (d == '<' && line.IndexOf('>', j) > j) { j = line.IndexOf('>', j) + 1; lastEnd = j; continue; }
                        if (IsRtl(d)) break;
                        j++;
                        if (IsLtr(d)) lastEnd = j;
                    }
                    if (rtl.Length > 0) { segs.Add(rtl.ToString()); ltr.Add(false); rtl.Length = 0; }
                    segs.Add(line.Substring(i, lastEnd - i)); ltr.Add(true);
                    i = lastEnd;
                }
                else { rtl.Append(c); i++; }
            }
            if (rtl.Length > 0) { segs.Add(rtl.ToString()); ltr.Add(false); }
            StringBuilder o = new StringBuilder(n);
            for (int k = segs.Count - 1; k >= 0; k--)
            {
                if (ltr[k]) o.Append(segs[k]);
                else for (int m = segs[k].Length - 1; m >= 0; m--) o.Append(Mirror(segs[k][m]));
            }
            return o.ToString();
        }
    }
}
