using System;

namespace InstallerKit
{
    /// <summary>
    /// Everything the self-updater needs from the installer that hosts it. The InstallerKit
    /// folder holds no project names, no logger and no locale class of its own, so the same
    /// files can serve every installer (Accessible Arena, KOTOR, Sku, WowVision); each host
    /// fills this in once at start-up and passes it to <see cref="SelfUpdater.Configure"/>.
    ///
    /// <para>Published protocol, shared by all of them: next to the installer EXE on the
    /// repository's rolling <c>releases/latest/download/</c> URL sits a small text file
    /// (<see cref="VersionAssetName"/>):</para>
    /// <code>
    /// version=1.7.1
    /// sha256=&lt;64 hex of the EXE&gt;
    /// size=1472512
    /// </code>
    /// <para>Both are plain github.com downloads, never api.github.com, so the check cannot
    /// run into the API's 60-requests-an-hour limit.</para>
    /// </summary>
    public sealed class SelfUpdateSettings
    {
        /// <summary>Repository URL, "https://github.com/owner/repo".</summary>
        public string RepoUrl;

        /// <summary>Release asset name of the installer EXE.</summary>
        public string InstallerAssetName;

        /// <summary>Release asset name of the version file.</summary>
        public string VersionAssetName = "installer-version.txt";

        /// <summary>
        /// File name prefix for the download staged in %TEMP% ("&lt;prefix&gt;&lt;version&gt;.exe").
        /// Must differ from anything else the project writes there (an in-game updater that
        /// fetches the installer under its asset name, for instance).
        /// </summary>
        public string StagedPrefix;

        /// <summary>User-Agent for the requests; github.com rejects requests without one.</summary>
        public string UserAgent = "InstallerKit";

        /// <summary>
        /// Localized string for a key. The kit uses the SelfUpdate_* keys listed in
        /// InstallerKit/README.md; the host's locale files carry them.
        /// </summary>
        public Func<string, string> Text;

        public Action<string> LogInfo;
        public Action<string> LogWarning;
        public Action<string, Exception> LogError;
    }
}
