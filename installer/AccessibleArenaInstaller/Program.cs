using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;
using InstallerKit;

namespace AccessibleArenaInstaller
{
    public enum UpdateChoice
    {
        Close,
        UpdateOnly,
        FullInstall
    }

    static class Program
    {
        public const string DefaultMtgaPath = @"C:\Program Files\Wizards of the Coast\MTGA";
        public const string MtgaExeName = "MTGA.exe";
        public const string MtgaLauncherPath = @"MTGALauncher\MTGALauncher.exe";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Logger.Info("Accessible Arena Installer starting...");
            Logger.Info($"Running as: {Environment.UserName}");
            Logger.Info($"Is Admin: {IsRunningAsAdmin()}");
            Logger.Info($"Arguments: {string.Join(" ", args)}");

            // Initialize locale system before any UI
            InstallerLocale.Initialize(LanguageDetector.DetectLanguage());

            // Pre-flight check: Admin rights
            if (!IsRunningAsAdmin())
            {
                Logger.Error("Not running as administrator");
                MessageBox.Show(
                    InstallerLocale.Get("Program_AdminRequired_Text"),
                    InstallerLocale.Get("Program_AdminRequired_Title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            // Pre-flight check: MTGA not running
            if (IsMtgaRunning())
            {
                Logger.Warning("MTGA is currently running");
                MessageBox.Show(
                    InstallerLocale.Get("Program_MtgaRunning_Text"),
                    InstallerLocale.Get("Program_MtgaRunning_Title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Parse command line arguments
            bool uninstallMode = false;
            bool quietMode = false;
            string pathArg = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].ToLowerInvariant();

                if (arg == "/uninstall" || arg == "-uninstall" || arg == "--uninstall")
                {
                    uninstallMode = true;
                }
                else if (arg == "/quiet" || arg == "-quiet" || arg == "--quiet" || arg == "/q" || arg == "-q")
                {
                    quietMode = true;
                }
                else if (!arg.StartsWith("/") && !arg.StartsWith("-"))
                {
                    // Assume it's a path argument
                    pathArg = args[i];
                }
            }

            // The installer's own update comes before every other screen: it ends in a
            // restart, and asking later would discard choices already made.
            if (RunSelfUpdate(args, nonInteractive: uninstallMode || quietMode))
                return;

            if (uninstallMode)
            {
                // Uninstall mode: every folder the mod was installed into, not just the one in
                // the uninstall command, so a player with two MTGA installs is left clean.
                Logger.Info("Running in uninstall mode");

                var uninstallPaths = new List<string>();
                AddUninstallPath(uninstallPaths, pathArg);
                foreach (var remembered in RegistryManager.GetRememberedLocations())
                    AddUninstallPath(uninstallPaths, remembered);
                if (uninstallPaths.Count == 0)
                    AddUninstallPath(uninstallPaths, RegistryManager.GetRegisteredInstallLocation());
                if (uninstallPaths.Count == 0)
                    AddUninstallPath(uninstallPaths, DetectMtgaPath());

                if (uninstallPaths.Count == 0)
                {
                    if (!quietMode)
                    {
                        MessageBox.Show(
                            InstallerLocale.Get("Program_UninstallError_Text"),
                            InstallerLocale.Get("Program_UninstallError_Title"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                    Logger.Error("Uninstall failed: Could not determine MTGA path");
                    return;
                }

                if (quietMode)
                {
                    // Silent uninstall
                    foreach (var path in uninstallPaths)
                        PerformUninstall(path, askAboutMelonLoader: false);
                }
                else
                {
                    // Show uninstall UI
                    Application.Run(new UninstallForm(uninstallPaths));
                }
            }
            else
            {
                // Install mode: decide WHICH MTGA folders first, then check their versions.
                List<string> targets = ChooseTargets(pathArg);
                if (targets == null)
                {
                    Logger.Info("Installation cancelled at the folder choice");
                    return;
                }

                // Every chosen folder's own mod DLL, not one registry value that may belong to a
                // different install. Any folder without the mod means a full install.
                var versions = targets.Select(MtgaLocator.ReadModVersion).ToList();
                bool modExists = versions.All(v => v != null);
                string installedVersion = modExists ? versions.OrderBy(NormalizeVersion).First() : null;
                bool updateAvailable = false;
                string latestVersion = null;

                // Always fetch latest version from GitHub (shown on welcome form)
                try
                {
                    using (var client = new GitHubClient())
                    {
                        latestVersion = client.GetLatestModVersionAsync(Config.ModRepositoryUrl).GetAwaiter().GetResult();
                        Logger.Info($"Latest version: {latestVersion}");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warning($"Could not check for updates: {ex.Message}");
                }

                if (modExists)
                {
                    Logger.Info($"Installed version (lowest across chosen folders): {installedVersion}");
                    if (latestVersion != null)
                    {
                        updateAvailable = IsNewerVersion(latestVersion, installedVersion);
                        Logger.Info($"Update available: {updateAvailable}");
                    }
                }

                // Show appropriate dialog based on update check
                if (modExists && updateAvailable)
                {
                    // Show update dialog with three options
                    Logger.Info("Showing update dialog");
                    var updateForm = new UpdateAvailableForm(DisplayVersion(installedVersion), latestVersion);
                    Application.Run(updateForm);

                    switch (updateForm.UserChoice)
                    {
                        case UpdateChoice.UpdateOnly:
                            // Go directly to MainForm for update (no language change)
                            Logger.Info("User chose to update mod only");
                            RunInstall(targets, updateOnly: true, language: null);
                            break;

                        case UpdateChoice.FullInstall:
                            // Continue with full install flow
                            Logger.Info("User chose full install");
                            var welcomeForm = new WelcomeForm { LatestModVersion = latestVersion };
                            Application.Run(welcomeForm);
                            if (welcomeForm.ProceedWithInstall)
                                RunInstall(targets, updateOnly: false, language: welcomeForm.SelectedLanguage);
                            break;

                        case UpdateChoice.Close:
                        default:
                            Logger.Info("User cancelled from update dialog");
                            break;
                    }
                }
                else if (modExists)
                {
                    // Mod installed and up to date (or newer than release)
                    Logger.Info($"Mod is up to date (installed: {installedVersion})");

                    var result = MessageBox.Show(
                        InstallerLocale.Format("Program_UpToDate_Format", DisplayVersion(installedVersion)),
                        InstallerLocale.Get("Program_UpToDate_Title"),
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (result != DialogResult.Yes)
                    {
                        Logger.Info("User closed - mod is up to date");
                        return;
                    }

                    // User wants full reinstall
                    Logger.Info("User chose full reinstall");
                    var welcomeForm = new WelcomeForm { LatestModVersion = latestVersion };
                    Application.Run(welcomeForm);
                    if (welcomeForm.ProceedWithInstall)
                        RunInstall(targets, updateOnly: false, language: welcomeForm.SelectedLanguage);
                }
                else
                {
                    // No mod installed (in at least one chosen folder) - show welcome form
                    var welcomeForm = new WelcomeForm { LatestModVersion = latestVersion };
                    Application.Run(welcomeForm);

                    if (!welcomeForm.ProceedWithInstall)
                    {
                        Logger.Info("Installation cancelled from welcome dialog");
                        return;
                    }

                    RunInstall(targets, updateOnly: false, language: welcomeForm.SelectedLanguage);
                }
            }
        }

        /// <summary>
        /// The MTGA folders to install into, or null when the user cancelled. A path argument
        /// wins outright. One installation found: that one, no question. Several: the user
        /// picks, starting from the remembered choice. None: the default path, which MainForm
        /// reports as not found so the user can browse.
        /// </summary>
        private static List<string> ChooseTargets(string pathArg)
        {
            if (!string.IsNullOrEmpty(pathArg))
            {
                Logger.Info($"MTGA folder from the command line: {pathArg}");
                return new List<string> { pathArg };
            }

            var installs = MtgaLocator.FindAll();
            if (installs.Count == 0)
                return new List<string> { DefaultMtgaPath };
            if (installs.Count == 1)
                return new List<string> { installs[0].Path };

            var form = new InstallTargetForm(installs);
            Application.Run(form);
            return form.Confirmed ? form.SelectedPaths : null;
        }

        /// <summary>
        /// Runs the install window once per chosen folder, then remembers the folders that
        /// were installed into, so the next run starts from this choice.
        /// </summary>
        /// <summary>
        /// Shared InstallerKit self-update. Returns true when the updated installer was
        /// started and this process must end.
        /// </summary>
        private static bool RunSelfUpdate(string[] args, bool nonInteractive)
        {
            SelfUpdater.Configure(new SelfUpdateSettings
            {
                RepoUrl = Config.ModRepositoryUrl,
                InstallerAssetName = Config.InstallerExeName,
                StagedPrefix = "AccessibleArenaInstaller-",
                UserAgent = "AccessibleArenaInstaller/" + SelfUpdater.RunningVersion,
                Text = InstallerLocale.Get,
                LogInfo = Logger.Info,
                LogWarning = Logger.Warning,
                LogError = (message, ex) => { if (ex == null) Logger.Error(message); else Logger.Error(message, ex); },
            });

            Logger.Info($"Installer version: {SelfUpdater.RunningVersion}");
            SelfUpdater.CleanUp(args);

            if (SelfUpdater.PostUpdateNotice != null && !nonInteractive)
            {
                MessageBox.Show(
                    SelfUpdater.PostUpdateNotice,
                    InstallerLocale.Get("SelfUpdate_DoneTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            if (!SelfUpdater.ShouldCheck(args, nonInteractive))
                return false;

            var offer = SelfUpdater.Check(args);
            if (offer == null)
                return false;

            using (var prompt = new SelfUpdatePromptForm(offer))
            {
                Application.Run(prompt);
                if (prompt.Choice != SelfUpdateChoice.Restart)
                    return false;
                SelfUpdater.ReplaceAndLaunch(prompt.StagedExe, args);
                return true;
            }
        }

        private static void RunInstall(List<string> targets, bool updateOnly, string language)
        {
            var installed = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                bool isLast = i == targets.Count - 1;
                var form = new MainForm(targets[i], updateOnly, language, showFinishOptions: isLast);
                Application.Run(form);
                if (form.Succeeded)
                    installed.Add(form.InstalledPath);
            }

            RegistryManager.RememberLocations(installed);
        }

        private static void AddUninstallPath(List<string> paths, string path)
        {
            if (IsValidMtgaPath(path) && !paths.Exists(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)))
                paths.Add(path);
        }

        /// <summary>"1.7.0.0" -> "1.7", for what the user hears. Null stays "?".</summary>
        internal static string DisplayVersion(string version)
        {
            string display = version ?? "?";
            while (display.EndsWith(".0") && display.IndexOf('.') != display.LastIndexOf('.'))
                display = display.Substring(0, display.Length - 2);
            return display;
        }

        /// <summary>
        /// Performs the uninstallation (used by both quiet mode and UninstallForm).
        /// </summary>
        public static void PerformUninstall(string mtgaPath, bool askAboutMelonLoader = true)
        {
            Logger.Info($"Uninstalling from: {mtgaPath}");

            try
            {
                string modsPath = Path.Combine(mtgaPath, "Mods");

                // Remove mod DLL
                string modDll = Path.Combine(modsPath, Config.ModDllName);
                if (File.Exists(modDll))
                {
                    Logger.Info($"Removing {Config.ModDllName}...");
                    File.Delete(modDll);
                }

                // Remove mod DLL backup
                string modDllBackup = modDll + ".backup";
                if (File.Exists(modDllBackup))
                {
                    Logger.Info("Removing mod backup...");
                    File.Delete(modDllBackup);
                }

                // Remove the speech runtime: prism.dll from v1.4.6 on, plus the Tolk pair older
                // versions installed, so uninstalling an upgraded install leaves nothing behind.
                string[] speechDlls = { "prism.dll", "Tolk.dll", "nvdaControllerClient64.dll" };
                foreach (var dll in speechDlls)
                {
                    string dllPath = Path.Combine(mtgaPath, dll);
                    if (File.Exists(dllPath))
                    {
                        Logger.Info($"Removing {dll}...");
                        File.Delete(dllPath);
                    }

                    // Also remove backup
                    string backupPath = dllPath + ".backup";
                    if (File.Exists(backupPath))
                    {
                        File.Delete(backupPath);
                    }
                }

                // Remove empty Mods folder
                if (Directory.Exists(modsPath))
                {
                    var files = Directory.GetFiles(modsPath);
                    var dirs = Directory.GetDirectories(modsPath);

                    if (files.Length == 0 && dirs.Length == 0)
                    {
                        Logger.Info("Removing empty Mods folder...");
                        Directory.Delete(modsPath);
                    }
                    else
                    {
                        Logger.Info("Keeping Mods folder (contains other files)");
                    }
                }

                // Remove our mod's UserData entries (mod settings JSON + per-mod
                // folder written by MelonPreferences). We do this unconditionally
                // — these files are ours regardless of whether the user opts to
                // remove MelonLoader. If the UserData folder ends up empty after
                // MelonLoader's own configs are also removed, UninstallMelonLoader
                // will delete the folder itself.
                string userDataPath = Path.Combine(mtgaPath, "UserData");
                string modSettingsJson = Path.Combine(userDataPath, "AccessibleArena.json");
                if (File.Exists(modSettingsJson))
                {
                    Logger.Info("Removing mod settings (UserData/AccessibleArena.json)...");
                    File.Delete(modSettingsJson);
                }
                string modUserDataFolder = Path.Combine(userDataPath, "AccessibleArena");
                if (Directory.Exists(modUserDataFolder))
                {
                    Logger.Info("Removing mod user data folder (UserData/AccessibleArena)...");
                    Directory.Delete(modUserDataFolder, recursive: true);
                }

                // Remove registry entry
                RegistryManager.Unregister();

                // Schedule deletion of the persistent uninstaller EXE in the MTGA
                // folder. If we're running from that exact file, the OS holds it
                // open for the lifetime of this process, so we detach a cmd child
                // that waits a few seconds and then deletes it. If we're running
                // from Downloads, the file is not locked and the same command
                // deletes it immediately on the timer.
                ScheduleUninstallerSelfDelete(mtgaPath);

                Logger.Info("Uninstallation complete");
                Logger.Flush();
            }
            catch (Exception ex)
            {
                Logger.Error("Uninstallation failed", ex);
                Logger.Flush();
                throw;
            }
        }

        /// <summary>
        /// Schedules deletion of the persistent uninstaller EXE that install
        /// placed in the MTGA folder. Uses a detached cmd child so we can
        /// delete the currently-running EXE after this process exits.
        /// </summary>
        private static void ScheduleUninstallerSelfDelete(string mtgaPath)
        {
            try
            {
                string uninstallerPath = Path.Combine(mtgaPath, Config.UninstallerExeName);
                if (!File.Exists(uninstallerPath))
                    return;

                Logger.Info($"Scheduling deletion of uninstaller: {uninstallerPath}");

                // Use ping as a delay because timeout refuses to run without an
                // interactive console (which Process.Start with CreateNoWindow does
                // not provide). Five pings at ~1 s each gives the parent installer
                // process enough time to exit and release its file handle before
                // `del` runs.
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c ping 127.0.0.1 -n 5 -w 1000 >nul & del /f /q \"{uninstallerPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not schedule uninstaller deletion: {ex.Message}");
            }
        }

        /// <summary>
        /// Removes MelonLoader from the MTGA installation.
        /// </summary>
        public static void UninstallMelonLoader(string mtgaPath)
        {
            Logger.Info("Removing MelonLoader...");

            try
            {
                // Remove MelonLoader folder
                string melonLoaderFolder = Path.Combine(mtgaPath, "MelonLoader");
                if (Directory.Exists(melonLoaderFolder))
                {
                    Directory.Delete(melonLoaderFolder, recursive: true);
                    Logger.Info("Removed MelonLoader folder");
                }

                // Remove MelonLoader DLLs and their install-time backups
                string[] mlDlls = { "version.dll", "version.dll.backup", "dobby.dll", "dobby.dll.backup" };
                foreach (var dll in mlDlls)
                {
                    string dllPath = Path.Combine(mtgaPath, dll);
                    if (File.Exists(dllPath))
                    {
                        File.Delete(dllPath);
                        Logger.Info($"Removed {dll}");
                    }
                }

                // Remove MelonLoader backup folder if exists
                string backupFolder = Path.Combine(mtgaPath, "MelonLoader.backup");
                if (Directory.Exists(backupFolder))
                {
                    Directory.Delete(backupFolder, recursive: true);
                    Logger.Info("Removed MelonLoader.backup folder");
                }

                // Remove MelonLoader's own cfg files from UserData so the folder can
                // be cleaned up below if nothing else remains.
                string[] mlUserDataFiles = { "Loader.cfg", "MelonPreferences.cfg" };
                foreach (var fileName in mlUserDataFiles)
                {
                    string filePath = Path.Combine(mtgaPath, "UserData", fileName);
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                        Logger.Info($"Removed UserData/{fileName}");
                    }
                }

                // Remove MelonLoader-generated folders if they're empty. If the user
                // has other mods or data in them, leave them alone.
                string[] generatedFolders = { "Plugins", "UserLibs", "UserData" };
                foreach (var folderName in generatedFolders)
                {
                    string folderPath = Path.Combine(mtgaPath, folderName);
                    if (!Directory.Exists(folderPath))
                        continue;

                    if (Directory.GetFiles(folderPath).Length == 0 &&
                        Directory.GetDirectories(folderPath).Length == 0)
                    {
                        Directory.Delete(folderPath);
                        Logger.Info($"Removed empty {folderName} folder");
                    }
                    else
                    {
                        Logger.Info($"Keeping {folderName} folder (not empty)");
                    }
                }

                Logger.Info("MelonLoader removed successfully");
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to remove MelonLoader", ex);
                throw;
            }
        }

        private static bool IsRunningAsAdmin()
        {
            try
            {
                using (var identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool IsMtgaRunning()
        {
            try
            {
                var processes = Process.GetProcessesByName("MTGA");
                return processes.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// The first MTGA installation found, or null. Only a last resort for uninstall;
        /// installing goes through <see cref="ChooseTargets"/>, which sees all of them.
        /// </summary>
        public static string DetectMtgaPath()
        {
            return MtgaLocator.FindAll().FirstOrDefault()?.Path;
        }

        /// <summary>
        /// Validates that the given path contains MTGA.exe
        /// </summary>
        public static bool IsValidMtgaPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            string exePath = Path.Combine(path, MtgaExeName);
            return File.Exists(exePath);
        }

        /// <summary>
        /// Compares two version strings and returns true if the latest version is newer.
        /// Normalizes both versions to 4 components so "0.4" and "0.4.0.0" compare correctly.
        /// </summary>
        internal static bool IsNewerVersion(string latestVersion, string installedVersion)
        {
            try
            {
                var latest = NormalizeVersion(latestVersion);
                var installed = NormalizeVersion(installedVersion);

                Logger.Info($"Version comparison: latest={latest}, installed={installed}");
                return latest > installed;
            }
            catch (Exception ex)
            {
                Logger.Warning($"Version comparison failed: {ex.Message}");
                return !string.Equals(latestVersion, installedVersion, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Normalizes a version string to a 4-component Version object.
        /// Strips 'v' prefix, pre-release suffixes, and pads missing components with 0.
        /// </summary>
        internal static Version NormalizeVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
                return new Version(0, 0, 0, 0);

            version = version.TrimStart('v', 'V');

            // Remove pre-release suffix (e.g., "0.4.0-beta")
            int dashIndex = version.IndexOf('-');
            if (dashIndex > 0)
                version = version.Substring(0, dashIndex);

            int spaceIndex = version.IndexOf(' ');
            if (spaceIndex > 0)
                version = version.Substring(0, spaceIndex);

            // Split and pad to 4 components
            string[] parts = version.Trim().Split('.');
            int major = parts.Length > 0 && int.TryParse(parts[0], out int m) ? m : 0;
            int minor = parts.Length > 1 && int.TryParse(parts[1], out int n) ? n : 0;
            int build = parts.Length > 2 && int.TryParse(parts[2], out int b) ? b : 0;
            int revision = parts.Length > 3 && int.TryParse(parts[3], out int r) ? r : 0;

            return new Version(major, minor, build, revision);
        }
    }
}
