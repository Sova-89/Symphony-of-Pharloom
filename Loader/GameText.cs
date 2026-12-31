// GameText.cs: названия из самой игры (боссы, места, инструменты, гербы) на языке мода, а не на языке игры.
// Язык мода стоит в настройке [General] Language. auto: всё как в игре. en или ru: читаем лист нужного языка
// (они все лежат в игре, Languages/EN_Titles и так далее). Саму игру не переключаем, её тексты остаются как были.
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using TeamCherry.Localization;
using TeamCherry.SharedUtils;
using UnityEngine;

namespace SymphonyLoader
{
    internal static class GameText
    {
        static readonly Dictionary<string, Dictionary<string, string>> sheets = new Dictionary<string, Dictionary<string, string>>();

        /// Код языка, на котором нужны названия: EN, RU или язык самой игры.
        internal static string Lang
        {
            get
            {
                if (Loadout.L.Mode == "en") return "EN";
                if (Loadout.L.Mode == "ru") return "RU";
                return Current();
            }
        }

        static string Current()
        {
            try { return Language.CurrentLanguage().ToString(); } catch (Exception) { return ""; }
        }

        /// Строка из листа игры. Нет на нужном языке: берём на языке игры. Нет и там: пустая строка.
        internal static string Get(string key, string sheet)
        {
            string lang = Lang;
            if (lang != Current())
            {
                string v;
                if (Sheet(lang, sheet).TryGetValue(key, out v)) return v;
            }
            return Language.Has(key, sheet) ? Language.Get(key, sheet) : "";
        }

        internal static string Get(LocalisedString s)
        {
            if (string.IsNullOrEmpty(s.Key) || string.IsNullOrEmpty(s.Sheet)) return "";
            string v = Get(s.Key, s.Sheet);
            return v.Length > 0 ? LocalisedString.ReplaceTags(v) : s.ToString();
        }

        // Лист читается один раз. Не прочитался: пустой, и названия останутся на языке игры.
        static Dictionary<string, string> Sheet(string lang, string sheet)
        {
            string name = lang + "_" + sheet;
            Dictionary<string, string> d;
            if (sheets.TryGetValue(name, out d)) return d;
            d = new Dictionary<string, string>();
            try
            {
                var asset = Resources.Load<TextAsset>("Languages/" + name);
                if (asset != null) d = Parse(Encryption.Decrypt(asset.text));
                Plugin.Log("Game text " + name + ": " + (asset != null ? d.Count + " lines" : "not found"));
            }
            catch (Exception e) { Plugin.Log("Game text " + name + " could not be read: " + e.Message); }
            sheets[name] = d;
            return d;
        }

        // Так же читает листы сама игра (Language.DoSwitch)
        internal static Dictionary<string, string> Parse(string xml)
        {
            var d = new Dictionary<string, string>();
            using (var reader = XmlReader.Create(new StringReader(xml)))
                while (reader.ReadToFollowing("entry"))
                {
                    reader.MoveToFirstAttribute();
                    string key = reader.Value;
                    reader.MoveToElement();
                    d[key] = reader.ReadElementContentAsString().Trim().UnescapeXml();
                }
            return d;
        }
    }
}
