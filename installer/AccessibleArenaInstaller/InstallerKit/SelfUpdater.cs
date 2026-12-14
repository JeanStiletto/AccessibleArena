using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InstallerKit
{
    /// <summary>What a self-update would install.</summary>
    public class SelfUpdateInfo
    {
        /// <summary>Version offered online, e.g. "1.7.1".</summary>
        public string Version;

        /// <summary>Version of the EXE currently running.</summary>
        public string RunningVersion;

        /// <summary>Lower-case hex SHA-256 the published EXE must hash to.</summary>
        public string Sha256;

        /// <summary>Published size in bytes, or 0 when the file did not say.</summary>
        public long SizeBytes;

        public string DownloadUrl;

        /// <summary>Size in whole megabytes for the prompt, at least 1 when known.</summary>
        public int SizeMb => SizeBytes > 0 ? Math.Max(1, (int)Math.Round(SizeBytes / 1024.0 / 1024.0)) : 0;
    }

    /// <summary>
    /// Keeps the installer itself current, before it does anything else.
    ///
    /// <para>Shared by every installer (Accessible Arena, KOTOR, Sku, WowVision); the
    /// host supplies names, logging and text through <see cref="SelfUpdateSettings"/>.
    /// This is the KOTOR version with the lessons of all three earlier copies.</para>
    ///
    /// <para>WHY. A mod's files are fetched fresh, so an old installer still installs the
    /// newest mod, but its own logic and whatever it bundles are as old as the file the
    /// user kept. People keep that file for a year and run it again.</para>
    ///
    /// <para>HOW THE SWAP WORKS. The verified download is staged in %TEMP%, then swapped
    /// into the running EXE's own name: Windows lets a running image be renamed but not
    /// overwritten, so the running file becomes "&lt;name&gt;.old", the staged file moves
    /// into its place and is started, and the new instance deletes the ".old" once the
    /// old one has exited. Replacing the launched file, not just starting the staged copy,
    /// matters: the file the user starts IS the installer to them, and leaving it old meant
    /// every launch offered the same update again (KOTOR's "not updating" report). When the
    /// swap cannot be made (read-only folder, antivirus lock), the staged copy runs and
    /// says plainly that the launched file is still the old version.</para>
    ///
    /// <para>WHAT IT REFUSES TO DO. It never runs an unverified binary: the published
    /// SHA-256 must match and the file's own version resource must be newer than ours. It
    /// never downgrades and never blocks: offline, GitHub down, a bad hash, antivirus, a
    /// "no" from the user, every path falls through to a normal run of the EXE that is
    /// already here. An installer that cannot update itself must still install the mod.
    /// An unstamped dev build (version 0.0.0) never checks, unless
    /// <see cref="DevFromSwitch"/> makes it pose as a release.</para>
    /// </summary>
    public static class SelfUpdater
    {
        /// <summary>Command-line switch that suppresses the whole check.</summary>
        public const string SkipSwitch = "--no-self-update";

        /// <summary>Command-line switch the restarted instance is launched with.</summary>
        public const string UpdatedSwitch = "--self-updated";

        /// <summary>
        /// "--dev-self-update-from 1.7.0": a dev build poses as that version, so the path
        /// where an update IS offered can be tested from a fresh build.
        /// </summary>
        public const string DevFromSwitch = "--dev-self-update-from";

        /// <summary>
        /// "--dev-self-update-repo http://127.0.0.1:8765": with <see cref="DevFromSwitch"/>,
        /// fetch from a local test server laid out like github.com
        /// (releases/latest/download/...), to try the prompt and the swap before a release.
        /// Ignored without <see cref="DevFromSwitch"/>.
        /// </summary>
        public const string DevRepoSwitch = "--dev-self-update-repo";

        private const string AsideSuffix = ".old";
        private static readonly TimeSpan AsideDeleteWait = TimeSpan.FromSeconds(5);

        private static SelfUpdateSettings _s;

        /// <summary>
        /// Set on the run that follows a self-update, so the user hears what happened: a
        /// restart with no explanation is something a screen-reader user cannot see the
        /// cause of.
        /// </summary>
        public static string PostUpdateNotice { get; private set; }

        public static void Configure(SelfUpdateSettings settings) => _s = settings;

        internal static string T(string key) => _s?.Text?.Invoke(key) ?? key;
        internal static string F(string key, params object[] args) => string.Format(T(key), args);
        internal static void Info(string m) => _s?.LogInfo?.Invoke(m);
        internal static void Warn(string m) => _s?.LogWarning?.Invoke(m);
        internal static void Error(string m, Exception ex) => _s?.LogError?.Invoke(m, ex);

        // ── Version ─────────────────────────────────────────────────────────────

        /// <summary>
        /// The running EXE's version, at least three components ("1.7.0"), a fourth only
        /// when non-zero. Release scripts stamp it with <c>-p:Version=</c>; trimming a
        /// non-zero fourth component would make a hotfix build offer itself as an update.
        /// </summary>
        public static string RunningVersion
        {
            get
            {
                var v = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);
                string n = $"{Math.Max(0, v.Major)}.{Math.Max(0, v.Minor)}.{Math.Max(0, v.Build)}";
                if (v.Revision > 0) n += $".{v.Revision}";
                return n;
            }
        }

        /// <summary>A local build nobody stamped: never offered an update by itself.</summary>
        public static bool IsUnstampedBuild => RunningVersion == "0.0.0";

        /// <summary>True when <paramref name="candidate"/> is a higher version than <paramref name="current"/>.</summary>
        public static bool IsNewer(string candidate, string current)
        {
            var a = Parse(candidate);
            var b = Parse(current);
            return a != null && b != null && a > b;
        }

        private static Version Parse(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim().TrimStart('v', 'V');
            int dash = s.IndexOfAny(new[] { '-', '+', ' ' });
            if (dash >= 0) s = s.Substring(0, dash);
            if (s.IndexOf('.') < 0) s += ".0";
            return Version.TryParse(s, out var v)
                ? new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision))
                : null;
        }

        private static string RunningExe
        {
            get
            {
                try { return Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty; }
                catch { return Assembly.GetEntryAssembly()?.Location ?? string.Empty; }
            }
        }

        // ── Start-up ────────────────────────────────────────────────────────────

        /// <summary>
        /// Housekeeping for every run: note a completed self-update, delete the ".old" EXE a
        /// swap left next to us, and delete staged downloads in %TEMP% from earlier runs
        /// (also cancelled or failed ones).
        /// </summary>
        public static void CleanUp(string[] args)
        {
            bool justUpdated = HasSwitch(args, UpdatedSwitch);
            if (justUpdated)
            {
                bool ranFromStaging = IsStagedPath(RunningExe);
                PostUpdateNotice = F(ranFromStaging ? "SelfUpdate_DoneStaged_Format" : "SelfUpdate_Done_Format",
                                     RunningVersion);
                Info($"Restarted after a self-update; now running {RunningVersion} from " +
                     (ranFromStaging ? "the staged copy (original file not replaced)." : "the original location."));
            }

            DeleteAsideFile(justUpdated ? AsideDeleteWait : TimeSpan.Zero);

            try
            {
                string running = RunningExe;
                foreach (string file in Directory.GetFiles(Path.GetTempPath(), _s.StagedPrefix + "*.exe"))
                {
                    if (string.Equals(file, running, StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        File.Delete(file);
                        Info($"Removed a staged installer download: {file}");
                    }
                    catch (Exception ex)
                    {
                        Info($"Staged installer {Path.GetFileName(file)} still in use ({ex.Message}); left in place.");
                    }
                }
            }
            catch (Exception ex)
            {
                Warn($"Could not sweep staged installer downloads: {ex.Message}");
            }
        }

        /// <summary>
        /// Whether to look for an update on this launch. Never in a non-interactive run
        /// (uninstall from Add/Remove Programs, quiet mode, an in-game updater's hand-off):
        /// removing a mod must not depend on a download, and nobody is there to answer.
        /// </summary>
        public static bool ShouldCheck(string[] args, bool nonInteractive)
        {
            if (HasSwitch(args, SkipSwitch))
            {
                Info($"Self-update check suppressed by {SkipSwitch}.");
                return false;
            }
            if (HasSwitch(args, UpdatedSwitch))
                return false;   // we are the update
            if (nonInteractive)
            {
                Info("Self-update check skipped: non-interactive run.");
                return false;
            }
            if (IsUnstampedBuild && DevFromVersion(args) == null)
            {
                Info($"Self-update check skipped: unstamped dev build (use {DevFromSwitch} <version> to test).");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Asks GitHub for the newest installer. Null when there is nothing to do, including
        /// on any failure. Never throws.
        /// </summary>
        public static SelfUpdateInfo Check(string[] args)
        {
            try
            {
                string running = DevFromVersion(args) ?? RunningVersion;
                if (running != RunningVersion)
                    Info($"DEV: posing as installer version {running}.");
                if (DevRepo(args) != null)
                    Info($"DEV: fetching from {DevRepo(args)}.");

                string text = DownloadText(LatestUrl(args, _s.VersionAssetName), TimeSpan.FromSeconds(15));
                if (string.IsNullOrEmpty(text))
                {
                    Info("No installer version file published; skipping the self-update check.");
                    return null;
                }

                ParseVersionFile(text, out string version, out string sha, out long size);
                if (string.IsNullOrEmpty(version))
                {
                    Warn($"{_s.VersionAssetName} carries no version; skipping the self-update.");
                    return null;
                }

                if (!IsNewer(version, running))
                {
                    Info($"Installer {running} is current (newest published: {version}).");
                    return null;
                }

                // Fatal to the update, not merely noted: without the hash there is nothing
                // to check an executable against before running it.
                if (string.IsNullOrEmpty(sha) || sha.Length != 64)
                {
                    Warn($"Installer {version} is published without a usable sha256; refusing to self-update.");
                    return null;
                }

                Info($"Installer self-update available: {running} -> {version} ({size} bytes).");
                return new SelfUpdateInfo
                {
                    Version = version,
                    RunningVersion = running,
                    Sha256 = sha,
                    SizeBytes = size,
                    DownloadUrl = LatestUrl(args, _s.InstallerAssetName),
                };
            }
            catch (Exception ex)
            {
                Warn($"Self-update check failed ({ex.Message}); continuing with the current version.");
                return null;
            }
        }

        /// <summary>
        /// Reads "key=value" lines. Unknown keys, blank lines and # comments are ignored so
        /// the format can grow; a BOM and CR line endings are tolerated.
        /// </summary>
        internal static void ParseVersionFile(string text, out string version, out string sha, out long size)
        {
            version = null;
            sha = null;
            size = 0;
            if (text == null) return;

            foreach (var raw in text.TrimStart('﻿').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                if (key == "version") version = val;
                else if (key == "sha256") sha = val.ToLowerInvariant();
                else if (key == "size") long.TryParse(val, out size);
            }
        }

        // ── Download and swap ───────────────────────────────────────────────────

        /// <summary>
        /// Downloads the new EXE into %TEMP% and verifies it; returns the staged path.
        /// Throws on any failure, with the partial file removed.
        /// </summary>
        public static async Task<string> DownloadAsync(SelfUpdateInfo info, Action<int> percent, CancellationToken cancel)
        {
            string staged = Path.Combine(Path.GetTempPath(), _s.StagedPrefix + info.Version + ".exe");
            TryDelete(staged);
            try
            {
                await DownloadToPathAsync(info.DownloadUrl, staged, percent, cancel).ConfigureAwait(false);
                VerifyStagedFile(staged, info);
                return staged;
            }
            catch
            {
                TryDelete(staged);
                throw;
            }
        }

        private static void VerifyStagedFile(string staged, SelfUpdateInfo info)
        {
            string actual = Sha256OfFile(staged);
            if (!string.Equals(actual, info.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                Error($"Self-update hash mismatch: expected {info.Sha256}, got {actual}.", null);
                throw new InvalidDataException(T("SelfUpdate_BadHash"));
            }

            string fileVersion = FileVersionInfo.GetVersionInfo(staged).FileVersion;
            if (string.IsNullOrEmpty(fileVersion))
                throw new InvalidDataException("The downloaded file carries no version information.");
            if (!IsNewer(fileVersion, info.RunningVersion))
                throw new InvalidDataException(
                    $"The downloaded file reports version {fileVersion}, which is not newer than {info.RunningVersion}.");

            Info($"Staged installer verified: {fileVersion}, sha256 ok.");
        }

        /// <summary>
        /// Swaps the verified EXE into the running EXE's place and starts it, or starts the
        /// staged copy when the swap fails. The caller returns straight afterwards.
        /// </summary>
        public static void ReplaceAndLaunch(string staged, string[] args)
        {
            string target = RunningExe;
            Launch(TryReplaceInPlace(staged, target) ? target : staged, args);
        }

        private static bool TryReplaceInPlace(string staged, string target)
        {
            if (string.IsNullOrEmpty(target) || !File.Exists(target) || IsStagedPath(target))
                return false;

            string aside = target + AsideSuffix;
            try
            {
                if (File.Exists(aside)) File.Delete(aside);
                File.Move(target, aside);
            }
            catch (Exception ex)
            {
                Warn($"Could not move the running installer aside ({ex.Message}); starting the update from {staged} instead.");
                return false;
            }

            try
            {
                File.Move(staged, target);
                Info($"Replaced {target} with the verified update; the previous version is {aside} until the new one deletes it.");
                return true;
            }
            catch (Exception ex)
            {
                Warn($"Could not move the update into {target} ({ex.Message}); restoring the original and starting {staged} instead.");
                TryDelete(target);   // a cross-volume move that died halfway
                try { File.Move(aside, target); }
                catch (Exception restoreEx) { Error($"Could not restore the original installer from {aside}", restoreEx); }
                return false;
            }
        }

        private static void DeleteAsideFile(TimeSpan wait)
        {
            string running = RunningExe;
            if (string.IsNullOrEmpty(running)) return;
            string aside = running + AsideSuffix;
            if (!File.Exists(aside)) return;

            var deadline = DateTime.UtcNow + wait;
            while (true)
            {
                try
                {
                    File.Delete(aside);
                    Info($"Removed the replaced installer: {aside}");
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    if (DateTime.UtcNow >= deadline)
                    {
                        Info($"Replaced installer {Path.GetFileName(aside)} still in use ({ex.Message}); left for the next run.");
                        return;
                    }
                    Thread.Sleep(250);
                }
            }
        }

        private static bool IsStagedPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string dir = (Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar);
            string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            return string.Equals(dir, temp, StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(path).StartsWith(_s.StagedPrefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Starts the EXE with this run's arguments, so a passed game path survives the restart.</summary>
        private static void Launch(string exe, string[] args)
        {
            var forwarded = new StringBuilder();
            var list = args ?? new string[0];
            for (int i = 0; i < list.Length; i++)
            {
                if (IsSwitch(list[i], SkipSwitch) || IsSwitch(list[i], UpdatedSwitch)) continue;
                if (IsSwitch(list[i], DevFromSwitch) || IsSwitch(list[i], DevRepoSwitch)) { i++; continue; }
                forwarded.Append(Quote(list[i])).Append(' ');
            }
            forwarded.Append(UpdatedSwitch);

            Info($"Starting the updated installer: {exe} {forwarded}");
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = forwarded.ToString(),
                UseShellExecute = true,     // keeps the elevation we already hold
                WorkingDirectory = Path.GetDirectoryName(exe) ?? string.Empty,
            });
        }

        // ── HTTP ────────────────────────────────────────────────────────────────

        private static string LatestUrl(string[] args, string asset) =>
            $"{(DevRepo(args) ?? _s.RepoUrl).TrimEnd('/')}/releases/latest/download/{asset}";

        private static HttpClient NewClient(TimeSpan timeout)
        {
            var http = new HttpClient { Timeout = timeout };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(_s.UserAgent);
            return http;
        }

        /// <summary>
        /// The version file, three attempts. Null on 404 (nothing published yet, or a
        /// release from before self-update existed); throws on other failures.
        /// </summary>
        private static string DownloadText(string url, TimeSpan timeout)
        {
            int[] delaysMs = { 1000, 3000 };
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    using (var http = NewClient(timeout))
                    using (var response = http.GetAsync(url).GetAwaiter().GetResult())
                    {
                        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
                        response.EnsureSuccessStatusCode();
                        return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    }
                }
                catch (Exception ex) when (attempt <= delaysMs.Length)
                {
                    Warn($"Installer version check: attempt {attempt} failed ({ex.Message}), retrying.");
                    Thread.Sleep(delaysMs[attempt - 1]);
                }
            }
        }

        private static async Task DownloadToPathAsync(string url, string path, Action<int> percent, CancellationToken cancel)
        {
            using (var http = NewClient(TimeSpan.FromMinutes(10)))
            using (var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;
                using (var src = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var dst = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    var buffer = new byte[81920];
                    long read = 0;
                    int last = -1, n;
                    while ((n = await src.ReadAsync(buffer, 0, buffer.Length, cancel).ConfigureAwait(false)) > 0)
                    {
                        await dst.WriteAsync(buffer, 0, n, cancel).ConfigureAwait(false);
                        read += n;
                        if (total > 0 && percent != null)
                        {
                            int p = (int)(read * 100 / total.Value);
                            if (p != last) { last = p; percent(p); }
                        }
                    }
                }
            }
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        private static string DevFromVersion(string[] args) => SwitchValue(args, DevFromSwitch);

        private static string DevRepo(string[] args) =>
            DevFromVersion(args) != null ? SwitchValue(args, DevRepoSwitch) : null;

        private static string SwitchValue(string[] args, string name)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length - 1; i++)
                if (IsSwitch(args[i], name)) return args[i + 1];
            return null;
        }

        private static string Quote(string arg) =>
            arg != null && arg.IndexOf(' ') >= 0 && !arg.StartsWith("\"") ? "\"" + arg + "\"" : arg;

        private static void TryDelete(string path)
        {
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { Warn($"Could not delete {path}: {ex.Message}"); }
        }

        private static string Sha256OfFile(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var sb = new StringBuilder(64);
                foreach (byte b in sha.ComputeHash(fs)) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool HasSwitch(string[] args, string name)
        {
            if (args == null) return false;
            foreach (var a in args)
                if (IsSwitch(a, name)) return true;
            return false;
        }

        private static bool IsSwitch(string arg, string name) => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase);
    }
}
