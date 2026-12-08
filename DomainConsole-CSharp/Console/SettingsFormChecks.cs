using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
            var form = (FrameworkElement)SettingsTab.Content;
            MainTabs.SelectedItem = CommandsTab;
            UpdateLayout();
            SettingsTab.Content = null;
            // Keep the real WPF form independent of the Actions desktop resolution.
            form.SetValue(TextElement.FontSizeProperty, FontSize);
            form.SetValue(TextElement.FontFamilyProperty, FontFamily);
            form.SetResourceReference(TextElement.ForegroundProperty, "TextPrimary");
            try
            {
                foreach (int theme in new[] { 0, 1, 2 })
                {
                    Theme.Apply(theme, false);
                    foreach (bool narrow in new[] { false, true })
                    {
                        var viewport = narrow ? new Size(480, 580) : new Size(938, 840);
                        form.Width = viewport.Width;
                        form.Height = viewport.Height;
                        form.Measure(viewport);
                        form.Arrange(new Rect(viewport));
                        form.UpdateLayout();

                        var first = SettingsGroups.Children[0].TranslatePoint(new Point(), SettingsGroups);
                        var second = SettingsGroups.Children[1].TranslatePoint(new Point(), SettingsGroups);
                        bool oneColumn = second.Y > first.Y + 1;
                        if (oneColumn != narrow || Math.Abs(OverviewHours.ActualWidth - WsusPort.ActualWidth) > 1 ||
                            Math.Abs(OverviewHours.ActualHeight - RebootProbeSeconds.ActualHeight) > 1)
                            throw new Exception($"Settings layout: theme={theme}, narrow={narrow}, width={SettingsGroups.ActualWidth}, " +
                                $"positions={first}/{second}, inputs={OverviewHours.ActualWidth}/{WsusPort.ActualWidth} x " +
                                $"{OverviewHours.ActualHeight}/{RebootProbeSeconds.ActualHeight}.");

                        var bitmap = new RenderTargetBitmap((int)viewport.Width, (int)viewport.Height, 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(form);
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var image = File.Create(Path.Combine(Path.GetTempPath(), $"ui-settings197-{theme}-{(narrow ? "narrow" : "wide")}.png"));
                        encoder.Save(image);
                    }
                }
            }
            finally
            {
                form.ClearValue(TextElement.FontSizeProperty);
                form.ClearValue(TextElement.FontFamilyProperty);
                form.ClearValue(TextElement.ForegroundProperty);
                form.ClearValue(WidthProperty);
                form.ClearValue(HeightProperty);
                SettingsTab.Content = form;
                MainTabs.SelectedItem = SettingsTab;
                UpdateLayout();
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
            MainTabs.SelectedItem = oldTab;
            UpdateLayout();
        }
    }
}
