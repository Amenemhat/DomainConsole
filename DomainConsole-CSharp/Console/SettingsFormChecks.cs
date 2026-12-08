using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DomainConsole;

public partial class MainWindow
{
    void VerifySettingsForm()
    {
        var root = (Grid)Content;
        var sidebar = root.ColumnDefinitions[0];
        var oldRootSize = new Size(root.ActualWidth, root.ActualHeight);
        var oldSidebar = sidebar.Width;
        var oldWidth = Width;
        var oldHeight = Height;
        var oldTheme = Theme.Current;
        var oldTab = MainTabs.SelectedItem;
        var oldOverview = overviewSettings;
        var oldNext = nextOverview;
        var oldPaused = overviewPaused;
        string overviewPath = Path.Combine(Store.Root, "overview-settings.json");
        var oldOverviewFile = File.Exists(overviewPath) ? File.ReadAllBytes(overviewPath) : null;
        string oldHours = OverviewHours.Text, oldDays = UncopiedDays.Text, oldHost = WsusHost.Text;
        bool? oldAuto = OverviewAutomatic.IsChecked;

        try
        {
            WsusSettings_Click(this, new RoutedEventArgs());
            if (MainTabs.SelectedItem != SettingsTab)
                throw new Exception("Settings gear did not open settings.");

            OverviewAutomatic.IsChecked = oldOverview.Automatic;
            OverviewHours.Text = oldOverview.Hours.ToString();
            foreach (int theme in new[] { 0, 1, 2 })
            {
                Theme.Apply(theme, false);
                foreach (bool narrow in new[] { false, true })
                {
                    Width = narrow ? 1000 : 1480;
                    Height = narrow ? 640 : 940;
                    sidebar.Width = new GridLength(narrow ? 410 : 250);
                    UpdateLayout();
                    Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
                    UpdateLayout();
                    // The Actions desktop can clamp the outer window to the monitor's width.
                    // Measure the real workspace directly so both viewport sizes are exercised.
                    var viewport = new Size(Width, Height);
                    root.Measure(viewport);
                    root.Arrange(new Rect(viewport));
                    var first = SettingsGroups.Children[0].TranslatePoint(new Point(), SettingsGroups);
                    var second = SettingsGroups.Children[1].TranslatePoint(new Point(), SettingsGroups);
                    bool oneColumn = second.Y > first.Y + 1;
                    string? layoutError = null;
                    if (oneColumn != narrow || Math.Abs(OverviewHours.ActualWidth - WsusPort.ActualWidth) > 1 ||
                        Math.Abs(OverviewHours.ActualHeight - RebootProbeSeconds.ActualHeight) > 1 || !ThemeBox.IsVisible)
                        layoutError = $"Settings layout: theme={theme}, narrow={narrow}, width={SettingsGroups.ActualWidth}, " +
                            $"positions={first}/{second}, inputs={OverviewHours.ActualWidth}/{WsusPort.ActualWidth} x " +
                            $"{OverviewHours.ActualHeight}/{RebootProbeSeconds.ActualHeight}, theme field visible={ThemeBox.IsVisible}.";
                    CaptureContent38($"settings197-{theme}-{(narrow ? "narrow" : "wide")}", viewport.Width, viewport.Height);
                    if (layoutError != null)
                        throw new Exception(layoutError);
                }
            }

            OverviewAutomatic.IsChecked = oldOverview.Automatic;
            OverviewHours.Text = oldOverview.Hours == 4 ? "3" : "4";
            WsusHost.Text = "unsaved-settings.fixture.invalid";
            UncopiedDays.Text = "0";
            SaveSettings_Click(this, new RoutedEventArgs());
            if (ReadWsus().Host == WsusHost.Text || overviewSettings.Hours != oldOverview.Hours ||
                (File.Exists(overviewPath) != (oldOverviewFile != null)) ||
                (oldOverviewFile != null && !File.ReadAllBytes(overviewPath).AsSpan().SequenceEqual(oldOverviewFile)) ||
                !SettingsFeedback.Text.Contains("Срок хранения неполученных результатов"))
                throw new Exception("An invalid field allowed a partial settings save.");

            WsusHost.Text = oldHost;
            UncopiedDays.Text = oldDays;
            SaveSettings_Click(this, new RoutedEventArgs());
            if (overviewSettings.Hours != int.Parse(OverviewHours.Text) ||
                Store.Read("overview-settings.json", new OverviewSettings()).Hours != overviewSettings.Hours ||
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
            OverviewHours.Text = oldHours;
            OverviewAutomatic.IsChecked = oldAuto;
            UncopiedDays.Text = oldDays;
            WsusHost.Text = oldHost;
            SetSettingsFeedback("", "TextMuted");
            Theme.Apply(oldTheme, false);
            sidebar.Width = oldSidebar;
            Width = oldWidth;
            Height = oldHeight;
            MainTabs.SelectedItem = oldTab;
            root.Measure(oldRootSize);
            root.Arrange(new Rect(oldRootSize));
            UpdateLayout();
        }
    }
}
