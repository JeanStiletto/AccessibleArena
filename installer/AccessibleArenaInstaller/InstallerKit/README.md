# InstallerKit

Code shared by the WinForms installers of Accessible Arena, KOTOR, Sku and WowVision. The files hold no project names, logger or locale class of their own; the host passes those in. Namespace: `InstallerKit`. Needs .NET Framework 4.8 or .NET 6+ for Windows (UIA notifications).

## Self-update

### Files

- `SelfUpdateSettings.cs`: what the host supplies (repository, asset names, temp prefix, text lookup, logging).
- `SelfUpdater.cs`: the version check, download, verification, the swap and the restart.
- `SelfUpdatePromptForm.cs`: the accessible prompt. The update button is the default and holds the focus; progress is spoken in ten-percent steps.
- `ScreenReaderAnnouncer.cs`: UIA notifications, so status changes are spoken.

### Published protocol

Next to the installer EXE on the rolling `releases/latest/download/` URL, the release script publishes `installer-version.txt`:

```
version=1.7.1
sha256=<64 hex of the EXE>
size=1472512
```

The EXE must be stamped with the same version (`-p:Version=`). An unstamped build (version 0.0.0) never offers itself an update. Only github.com downloads are used, never api.github.com.

### Behaviour

- **Swap:** the running EXE is renamed to `<name>.old`, the verified download moves into its name and is started with `--self-updated`. The new instance deletes the `.old` file and tells the user what happened.
- **Fallback:** if the swap fails, the staged copy runs and says that the launched file is still old.
- **Never runs an unverified file:** the SHA-256 must match, and the file's own version resource must be newer.
- **Never blocks:** offline, a bad hash, or a "no" all continue with the current EXE.

### Switches

- `--no-self-update`: skip the check.
- `--self-updated`: set on the restarted instance.
- `--dev-self-update-from <version>`: a dev build poses as that version, to test the update path.
- `--dev-self-update-repo <url>`: together with the switch above, fetch from a local test server laid out like github.com (`<url>/releases/latest/download/...`).

### Host wiring

1. At start-up, call `SelfUpdater.Configure(new SelfUpdateSettings { ... })`.
2. Call `SelfUpdater.CleanUp(args)`. Show `PostUpdateNotice` if it is set.
3. If `ShouldCheck(args, nonInteractive)` is true, call `Check(args)`.
4. If that returns an offer, run `SelfUpdatePromptForm`. On `Restart`, call `ReplaceAndLaunch(prompt.StagedExe, args)` and exit.

Accessible Arena does this in `Program.RunSelfUpdate`.

### Locale keys

The host's locale files carry these keys:

- `SelfUpdate_Title`
- `SelfUpdate_Heading`
- `SelfUpdate_Body_Format`: {0} running, {1} new, {2} MB
- `SelfUpdate_StatusAcc`
- `SelfUpdate_UpdateButton`
- `SelfUpdate_UpdateAcc_Format`: {0} new
- `SelfUpdate_SkipButton`
- `SelfUpdate_SkipAcc`
- `SelfUpdate_CancelButton`
- `SelfUpdate_CancelAcc`
- `SelfUpdate_Working`
- `SelfUpdate_Progress_Format`: {0} percent
- `SelfUpdate_Restarting_Format`: {0} new
- `SelfUpdate_Failed_Format`: {0} error, {1} running
- `SelfUpdate_FailedTitle`
- `SelfUpdate_BadHash`
- `SelfUpdate_Done_Format`: {0} now running
- `SelfUpdate_DoneStaged_Format`: {0} now running
- `SelfUpdate_DoneTitle`
