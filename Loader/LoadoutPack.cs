// ============================================================================
//  LoadoutPack.cs: картинки окна снаряжения внутри DLL и их выгрузка из игры.
//
//  Картинки окна на «]» вшиты в DLL, чтобы мод не искал их в игре.
//  До этого мод вырезал каждую картинку из игры при первом открытии окна (поиск по всем объектам игры),
//  и в файлах мода картинок игры не было. Теперь порядок такой:
//    1. Картинка есть внутри DLL: берётся оттуда, без поиска.
//    2. Нет (новый инструмент после обновления игры, сборка без картинок): вырезается из игры, как раньше.
//
//  Откуда берутся картинки для DLL. Их делает сама игра: в открытом окне Ctrl+Shift+E выгружает всё, что окно умеет
//  показывать (все инструменты и гербы игры, иглы всех уровней, плащи, навыки, рамку), в папку icons_export рядом
//  с DLL: файлы PNG и index.txt. Так картинки в DLL точь-в-точь те, что рисует окно. Папка упаковывается в один файл
//  symphony_icons (Tools/pack_icons.py), он кладётся рядом с проектом и вшивается при сборке (SymphonyLoader.csproj).
//
//  Формат symphony_icons: строка «SYMI1», число картинок (int32), затем на каждую: длина ключа (int32), ключ в UTF-8,
//  длина PNG (int32); после списка идут сами PNG подряд, в том же порядке. Числа little-endian.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal static class Pack
    {
        internal const string Resource = "symphony_icons";
        internal const string ExportFolder = "icons_export";
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("SYMI1");

        internal struct Entry { public long Offset; public int Length; }

        static Dictionary<string, Entry> index;      // ключ -> где лежит PNG внутри ресурса
        static bool indexTried;
        static MethodInfo loadImage, encodePng;
        static bool apiTried;

        /// Разбирает заголовок файла картинок: ключ -> место PNG. Плохой файл: null.
        internal static Dictionary<string, Entry> ReadIndex(Stream s)
        {
            try
            {
                var r = new BinaryReader(s, Encoding.UTF8);
                byte[] magic = r.ReadBytes(Magic.Length);
                if (magic.Length != Magic.Length) return null;
                for (int i = 0; i < Magic.Length; i++) if (magic[i] != Magic[i]) return null;
                int count = r.ReadInt32();
                if (count < 0 || count > 100000) return null;
                var keys = new List<string>(count);
                var sizes = new List<int>(count);
                for (int i = 0; i < count; i++)
                {
                    int klen = r.ReadInt32();
                    if (klen <= 0 || klen > 4096) return null;
                    byte[] kb = r.ReadBytes(klen);
                    if (kb.Length != klen) return null;
                    int size = r.ReadInt32();
                    if (size <= 0) return null;
                    keys.Add(Encoding.UTF8.GetString(kb));
                    sizes.Add(size);
                }
                long at = s.Position;
                var map = new Dictionary<string, Entry>(count);
                for (int i = 0; i < count; i++)
                {
                    if (at + sizes[i] > s.Length) return null;
                    map[keys[i]] = new Entry { Offset = at, Length = sizes[i] };
                    at += sizes[i];
                }
                return map;
            }
            catch (Exception) { return null; }
        }

        /// Собирает файл картинок из пар «ключ, PNG» (то же делает Tools/pack_icons.py; здесь для проверки на стенде).
        internal static byte[] Write(List<KeyValuePair<string, byte[]>> items)
        {
            using (var ms = new MemoryStream())
            {
                var w = new BinaryWriter(ms, Encoding.UTF8);
                w.Write(Magic);
                w.Write(items.Count);
                foreach (var it in items)
                {
                    byte[] kb = Encoding.UTF8.GetBytes(it.Key);
                    w.Write(kb.Length);
                    w.Write(kb);
                    w.Write(it.Value.Length);
                }
                foreach (var it in items) w.Write(it.Value);
                w.Flush();
                return ms.ToArray();
            }
        }

        /// PNG картинки по ключу из потока файла картинок (нет такой: null).
        internal static byte[] ReadPng(Stream s, Dictionary<string, Entry> map, string key)
        {
            Entry e;
            if (s == null || map == null || !map.TryGetValue(key, out e)) return null;
            byte[] buf = new byte[e.Length];
            s.Position = e.Offset;
            int read = 0;
            while (read < buf.Length)
            {
                int n = s.Read(buf, read, buf.Length - read);
                if (n <= 0) return null;
                read += n;
            }
            return buf;
        }

        static Stream Open()
        {
            try { return typeof(Pack).Assembly.GetManifestResourceStream(Resource); }
            catch (Exception) { return null; }
        }

        static void NeedIndex()
        {
            if (indexTried) return;
            indexTried = true;
            using (Stream s = Open())
            {
                if (s == null) { Host.Log.LogInfo("Gear: this DLL has no pictures inside, they are cut out of the game as before"); return; }
                index = ReadIndex(s);
                if (index == null) Host.Log.LogWarning("Gear: the pictures inside the DLL could not be read, they are cut out of the game as before");
                else Host.Log.LogInfo("Gear: pictures inside the DLL: " + index.Count + " (" + s.Length + " bytes), no search in the game for them");
            }
        }

        /// Сколько картинок лежит внутри DLL (0: нет).
        internal static int Count { get { NeedIndex(); return index != null ? index.Count : 0; } }

        internal static bool Has(string key) { NeedIndex(); return index != null && index.ContainsKey(key); }

        static void NeedApi()
        {
            if (apiTried) return;
            apiTried = true;
            Type conv = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
            if (conv == null) return;
            loadImage = conv.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) });
            encodePng = conv.GetMethod("EncodeToPNG", new[] { typeof(Texture2D) });
        }

        /// Картинка по ключу изнутри DLL (нет: null).
        internal static Texture2D Load(string key)
        {
            if (!Has(key)) return null;
            NeedApi();
            if (loadImage == null) return null;
            byte[] png;
            using (Stream s = Open()) png = ReadPng(s, index, key);
            return FromPng(png);
        }

        /// Картинка из байтов PNG (не вышло: null).
        internal static Texture2D FromPng(byte[] png)
        {
            NeedApi();
            if (png == null || loadImage == null) return null;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!(bool)loadImage.Invoke(null, new object[] { tex, png })) { UnityEngine.Object.Destroy(tex); return null; }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        /// Имя файла при выгрузке: номер и читаемый хвост из ключа (в имени только буквы, цифры, пробел, «_» и «-»).
        internal static string FileOf(int number, string key)
        {
            var sb = new StringBuilder();
            sb.Append(number.ToString("0000")).Append(' ');
            foreach (char c in key)
            {
                bool plain = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == ' ';
                sb.Append(plain ? c : ' ');
            }
            return sb.ToString().TrimEnd() + ".png";
        }

        /// Выгрузка: PNG и index.txt в папку. make(key) даёт картинку, вырезанную из игры (null: не нашлась).
        /// Возвращает, сколько записано; в missing попадают ненайденные ключи.
        internal static int Export(string dir, List<string> keys, Func<string, Texture2D> make, List<string> missing)
        {
            NeedApi();
            if (encodePng == null) throw new InvalidOperationException("the game's PNG writer was not found");
            Directory.CreateDirectory(dir);
            var lines = new StringBuilder();
            int n = 0;
            foreach (string key in keys)
            {
                Texture2D tex = null;
                try { tex = make(key); }
                catch (Exception ex) { Host.Caught("Pack/" + key, ex); }
                if (tex == null) { if (missing != null) missing.Add(key); continue; }
                byte[] png = encodePng.Invoke(null, new object[] { tex }) as byte[];
                if (png == null || png.Length == 0) { if (missing != null) missing.Add(key); continue; }
                n++;
                string file = FileOf(n, key);
                File.WriteAllBytes(Path.Combine(dir, file), png);
                lines.Append(file).Append('\t').Append(key).Append('\n');
            }
            File.WriteAllText(Path.Combine(dir, "index.txt"), lines.ToString(), new UTF8Encoding(false));
            return n;
        }
    }
}
