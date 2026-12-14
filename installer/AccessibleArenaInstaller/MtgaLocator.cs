using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AccessibleArenaInstaller
{
    /// <summary>Where an MTGA install came from, for the label the user hears.</summary>
    public enum MtgaSource
    {
        WotC,
        Steam,
        Epic,
        Custom
    }

    /// <summary>One MTGA installation found on this machine.</summary>
    public class MtgaInstall
    {
        public string Path { get; set; }
        public MtgaSource Source { get; set; }

        /// <summary>True when an earlier run of this installer installed the mod here.</summary>
        public bool Remembered { get; set; }

        /// <summary>Version of the installed mod DLL, or null when the mod is not installed here.</summary>
        public string ModVersion { get; set; }

        public bool HasSpeechRuntime { get; set; }
    }

    /// <summary>
    /// Finds every MTGA installation, not just the first. A player can have the WotC and the
    /// Steam version side by side (developers on purpose, players after switching stores and
    /// keeping the old folder). Taking the first folder that contained MTGA.exe sent every
    /// install into the WotC folder while the game ran from Steam: no error, and a mod that
    /// stayed silent because its prism.dll was never put next to the game being played.
    ///
    /// Sources, deduplicated by full path: folders this installer remembered, the WotC default
    /// folders, Steam (MTGA's own uninstall key in both registry views, then every library in
    /// libraryfolders.vdf), and Epic's install manifests. Only folders that contain MTGA.exe
    /// count.
    /// </summary>
    public static class MtgaLocator
    {
        // MTGA's Steam app id, as in its uninstall key "Steam App 2141910".
        private const string SteamAppId = "2141910";
        private const string SteamFolderName = "MTGA";

        public static List<MtgaInstall> FindAll()
        {
            var found = new List<MtgaInstall>();
            var remembered = RegistryManager.GetRememberedLocations();

            foreach (var path in remembered)
                Add(found, path, GuessSource(path), isRemembered: true);

            // The last folder any earlier version installed into: a hint for an install in an
            // unusual place, not a choice (see RegistryManager.GetRememberedLocations).
            string lastInstalled = RegistryManager.GetRegisteredInstallLocation();
            Add(found, lastInstalled, GuessSource(lastInstalled));

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            Add(found, Program.DefaultMtgaPath, MtgaSource.WotC);
            Add(found, Path.Combine(programFiles, "Wizards of the Coast", "MTGA"), MtgaSource.WotC);
            Add(found, Path.Combine(programFilesX86, "Wizards of the Coast", "MTGA"), MtgaSource.WotC);

            Add(found, ReadSteamAppInstallPath(), MtgaSource.Steam);
            foreach (var library in ReadSteamLibraries())
                Add(found, Path.Combine(library, "steamapps", "common", SteamFolderName), MtgaSource.Steam);

            foreach (var path in ReadEpicInstallPaths())
                Add(found, path, MtgaSource.Epic);

            foreach (var install in found)
                Logger.Info($"Found MTGA ({install.Source}{(install.Remembered ? ", remembered" : "")}): " +
                            $"{install.Path}, mod {install.ModVersion ?? "not installed"}, " +
                            $"prism.dll {(install.HasSpeechRuntime ? "present" : "missing")}");
            if (found.Count == 0)
                Logger.Info("No MTGA installation found");

            return found;
        }

        /// <summary>Describes one install for a folder the user picked by hand.</summary>
        public static MtgaInstall Describe(string path)
        {
            var list = new List<MtgaInstall>();
            Add(list, path, GuessSource(path));
            return list.Count > 0 ? list[0] : null;
        }

        /// <summary>Version of the mod DLL in an MTGA folder, or null when it is not installed.</summary>
        public static string ReadModVersion(string mtgaPath)
        {
            string dll = System.IO.Path.Combine(mtgaPath, "Mods", Config.ModDllName);
            if (!File.Exists(dll))
                return null;

            try
            {
                return AssemblyName.GetAssemblyName(dll).Version.ToString();
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not read mod version from {dll}: {ex.Message}");
                return "0.0.0.0";
            }
        }

        private static void Add(List<MtgaInstall> list, string path, MtgaSource source, bool isRemembered = false)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            string full;
            try
            {
                full = System.IO.Path.GetFullPath(path.Trim()).TrimEnd('\\', '/');
            }
            catch
            {
                return;
            }

            if (!Program.IsValidMtgaPath(full))
                return;

            var existing = list.Find(i => string.Equals(i.Path, full, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                existing.Remembered |= isRemembered;
                return;
            }

            list.Add(new MtgaInstall
            {
                Path = full,
                Source = source,
                Remembered = isRemembered,
                ModVersion = ReadModVersion(full),
                HasSpeechRuntime = File.Exists(System.IO.Path.Combine(full, "prism.dll"))
            });
        }

        private static MtgaSource GuessSource(string path)
        {
            if (string.IsNullOrEmpty(path))
                return MtgaSource.Custom;
            if (path.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase) >= 0)
                return MtgaSource.Steam;
            if (path.IndexOf("Epic Games", StringComparison.OrdinalIgnoreCase) >= 0)
                return MtgaSource.Epic;
            if (path.IndexOf("Wizards of the Coast", StringComparison.OrdinalIgnoreCase) >= 0)
                return MtgaSource.WotC;
            return MtgaSource.Custom;
        }

        /// <summary>
        /// Steam's per-app uninstall key. Both registry views: which one Steam writes is not
        /// something to assume (KOTOR's installer read only the 32-bit view and never found it).
        /// </summary>
        private static string ReadSteamAppInstallPath()
        {
            string keyPath = $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {SteamAppId}";
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var key = root.OpenSubKey(keyPath))
                    {
                        if (key?.GetValue("InstallLocation") is string location && location.Length > 0)
                            return location;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warning($"Could not read Steam app key ({view}): {ex.Message}");
                }
            }
            return null;
        }

        /// <summary>
        /// Every Steam library folder: the Steam install itself plus the "path" entries of
        /// steamapps\libraryfolders.vdf, so a library on another drive is found too.
        /// </summary>
        private static List<string> ReadSteamLibraries()
        {
            var libraries = new List<string>();
            string steamRoot = ReadSteamRoot();
            if (steamRoot == null)
                return libraries;

            libraries.Add(steamRoot);

            string vdf = System.IO.Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            try
            {
                if (File.Exists(vdf))
                {
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        libraries.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not read Steam library list {vdf}: {ex.Message}");
            }

            return libraries;
        }

        private static string ReadSteamRoot()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key?.GetValue("SteamPath") is string path && Directory.Exists(path))
                        return path.Replace('/', '\\');
                }
            }
            catch { }

            foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
            {
                try
                {
                    using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var key = root.OpenSubKey(@"SOFTWARE\Valve\Steam"))
                    {
                        if (key?.GetValue("InstallPath") is string path && Directory.Exists(path))
                            return path;
                    }
                }
                catch { }
            }

            string fallback = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            return Directory.Exists(fallback) ? fallback : null;
        }

        /// <summary>InstallLocation of every Epic manifest; Add keeps only those holding MTGA.exe.</summary>
        private static List<string> ReadEpicInstallPaths()
        {
            var paths = new List<string>();
            string manifests = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Epic", "EpicGamesLauncher", "Data", "Manifests");

            try
            {
                if (!Directory.Exists(manifests))
                    return paths;

                foreach (var file in Directory.GetFiles(manifests, "*.item"))
                {
                    var m = Regex.Match(File.ReadAllText(file), "\"InstallLocation\"\\s*:\\s*\"([^\"]+)\"");
                    if (m.Success)
                        paths.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not read Epic manifests: {ex.Message}");
            }

            return paths;
        }
    }
}
