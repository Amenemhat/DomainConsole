using System.IO;
using System.Windows;
using System.Windows.Controls;


namespace DomainConsole;

public partial class MainWindow
{
    void VerifySettingsForm()
    {
        var oldTheme = Theme.Current;
        var oldTab = MainTabs.SelectedItem;
        var oldOverview = overviewSettings;
        var oldNext = nextOverview;
        var oldPaused = overviewPaused;
        string reportAgePath = Path.Combine(Store.Root, "report-age-hours.json");
        var oldReportAgeFile = File.Exists(reportAgePath) ? File.ReadAllBytes(reportAgePath) : null;
        int oldReportHours = ReportPresentation35.FreshHours;
        string oldReportHoursText = ReportAgeBox.Text;
        string overviewPath = Path.Combine(Store.Root, "overview-settings.json");
        var oldOverviewFile = File.Exists(overviewPath) ? File.ReadAllBytes(overviewPath) : null;
        string oldHours = OverviewHours.Text, oldDays = UncopiedDays.Text, oldHost = WsusHost.Text;
        bool? oldAuto = OverviewAutomatic.IsChecked;

        try
        {
            WsusSettings_Click(this, new RoutedEventArgs());
            UpdateLayout();
            if (MainTabs.SelectedItem != SettingsTab || !ThemeBox.IsVisible)
                throw new Exception("Settings gear did not open settings.");

            OverviewAutomatic.IsChecked = oldOverview.Automatic;
            OverviewHours.Text = oldOverview.Hours.ToString();
            SetSettingsFeedback("", "TextMuted");
            // Verify the panel independently of desktop resolution, then render the live
            // settings tab with the real controls and styles in each palette.
            foreach (double width in new[] { 480d, 938d })
            {
                var panel = new SettingsCardPanel();
                var first = new Border { Height = 40 };
                var second = new Border { Height = 40 };
                panel.Children.Add(first);
                panel.Children.Add(second);
                var viewport = new Size(width, 120);
                panel.Measure(viewport);
                panel.Arrange(new Rect(viewport));
                var offset = second.TranslatePoint(new Point(), panel);
                bool oneColumn = width < 660;
                if (Math.Abs(first.ActualWidth - (oneColumn ? width : width / 2)) > 1 ||
                    Math.Abs(offset.Y - (oneColumn ? 40 : 0)) > 1 ||
                    Math.Abs(offset.X - (oneColumn ? 0 : width / 2)) > 1)
                    throw new Exception($"Settings cards did not fit the {width}px viewport: offset={offset}, width={first.ActualWidth}.");
            }

            foreach (int theme in new[] { 0, 1, 2 })
            {
                Theme.Apply(theme, false);
                UpdateLayout();
                if (Math.Abs(OverviewHours.ActualWidth - WsusPort.ActualWidth) > 1 ||
                    Math.Abs(OverviewHours.ActualHeight - RebootProbeSeconds.ActualHeight) > 1 ||
                    OverviewHours.ActualWidth < 1 || !ThemeBox.IsVisible)
                    throw new Exception($"The settings inputs in theme {theme} are missing or have inconsistent sizes.");
                Capture32($"settings197-{theme}-window");
            }

            OverviewAutomatic.IsChecked = oldOverview.Automatic;
            OverviewHours.Text = oldOverview.Hours == 4 ? "3" : "4";
            WsusHost.Text = "unsaved-settings.fixture.invalid";
            int reportHours = oldReportHours == 48 ? 24 : 48;
            ReportAgeBox.Text = reportHours.ToString();
            UncopiedDays.Text = "0";
            SaveSettings_Click(this, new RoutedEventArgs());
            if (ReadWsus().Host == WsusHost.Text || overviewSettings.Hours != oldOverview.Hours ||
                ReportPresentation35.FreshHours != oldReportHours ||
                (File.Exists(overviewPath) != (oldOverviewFile != null)) ||
                (oldOverviewFile != null && !File.ReadAllBytes(overviewPath).AsSpan().SequenceEqual(oldOverviewFile)) ||
                !SettingsFeedback.Text.Contains("Срок хранения неполученных результатов"))
                throw new Exception("An invalid field allowed a partial settings save.");

            WsusHost.Text = oldHost;
            UncopiedDays.Text = oldDays;
            SaveSettings_Click(this, new RoutedEventArgs());
            if (overviewSettings.Hours != int.Parse(OverviewHours.Text) ||
                Store.Read("overview-settings.json", new OverviewSettings()).Hours != overviewSettings.Hours ||
                ReportPresentation35.FreshHours != reportHours || Store.Read("report-age-hours.json", 24) != reportHours ||
                SettingsFeedback.Text != "Настройки сохранены.")
                throw new Exception("One settings save did not persist the verified value.");

            WsusSettings_Click(this, new RoutedEventArgs());
            WsusSettings_Click(this, new RoutedEventArgs());
            if (MainTabs.SelectedItem != SettingsTab || OverviewHours.Text != overviewSettings.Hours.ToString())
                throw new Exception("Saved settings were lost on reopening the panel.");
        }
        finally
        {
            overviewSettings = oldOverview;
            nextOverview = oldNext;
            overviewPaused = oldPaused;
            if (oldOverviewFile == null)
                File.Delete(overviewPath);
            else
                DataBackup57.DurableReplace(overviewPath, oldOverviewFile);
            if (oldReportAgeFile == null)
                File.Delete(reportAgePath);
            else
                DataBackup57.DurableReplace(reportAgePath, oldReportAgeFile);
            ReportPresentation35.ApplyFreshHours(oldReportHours);
            ReportAgeBox.Text = oldReportHoursText;
            OverviewHours.Text = oldHours;
            OverviewAutomatic.IsChecked = oldAuto;
            UncopiedDays.Text = oldDays;
            WsusHost.Text = oldHost;
            SetSettingsFeedback("", "TextMuted");
            Theme.Apply(oldTheme, false);
            MainTabs.SelectedItem = oldTab;
            UpdateLayout();
        }
    }
}
