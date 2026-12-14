using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace InstallerKit
{
    /// <summary>What happened on the self-update screen.</summary>
    public enum SelfUpdateChoice
    {
        /// <summary>Carry on with the EXE that is running.</summary>
        Skip,

        /// <summary>The new EXE is downloaded and verified; the caller must start it.</summary>
        Restart,
    }

    /// <summary>
    /// Offers the installer's own update and carries it out. Shown BEFORE every other
    /// screen: the update ends in a restart, and asking later would throw away choices the
    /// user already made, with a window vanishing mid-install that cannot be followed by ear.
    ///
    /// <para>The update is recommended, not enforced: it is the default button and holds the
    /// focus, "Continue with the current version" stays a real answer. The download runs in
    /// this window (no extra focus change), with progress spoken at ten-percent steps.</para>
    /// </summary>
    public class SelfUpdatePromptForm : Form
    {
        public SelfUpdateChoice Choice { get; private set; } = SelfUpdateChoice.Skip;

        /// <summary>Verified staged EXE, set once <see cref="Choice"/> is Restart.</summary>
        public string StagedExe { get; private set; }

        private readonly SelfUpdateInfo _info;
        private readonly CancellationTokenSource _cancel = new CancellationTokenSource();
        private bool _working;

        private Label _titleLabel;
        private Label _infoLabel;
        private Label _statusLabel;
        private Button _updateButton;
        private Button _skipButton;

        public SelfUpdatePromptForm(SelfUpdateInfo info)
        {
            _info = info;
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            Text = SelfUpdater.T("SelfUpdate_Title");
            ClientSize = new Size(585, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _titleLabel = new Label
            {
                Text = SelfUpdater.T("SelfUpdate_Heading"),
                Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
                Location = new Point(20, 20),
                Size = new Size(545, 30),
            };

            string size = _info.SizeMb > 0 ? _info.SizeMb.ToString() : "?";
            _infoLabel = new Label
            {
                Text = SelfUpdater.F("SelfUpdate_Body_Format", _info.RunningVersion, _info.Version, size),
                Location = new Point(20, 58),
                Size = new Size(545, 150),
            };

            // Empty until something happens: a "ready" line is one more thing to read past.
            _statusLabel = new Label
            {
                Text = string.Empty,
                Location = new Point(20, 212),
                Size = new Size(545, 40),
                AccessibleName = SelfUpdater.T("SelfUpdate_StatusAcc"),
            };

            _updateButton = new Button
            {
                Text = SelfUpdater.T("SelfUpdate_UpdateButton"),
                Location = new Point(20, 262),
                Size = new Size(545, 38),
                AccessibleName = SelfUpdater.F("SelfUpdate_UpdateAcc_Format", _info.Version),
            };
            _updateButton.Click += OnUpdate;

            _skipButton = new Button
            {
                Text = SelfUpdater.T("SelfUpdate_SkipButton"),
                Location = new Point(20, 308),
                Size = new Size(545, 38),
                AccessibleName = SelfUpdater.T("SelfUpdate_SkipAcc"),
            };
            _skipButton.Click += OnSkip;

            Controls.AddRange(new Control[] { _titleLabel, _infoLabel, _statusLabel, _updateButton, _skipButton });

            AcceptButton = _updateButton;
            CancelButton = _skipButton;
            ActiveControl = _updateButton;

            string announce = $"{_titleLabel.Text}. {_infoLabel.Text}";
            AccessibleDescription = announce;
            _updateButton.AccessibleDescription = announce;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            ScreenReaderAnnouncer.Announce(this, $"{_titleLabel.Text}. {_infoLabel.Text}");
        }

        private void OnSkip(object sender, EventArgs e)
        {
            // Also the way out of a hanging download.
            if (_working)
            {
                SelfUpdater.Info("User cancelled the installer self-update download.");
                _cancel.Cancel();
                return;
            }

            SelfUpdater.Info($"User skipped the installer self-update to {_info.Version}.");
            Choice = SelfUpdateChoice.Skip;
            Close();
        }

        private async void OnUpdate(object sender, EventArgs e)
        {
            if (_working) return;
            _working = true;
            _updateButton.Enabled = false;
            _skipButton.Text = SelfUpdater.T("SelfUpdate_CancelButton");
            _skipButton.AccessibleName = SelfUpdater.T("SelfUpdate_CancelAcc");
            ActiveControl = _skipButton;
            SetStatus(SelfUpdater.T("SelfUpdate_Working"), announce: true);

            try
            {
                int lastAnnounced = -1;
                string staged = await SelfUpdater.DownloadAsync(_info, pct =>
                {
                    // Back onto the UI thread: a UIA notification raised off-thread reaches nobody.
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)(() =>
                    {
                        int step = pct / 10 * 10;
                        bool speak = step > lastAnnounced;
                        if (speak) lastAnnounced = step;
                        SetStatus(SelfUpdater.F("SelfUpdate_Progress_Format", pct), speak);
                    }));
                }, _cancel.Token);

                SetStatus(SelfUpdater.F("SelfUpdate_Restarting_Format", _info.Version), announce: true);
                StagedExe = staged;
                Choice = SelfUpdateChoice.Restart;

                // Let the announcement be spoken before the window and the process go away.
                await Task.Delay(700);
                Close();
            }
            catch (OperationCanceledException)
            {
                SelfUpdater.Info("Installer self-update cancelled by the user.");
                _working = false;   // first, or OnFormClosing refuses our own Close
                Choice = SelfUpdateChoice.Skip;
                Close();
            }
            catch (Exception ex)
            {
                SelfUpdater.Error("Installer self-update failed", ex);
                _working = false;
                _updateButton.Enabled = true;
                _skipButton.Text = SelfUpdater.T("SelfUpdate_SkipButton");
                _skipButton.AccessibleName = SelfUpdater.T("SelfUpdate_SkipAcc");
                SetStatus(string.Empty, announce: false);

                // A box, not only an announcement: it can be read twice, and it says what
                // still works.
                MessageBox.Show(this,
                    SelfUpdater.F("SelfUpdate_Failed_Format", ex.Message, _info.RunningVersion),
                    SelfUpdater.T("SelfUpdate_FailedTitle"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                ActiveControl = _skipButton;
            }
        }

        private void SetStatus(string text, bool announce)
        {
            _statusLabel.Text = text;
            if (announce) ScreenReaderAnnouncer.Announce(this, text);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Closing mid-download is a cancel: keep the window until the transfer has
            // unwound, so the caller never walks on with a half-written file in flight.
            if (_working && Choice != SelfUpdateChoice.Restart)
            {
                _cancel.Cancel();
                Choice = SelfUpdateChoice.Skip;
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _cancel.Dispose();
            base.Dispose(disposing);
        }
    }
}
