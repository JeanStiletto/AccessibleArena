using System;
using System.Windows.Forms;
using System.Windows.Forms.Automation;

namespace InstallerKit
{
    /// <summary>
    /// Speaks a message through the screen reader right away. WinForms labels are not UIA
    /// live regions: writing <c>label.Text</c> tells NVDA, JAWS or Narrator nothing until the
    /// user goes and finds the label, so progress and errors need a UIA notification.
    /// Needs .NET Framework 4.8 or newer. Never throws: a missing announcement must not take
    /// down an install.
    /// </summary>
    public static class ScreenReaderAnnouncer
    {
        public static void Announce(Control source, string message)
        {
            if (source == null || string.IsNullOrEmpty(message)) return;
            try
            {
                source.AccessibilityObject?.RaiseAutomationNotification(
                    AutomationNotificationKind.ActionCompleted,
                    AutomationNotificationProcessing.MostRecent,
                    message);
            }
            catch (Exception ex)
            {
                SelfUpdater.Warn($"Could not raise automation notification: {ex.Message}");
            }
        }
    }
}
