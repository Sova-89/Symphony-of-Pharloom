// LoadoutLang.cs: язык надписей окна снаряжения (ru / en). Перенесено из Encore 1.0.2 (Lang.cs), мод того же автора, лицензия MIT.
// Надписи двуязычные: L.T("по-русски", "in English"). Язык берётся по языку системы.
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal static class L
    {
        static string mode = "auto";
        static bool known, ru;

        /// "auto" (по языку системы), "ru" или "en". Выставляется из конфига.
        internal static string Mode
        {
            get { return mode; }
            set { mode = value; known = false; }
        }

        /// Спрашивается десятки раз за кадр, пока открыто окно, поэтому ответ запоминается.
        internal static bool IsRu
        {
            get
            {
                if (!known) { ru = Detect(); known = true; }
                return ru;
            }
        }

        internal static string T(string ru, string en)
        {
            return IsRu ? ru : en;
        }

        static bool Detect()
        {
            if (mode == "ru") return true;
            if (mode == "en") return false;
            SystemLanguage lang = Application.systemLanguage;
            return lang == SystemLanguage.Russian || lang == SystemLanguage.Ukrainian || lang == SystemLanguage.Belarusian;
        }
    }
}
