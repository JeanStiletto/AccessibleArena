using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace AccessibleArenaInstaller
{
    /// <summary>
    /// Manages Windows registry entries for Add/Remove Programs.
    /// </summary>
    public static class RegistryManager
    {
        private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string AppKeyName = "AccessibleArena";

        /// <summary>
        /// Registers the application in Add/Remove Programs.
        /// </summary>
        /// <param name="installPath">The MTGA installation path</param>
        /// <param name="version">The mod version being installed</param>
        /// <param name="uninstallerPath">
        /// Absolute path to the uninstaller EXE that Windows should invoke
        /// when the user clicks Uninstall. If null, falls back to the current
        /// process's own location (legacy behaviour — Downloads-path, fragile).
        /// </param>
        public static void Register(string installPath, string version, string uninstallerPath = null)
        {
            try
            {
                Logger.Info("Registering in Add/Remove Programs...");

                string uninstallKeyFullPath = $@"{UninstallKeyPath}\{AppKeyName}";

                using (var key = Registry.LocalMachine.CreateSubKey(uninstallKeyFullPath))
                {
                    if (key == null)
                    {
                        Logger.Warning("Could not create registry key - may need admin rights");
                        return;
                    }

                    // Prefer the persistent copy in the MTGA folder so uninstall keeps
                    // working after the original download is deleted.
                    string installerPath = !string.IsNullOrEmpty(uninstallerPath) && File.Exists(uninstallerPath)
                        ? uninstallerPath
                        : Assembly.GetExecutingAssembly().Location;

                    // Basic info
                    key.SetValue("DisplayName", Config.DisplayName);
                    key.SetValue("DisplayVersion", version ?? "1.0.0");
                    key.SetValue("Publisher", Config.Publisher);
                    key.SetValue("InstallLocation", installPath);
                    key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));

                    // Uninstall command - same exe with /uninstall flag
                    key.SetValue("UninstallString", $"\"{installerPath}\" /uninstall \"{installPath}\"");
                    key.SetValue("QuietUninstallString", $"\"{installerPath}\" /uninstall \"{installPath}\" /quiet");

                    // Additional info
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);

                    // Estimated size in KB (rough estimate)
                    key.SetValue("EstimatedSize", 5000, RegistryValueKind.DWord);

                    // URLs
                    key.SetValue("URLInfoAbout", Config.ModRepositoryUrl);
                    key.SetValue("HelpLink", Config.ModRepositoryUrl + "/issues");

                    Logger.Info("Successfully registered in Add/Remove Programs");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Logger.Warning($"Could not register in Add/Remove Programs (access denied): {ex.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to register in Add/Remove Programs", ex);
            }
        }

        /// <summary>
        /// Removes the application from Add/Remove Programs.
        /// </summary>
        public static void Unregister()
        {
            try
            {
                Logger.Info("Removing from Add/Remove Programs...");

                string uninstallKeyFullPath = $@"{UninstallKeyPath}\{AppKeyName}";

                using (var parentKey = Registry.LocalMachine.OpenSubKey(UninstallKeyPath, writable: true))
                {
                    if (parentKey == null)
                    {
                        Logger.Warning("Could not open Uninstall registry key");
                        return;
                    }

                    // Check if our key exists
                    using (var existingKey = parentKey.OpenSubKey(AppKeyName))
                    {
                        if (existingKey == null)
                        {
                            Logger.Info("Registry entry does not exist, nothing to remove");
                            return;
                        }
                    }

                    parentKey.DeleteSubKeyTree(AppKeyName);
                    Logger.Info("Successfully removed from Add/Remove Programs");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Logger.Warning($"Could not remove from Add/Remove Programs (access denied): {ex.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to remove from Add/Remove Programs", ex);
            }
        }

        /// <summary>
        /// Checks if the application is registered in Add/Remove Programs.
        /// </summary>
        public static bool IsRegistered()
        {
            try
            {
                string uninstallKeyFullPath = $@"{UninstallKeyPath}\{AppKeyName}";

                using (var key = Registry.LocalMachine.OpenSubKey(uninstallKeyFullPath))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the registered install location from the registry.
        /// </summary>
        public static string GetRegisteredInstallLocation()
        {
            try
            {
                string uninstallKeyFullPath = $@"{UninstallKeyPath}\{AppKeyName}";

                using (var key = Registry.LocalMachine.OpenSubKey(uninstallKeyFullPath))
                {
                    return key?.GetValue("InstallLocation") as string;
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// The MTGA folders the user chose to install into on the last successful run
        /// (<c>InstallLocations</c>, multi-string). Only folders that still hold MTGA.exe.
        /// Deliberately NOT the single <c>InstallLocation</c>: every past install wrote that,
        /// so it records "last installed", not a choice, and treating it as one would pin a
        /// player to an old WotC folder after they moved to Steam.
        /// </summary>
        public static List<string> GetRememberedLocations()
        {
            var result = new List<string>();
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey($@"{UninstallKeyPath}\{AppKeyName}"))
                {
                    if (key?.GetValue("InstallLocations") is string[] paths)
                    {
                        foreach (var path in paths)
                        {
                            if (Program.IsValidMtgaPath(path))
                                result.Add(path);
                            else if (!string.IsNullOrEmpty(path))
                                Logger.Info($"Remembered MTGA folder is gone, ignoring it: {path}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not read remembered MTGA folders: {ex.Message}");
            }
            return result;
        }

        /// <summary>
        /// Records the folders that just received the mod, replacing the previous choice.
        /// Called after a run in which at least one install succeeded, never on cancel.
        /// </summary>
        public static void RememberLocations(IList<string> paths)
        {
            if (paths == null || paths.Count == 0)
                return;

            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey($@"{UninstallKeyPath}\{AppKeyName}"))
                {
                    if (key == null)
                        return;
                    var values = new string[paths.Count];
                    paths.CopyTo(values, 0);
                    key.SetValue("InstallLocations", values, RegistryValueKind.MultiString);
                    Logger.Info($"Remembered MTGA folders: {string.Join("; ", values)}");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not remember MTGA folders: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets the registered version from the registry.
        /// </summary>
        public static string GetRegisteredVersion()
        {
            try
            {
                string uninstallKeyFullPath = $@"{UninstallKeyPath}\{AppKeyName}";

                using (var key = Registry.LocalMachine.OpenSubKey(uninstallKeyFullPath))
                {
                    return key?.GetValue("DisplayVersion") as string;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
