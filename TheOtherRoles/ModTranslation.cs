using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using TheOtherRoles;
using TheOtherRoles.Patches;
using UnityEngine;

namespace TheOtherRoles
{
    public class ModTranslation
    {
        public static int defaultLanguage = (int)SupportedLangs.English;
        public static Dictionary<string, Dictionary<int, string>> stringData;
        static private List<(TMPro.TextMeshPro text, string translationKey)> realtimeUpdateTexts = [];
        private const string blankText = "[BLANK]";

        public static void Load()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            Stream stream = assembly.GetManifestResourceStream("TheOtherRoles.Resources.stringData.json");
            var byteArray = new byte[stream.Length];
            var read = stream.Read(byteArray, 0, (int)stream.Length);
            string json = System.Text.Encoding.UTF8.GetString(byteArray);

            stringData = new Dictionary<string, Dictionary<int, string>>();
            JObject parsed = JObject.Parse(json);

            for (int i = 0; i < parsed.Count; i++)
            {
                JProperty token = parsed.ChildrenTokens[i].TryCast<JProperty>();
                if (token == null) continue;

                string stringName = token.Name;
                var val = token.Value.TryCast<JObject>();

                if (token.HasValues)
                {
                    var strings = new Dictionary<int, string>();

                    for (int j = 0; j < (int)SupportedLangs.Irish + 1; j++)
                    {
                        string key = j.ToString();
                        var text = val[key]?.TryCast<JValue>().Value.ToString();

                        if (text != null && text.Length > 0)
                        {
                            if (text == blankText) strings[j] = "";
                            else strings[j] = text;
                        }
                    }

                    stringData[stringName] = strings;
                }
            }
        }

        public static string getString(string key, string def = null, bool tryFind = false)
        {
            // Strip out color tags.
            string keyClean = Regex.Replace(key, "<.*?>", "");
            keyClean = Regex.Replace(keyClean, "^-\\s*", "");
            keyClean = keyClean.Trim();

            def ??= key;
            if (!stringData.ContainsKey(keyClean))
            {
                return tryFind ? null : def;
            }

            var data = stringData[keyClean];
            int lang = (int)AmongUs.Data.DataManager.Settings.Language.CurrentLanguage;

            if (data.ContainsKey(lang))
            {
                return key.Replace(keyClean, data[lang]);
            }
            else if (data.ContainsKey(defaultLanguage))
            {
                return key.Replace(keyClean, data[defaultLanguage]);
            }

            return key;
        }

        public static void UpdateRealtimeTexts()
        {
            realtimeUpdateTexts.RemoveAll(entry => {
                if (!entry.text) return true;
                entry.text.text = getString(entry.translationKey);
                return false;
            });
        }

        internal static void RegisterRealtimeText(TMPro.TextMeshPro text, string translationKey) => realtimeUpdateTexts.Add((text, translationKey));
    }

    public class EastAsianFontChanger
    {
        private static TMPro.TMP_FontAsset FontJP = null, FontSC = null, FontKR = null;

        public static void LoadFont()
        {
            var fonts = UnityEngine.Object.FindObjectsOfTypeIncludingAssets(Il2CppType.Of<TMPro.TMP_FontAsset>());
            foreach (var font in fonts)
            {
                if (font.name == "NotoSansJP-Regular SDF")
                    FontJP = font.CastFast<TMPro.TMP_FontAsset>();
                if (font.name == "NotoSansSC-Regular SDF")
                    FontSC = font.CastFast<TMPro.TMP_FontAsset>();
                if (font.name == "NotoSansKR-Regular SDF")
                    FontKR = font.CastFast<TMPro.TMP_FontAsset>();
            }
        }

        public static void SetUpFont(SupportedLangs language)
        {
            TMPro.TMP_FontAsset localFont = null;

            if (language == SupportedLangs.Korean)
                localFont = FontKR;
            else if (language is SupportedLangs.TChinese or SupportedLangs.SChinese)
                localFont = FontSC;
            else
                localFont = FontJP;

            if (localFont == null) return;

            var fonts = UnityEngine.Object.FindObjectsOfTypeIncludingAssets(Il2CppType.Of<TMPro.TMP_FontAsset>());
            foreach (var font in fonts)
            {
                var asset = font.CastFast<TMPro.TMP_FontAsset>();
                asset.fallbackFontAssetTable.Clear();

                if (font.name == localFont.name) continue;

                asset.fallbackFontAssetTable.Add(localFont);
                if (localFont != FontJP) asset.fallbackFontAssetTable.Add(FontJP);
                if (localFont != FontSC) asset.fallbackFontAssetTable.Add(FontSC);
                if (localFont != FontKR) asset.fallbackFontAssetTable.Add(FontKR);
            }
        }

        public static void ReflectFallBackFont()
        {
            SetUpFont(AmongUs.Data.DataManager.Settings.Language.CurrentLanguage);
        }
    }

    [HarmonyPatch(typeof(LanguageSetter), nameof(LanguageSetter.SetLanguage))]
    class SetLanguagePatch
    {
        static void Postfix()
        {
            ModTranslation.UpdateRealtimeTexts();
            EastAsianFontChanger.ReflectFallBackFont();
        }
    }
}
