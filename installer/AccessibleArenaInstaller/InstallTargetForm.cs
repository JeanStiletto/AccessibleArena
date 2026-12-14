using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AccessibleArenaInstaller
{
    /// <summary>
    /// "Which MTGA installations should the mod go into?" Shown only when more than one is
    /// found. One checkbox per installation, so a player with both the WotC and the Steam
    /// version can update both in one run, and nobody gets the mod silently put into a folder
    /// they no longer play from.
    ///
    /// Each checkbox's accessible name carries the whole status ("Steam: C:\…\MTGA.
    /// Accessible Arena 1.7 installed, speech library missing"), so focusing it reads
    /// everything needed to decide. Ticks start on the remembered choice; without one, on
    /// every installation that already has the mod.
    /// </summary>
    public class InstallTargetForm : Form
    {
        private readonly List<MtgaInstall> _installs;
        private readonly List<CheckBox> _boxes = new List<CheckBox>();

        /// <summary>The ticked folders. Valid when <see cref="Confirmed"/> is true.</summary>
        public List<string> SelectedPaths { get; } = new List<string>();

        public bool Confirmed { get; private set; }

        public InstallTargetForm(List<MtgaInstall> installs)
        {
            _installs = installs;
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            Text = InstallerLocale.Get("Target_Title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var titleLabel = new Label
            {
                Text = InstallerLocale.Get("Target_Heading"),
                Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
                Location = new Point(20, 20),
                Size = new Size(560, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var introLabel = new Label
            {
                Text = InstallerLocale.Get("Target_Intro"),
                Location = new Point(20, 60),
                Size = new Size(560, 50)
            };

            Controls.Add(titleLabel);
            Controls.Add(introLabel);

            bool anyRemembered = _installs.Exists(i => i.Remembered);
            int y = 115;
            foreach (var install in _installs)
            {
                bool preselect = anyRemembered ? install.Remembered : install.ModVersion != null;
                string status = Describe(install);
                var box = new CheckBox
                {
                    Text = $"{SourceName(install.Source)}: {install.Path} ({status})",
                    AccessibleName = $"{SourceName(install.Source)}: {install.Path}. {status}",
                    Location = new Point(20, y),
                    Size = new Size(560, 40),
                    Checked = preselect,
                    Tag = install.Path
                };
                _boxes.Add(box);
                Controls.Add(box);
                y += 45;
            }

            var continueButton = new Button
            {
                Text = InstallerLocale.Get("Target_ContinueButton"),
                Location = new Point(370, y + 10),
                Size = new Size(100, 30)
            };
            continueButton.Click += (s, e) => Continue();

            var cancelButton = new Button
            {
                Text = InstallerLocale.Get("Target_CancelButton"),
                Location = new Point(480, y + 10),
                Size = new Size(100, 30)
            };
            cancelButton.Click += (s, e) => Close();

            Controls.Add(continueButton);
            Controls.Add(cancelButton);
            AcceptButton = continueButton;
            CancelButton = cancelButton;
            ClientSize = new Size(600, y + 55);

            AccessibleDescription = $"{titleLabel.Text}. {introLabel.Text}";
            Shown += (s, e) => _boxes[0].Focus();
        }

        private void Continue()
        {
            SelectedPaths.Clear();
            foreach (var box in _boxes)
            {
                if (box.Checked)
                    SelectedPaths.Add((string)box.Tag);
            }

            if (SelectedPaths.Count == 0)
            {
                MessageBox.Show(
                    InstallerLocale.Get("Target_NoneChosen_Text"),
                    InstallerLocale.Get("Target_NoneChosen_Title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                _boxes[0].Focus();
                return;
            }

            Logger.Info($"User chose MTGA folders: {string.Join("; ", SelectedPaths)}");
            Confirmed = true;
            Close();
        }

        private static string Describe(MtgaInstall install)
        {
            var parts = new List<string>
            {
                install.ModVersion != null
                    ? InstallerLocale.Format("Target_ModInstalled_Format", Program.DisplayVersion(install.ModVersion))
                    : InstallerLocale.Get("Target_ModNotInstalled")
            };
            if (install.ModVersion != null && !install.HasSpeechRuntime)
                parts.Add(InstallerLocale.Get("Target_SpeechMissing"));
            if (install.Remembered)
                parts.Add(InstallerLocale.Get("Target_Remembered"));
            return string.Join(", ", parts);
        }

        public static string SourceName(MtgaSource source)
        {
            switch (source)
            {
                case MtgaSource.Steam: return "Steam";
                case MtgaSource.Epic: return "Epic Games";
                case MtgaSource.WotC: return "Wizards of the Coast";
                default: return InstallerLocale.Get("Target_SourceCustom");
            }
        }
    }
}
