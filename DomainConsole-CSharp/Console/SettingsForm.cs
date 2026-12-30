using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace DomainConsole;

public sealed class SettingsCardPanel : Panel
{
    static int Columns(double width) => width >= 660 ? 2 : 1;

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsPositiveInfinity(available.Width) ? MaxWidth : available.Width;
        int columns = Columns(width);
        double height = 0;
        for (int first = 0; first < InternalChildren.Count; first += columns)
        {
            double rowHeight = 0;
            for (int i = first; i < Math.Min(first + columns, InternalChildren.Count); i++)
            {
                var card = InternalChildren[i];
                card.Measure(new Size(width / columns, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, card.DesiredSize.Height);
            }
            height += rowHeight;
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size available)
    {
        int columns = Columns(available.Width);
        double columnWidth = available.Width / columns;
        double top = 0;
        for (int first = 0; first < InternalChildren.Count; first += columns)
        {
            int end = Math.Min(first + columns, InternalChildren.Count);
            double rowHeight = 0;
            for (int i = first; i < end; i++)
                rowHeight = Math.Max(rowHeight, InternalChildren[i].DesiredSize.Height);

            for (int i = first; i < end; i++)
                InternalChildren[i].Arrange(new Rect((i - first) * columnWidth, top, columnWidth, rowHeight));
            top += rowHeight;
        }
        return available;
    }
}

public partial class MainWindow
{
    WsusSettings activeWsus = Store.Read("wsus-settings.json", new WsusSettings());

