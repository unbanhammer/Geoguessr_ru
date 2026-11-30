using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GeoGuessrRuPatcher;

internal static class GameLocator
{
    private const string GameFolderName = "GeoGuessr Duels";

    public static string FindGameDir()
    {
        foreach (string steamRoot in GetSteamRoots())
        {
            string direct = Path.Combine(steamRoot, "steamapps", "common", GameFolderName);
            if (HasAsar(direct)) return direct;

            foreach (string library in GetLibraryFolders(steamRoot))
            {
                string candidate = Path.Combine(library, "steamapps", "common", GameFolderName);
                if (HasAsar(candidate)) return candidate;
            }
        }

        return "";
    }

    private static bool HasAsar(string gameDir)
    {
        try
        {
            return File.Exists(Path.Combine(gameDir, "resources", "app.asar"));
        }
        catch
        {
            return false;
        }
    }

    private static IEnumerable<string> GetSteamRoots()
    {
        var roots = new List<string>();

        AddRegistryPath(roots, RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath");
        AddRegistryPath(roots, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
        AddRegistryPath(roots, RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath");

        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!string.IsNullOrEmpty(programFilesX86)) roots.Add(Path.Combine(programFilesX86, "Steam"));
        if (!string.IsNullOrEmpty(programFiles)) roots.Add(Path.Combine(programFiles, "Steam"));

        return roots
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(NormalizePath)
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static void AddRegistryPath(List<string> roots, RegistryHive hive, string key, string valueName)
    {
        try
        {
            using RegistryKey? baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using RegistryKey? steamKey = baseKey.OpenSubKey(key);
            if (steamKey?.GetValue(valueName) is string value && value.Length > 0)
                roots.Add(value);
        }
        catch
        {
            // Реестр может быть недоступен — не критично.
        }
    }

    private static string NormalizePath(string path)
    {
        string trimmed = path.Trim().Trim('"').Replace('/', '\\');
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(trimmed));
        }
        catch
        {
            return trimmed;
        }
    }

    private static IEnumerable<string> GetLibraryFolders(string steamRoot)
    {
        string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) yield break;

        string text;
        try
        {
            text = File.ReadAllText(vdf);
        }
        catch
        {
            yield break;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in Regex.Matches(text, @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase))
        {
            string path = UnescapeVdf(match.Groups[1].Value);
            if (path.Length > 0 && seen.Add(path)) yield return path;
        }

        // Старый формат libraryfolders.vdf: "1" "D:\\SteamLibrary"
        foreach (Match match in Regex.Matches(text, @"""\d+""\s+""([^""]+)"""))
        {
            string path = UnescapeVdf(match.Groups[1].Value);
            if (path.Length > 0 && seen.Add(path)) yield return path;
        }
    }

    private static string UnescapeVdf(string value)
    {
        return NormalizePath(value.Replace(@"\\", @"\"));
    }
}
