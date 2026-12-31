// Symphony of Pharloom: откуда берутся комнаты мода (Атриум, Зал богов).
//
// Комнаты собраны в Unity в один файл symphony_rooms. С 0.0.14 копия этого файла лежит внутри SymphonyLoader.dll,
// поэтому моду хватает одного DLL.
//
// Порядок:
//   1. Если рядом с DLL лежит файл symphony_rooms новее самой DLL, берётся он: так можно проверить новые комнаты из Unity,
//      не пересобирая DLL.
//   2. Иначе берётся копия изнутри DLL. Файл старше DLL остался от прошлой версии мода: в 0.0.84 из-за такого файла
//      не было комнат отдыха и скамеек в пантеоне.
// В лог пишется, что именно взято, и совпадает ли файл рядом с копией внутри.
using System;
using System.IO;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Копия файла комнат внутри DLL (нет: null). Вшивается при сборке, см. SymphonyLoader.csproj
        internal static byte[] RoomsInside()
        {
            try
            {
                using (var s = typeof(Plugin).Assembly.GetManifestResourceStream(BundleFile))
                {
                    if (s == null) return null;
                    var buf = new byte[s.Length];
                    int read = 0;
                    while (read < buf.Length)
                    {
                        int n = s.Read(buf, read, buf.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    return read == buf.Length && read > 0 ? buf : null;
                }
            }
            catch (Exception) { return null; }
        }

        internal static bool SameBytes(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // Что сказать про файл рядом с DLL по сравнению с копией внутри
        internal static string RoomsFileNote(byte[] file, byte[] inside)
        {
            if (inside == null) return "this DLL has no copy of the rooms inside";
            if (file == null) return "the file could not be compared with the copy inside the DLL";
            return SameBytes(file, inside) ? "same as the copy inside the DLL" : "DIFFERENT from the copy inside the DLL: if the rooms look old, delete this file";
        }

        // Брать ли файл рядом с DLL: только если он новее DLL или внутри DLL комнат нет
        internal static bool UseRoomsFile(DateTime file, DateTime dll, bool haveInside)
        {
            return !haveInside || file > dll;
        }

        // Комнаты мода: свежий файл рядом с DLL, иначе копия изнутри DLL. how: что взято или почему ничего не вышло.
        AssetBundle LoadRooms(out string how)
        {
            string path = Path.Combine(Path.GetDirectoryName(Info.Location), BundleFile);
            byte[] inside = RoomsInside();
            bool useFile = File.Exists(path);
            if (useFile)
            {
                try { useFile = UseRoomsFile(File.GetLastWriteTimeUtc(path), File.GetLastWriteTimeUtc(Info.Location), inside != null); }
                catch (Exception) { useFile = inside == null; }
                if (!useFile) Logger.LogInfo("Atrium: the file " + path + " is older than the DLL and is not used, the rooms come from the DLL");
            }
            if (useFile)
            {
                byte[] file = null;
                try { file = File.ReadAllBytes(path); } catch (Exception) { }
                AssetBundle fromFile = null;
                try { fromFile = AssetBundle.LoadFromFile(path); }
                catch (Exception e) { Logger.LogWarning("Atrium: the file " + path + " could not be opened: " + e.Message); }
                if (fromFile != null)
                {
                    how = "file next to the DLL, " + (file != null ? file.Length.ToString() : "?") + " bytes, " + RoomsFileNote(file, inside);
                    return fromFile;
                }
                Logger.LogWarning("Atrium: the file " + path + " is not a rooms file the game can open, trying the copy inside the DLL");
            }
            if (inside != null)
            {
                AssetBundle fromDll = null;
                try { fromDll = AssetBundle.LoadFromMemory(inside); }
                catch (Exception e) { Logger.LogWarning("Atrium: the copy inside the DLL could not be opened: " + e.Message); }
                if (fromDll != null)
                {
                    how = "copy inside the DLL, " + inside.Length + " bytes";
                    return fromDll;
                }
                how = "the copy of the rooms inside the DLL did not open";
                return null;
            }
            how = "there is no file " + path + " and this DLL has no copy of the rooms inside";
            return null;
        }
    }
}