    void SetupSettingsForm()
    {
        void Edited(object sender, RoutedEventArgs e)
        {
            if (IsLoaded && MainTabs.SelectedItem == SettingsTab && e.OriginalSource is TextBox or CheckBox or ComboBox)
                SetSettingsFeedback("Есть несохранённые изменения.", "TextMuted");
        }

        SettingsGroups.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler(Edited));
        SettingsGroups.AddHandler(ComboBox.SelectionChangedEvent, new SelectionChangedEventHandler(Edited));
        SettingsGroups.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(Edited));
        SettingsGroups.AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(Edited));
    }

    void SetSettingsFeedback(string message, string color)
    {
        SettingsFeedback.Text = message;
        SettingsFeedback.SetResourceReference(TextBlock.ForegroundProperty, color);
    }

    static bool ValidWsusHost(string host) =>
        !System.Net.IPAddress.TryParse(host, out _) && !host.Contains('/') && !host.Contains(':');

    static InvalidOperationException InvalidSetting(Control field, string message)
    {
        field.BringIntoView();
        field.Focus();
        if (field is TextBox input)
            input.SelectAll();
        return new InvalidOperationException(message);
    }

    static int ReadSetting(TextBox field, string label, int min, int max = int.MaxValue)
    {
        if (int.TryParse(field.Text, out int value) && value >= min && value <= max)
            return value;
        string range = max == int.MaxValue ? $"целое число от {min}" : $"целое число от {min} до {max}";
        throw InvalidSetting(field, $"{label} · укажите {range}.");
    }

    void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveSettingsForm();
            SetSettingsFeedback("Настройки сохранены.", "SuccessText");
        }
        catch (Exception ex)
        {
            if (!App.HandleRenderFailure(ex))
                SetSettingsFeedback(ex.Message, "ErrorText");
        }
    }

    void SaveSettingsForm()
    {
        var overview = new OverviewSettings
        {
            Automatic = OverviewAutomatic.IsChecked == true,
            Hours = ReadSetting(OverviewHours, "Интервал обзора WSUS", 1, 168),
            ShowDisabled = overviewSettings.ShowDisabled
        };
        int reportHours = ReadSetting(ReportAgeBox, "Порог устаревания отчёта", 1, 720);

        string host = WsusHost.Text.Trim();
        if ((host.Length == 0 && activeWsus.Host.Length > 0) || !ValidWsusHost(host))
            throw InvalidSetting(WsusHost, "Укажите доменное имя сервера WSUS без протокола и порта.");
        var wsus = new WsusSettings
        {
            Host = host,
            Port = ReadSetting(WsusPort, "Порт WSUS API", 1, 65535),
            Ssl = WsusSsl.IsChecked == true
        };
        var reboot = new PostRebootSettings
        {
            ProbeSeconds = ReadSetting(RebootProbeSeconds, "Интервал опроса после перезагрузки", 30, 600),
            SettleSeconds = ReadSetting(RebootSettleSeconds, "Ожидание готовности служб", 0, 1800),
            Scan = PostRebootScan.IsChecked == true
        };
        int linkMinutes = ReadSetting(LinkInterval31, "Интервал проверки связи", 1, 1440);
        int eventDays = ReadSetting(EventDays31, "Срок хранения событий", 1, 365);
        int parallel = ReadSetting(LimitBox, "Параллельность", 0);
        int searchMinutes = ReadSetting(SearchMinutes37, "Срок поиска WSUS", 1, 120);
        int stallMinutes = ReadSetting(StallMinutesBox, "Порог ожидания без прогресса", 1, 120);
        int diagnosticMinutes = ReadSetting(DiagnosticMinutes, "Глубина журналов диагностики", 0, 1440);
        var download = new DownloadSettings
        {
            AutomaticRecovery = AutomaticDownloadRecovery.IsChecked == true,
            Foreground611 = Foreground611.IsChecked == true,
            LowerDuplicate611 = LowerDuplicate611.IsChecked == true,
            RepairServices610 = RepairServices610.IsChecked == true,
            NoMovementMinutes = ReadSetting(DownloadWaitBox, "Время без движения BITS", 5, 180)
        };
        bool repairReports = AutomaticReportRepair.IsChecked == true;
        int theme = ThemeBox.SelectedIndex;
        if (theme < 0 || theme >= ThemeBox.Items.Count)
            throw InvalidSetting(ThemeBox, "Выберите тему оформления.");
        int recent = ReadSetting(RecentLimitBox, "Количество последних компьютеров", 5, 200);
        bool autoScroll = AutoScrollSetting.IsChecked == true;
        var retention = new RetentionSettings
        {
            CopiedDays = ReadSetting(CopiedDays, "Срок хранения полученных журналов", 1, 365),
            UncopiedDays = ReadSetting(UncopiedDays, "Срок хранения неполученных результатов", 1, 365)
        };
        if (retention.UncopiedDays < retention.CopiedDays)
            throw InvalidSetting(UncopiedDays, "Срок хранения неполученных результатов должен быть не меньше срока хранения полученных журналов.");

        var changes = new List<(string Path, byte[]? Before, byte[] After)>();
        void Stage<T>(string file, T value, T fallback)
        {
            byte[] after = JsonSerializer.SerializeToUtf8Bytes(value, Store.Options);
            byte[] current = JsonSerializer.SerializeToUtf8Bytes(Store.Read(file, fallback), Store.Options);
            if (current.AsSpan().SequenceEqual(after))
                return;
            string path = Path.Combine(Store.Root, file);
            changes.Add((path, File.Exists(path) ? File.ReadAllBytes(path) : null, after));
        }

        bool disableRecovery = AutomaticReportRecoveryEnabled && !repairReports;
        lock (Store.DataLock57)
        {
            Stage("overview-settings.json", overview, new OverviewSettings());
            Stage("report-age-hours.json", reportHours, 24);
            Stage("wsus-settings.json", wsus, new WsusSettings());
            Stage("post-reboot-settings.json", reboot, new PostRebootSettings());
            Stage("link-interval31.json", linkMinutes, 15);
            Stage("event-days31.json", eventDays, 30);
            Stage("link-automatic31.json", LinkAutomatic31.IsChecked == true, true);
            Stage("parallel-limit.json", parallel, 0);
            Stage("search-minutes37.json", searchMinutes, 20);
            Stage("stall-minutes.json", stallMinutes, 10);
            Stage("diagnostic-settings.json", diagnosticMinutes, 15);
            Stage("download-settings.json", download, new DownloadSettings());
            Stage("automatic-report-recovery-enabled.json", repairReports, true);
            Stage("theme.json", theme, 0);
            Stage("recent-limit.json", recent, 20);
            Stage("journal-autoscroll.json", autoScroll, false);
            Stage("retention.json", retention, new RetentionSettings());

            int written = 0;
            try
            {
                foreach (var change in changes)
                {
                    DataBackup57.DurableReplace(change.Path, change.After);
                    written++;
                }
            }
            catch
            {
                for (int i = written - 1; i >= 0; i--)
                {
                    var change = changes[i];
                    if (change.Before == null)
                        File.Delete(change.Path);
                    else
                        DataBackup57.DurableReplace(change.Path, change.Before);
                }
                throw;
            }
        }

        bool overviewChanged = overview.Automatic != overviewSettings.Automatic || overview.Hours != overviewSettings.Hours;
        bool wsusChanged = wsus.Host != activeWsus.Host || wsus.Port != activeWsus.Port || wsus.Ssl != activeWsus.Ssl;
        downloadSettings231 = download;
        overviewSettings = overview;
        activeWsus = wsus;
        ReportPresentation35.ApplyFreshHours(reportHours);
        postReboot = reboot;
        recentLimit = recent;
        limit = parallel;
        OutputBox.AutoScroll = WsusOutput.AutoScroll = autoScroll;
        if (theme != Theme.Current)
            Theme.Apply(theme, false);

        if (wsusChanged)
        {
            overviewCancel?.Cancel();
            overviewPaused = false;
            source242++;
            liveReports.Clear();serverReports.Clear();reportCache.Clear();reportSeverity.Clear();reportRetries234.Clear();
            manualReportFeedback201.Clear();overviewErrors.Clear();wsusFailureDetails.Clear();
            overviewPending45.Clear();overviewAttempts45.Clear();overviewDue45.Clear();
            overviewRun61=new();serverSnapshot58=new();
            Store.Write("overview-run61.json",overviewRun61);
            nextOverview=DateTimeOffset.UtcNow.AddSeconds(3);
            Store.Write("overview-next43.json",nextOverview);
            PersistReportCache58();RefreshOutcomes();ShowCurrent();
            UpdateWsusHeader();
        }
        if (overviewChanged || wsusChanged)
        {
            if (overview.Automatic)
            {
                overviewPaused = false;
                if (overviewChanged && DateTimeOffset.TryParse(overviewRun61.Ended, out var ended))
                {
                    nextOverview = ended.AddHours(overview.Hours);
                    RequestOverviewSoon();
                    Store.Write("overview-next43.json", nextOverview);
                }
                else
                    RequestOverviewSoon();
            }
            else
                overviewCancel?.Cancel();
            RenderOverview61();
        }
        if (disableRecovery)
            CancelUnsentReportRecoveries();

        RefreshOutcomes();
        RefreshRecent();
        RefreshActivity();
    }
}
