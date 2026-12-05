using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

internal static class BackgroundActions
{
    public static void Verify(Window window, Action<bool, string> check)
    {
        const BindingFlags members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = window.GetType();
        var tabs = (TabControl)window.FindName("MainTabs");
        tabs.SelectedItem = window.FindName("WsusTab");
        window.Width = 1000;
        window.Height = 640;
        var grid = (DataGrid)window.FindName("ComputerGrid");
        if (grid.SelectedItem is null) grid.SelectedIndex = 0;
        var row = grid.SelectedItem;
        var host = (string)row!.GetType().GetProperty("Host")!.GetValue(row)!;
        var downloads = (IDictionary)type.GetField("backgroundUpdates", members)!.GetValue(window)!;
        var activityType = downloads.GetType().GetGenericArguments()[1];
        var activity = Activator.CreateInstance(activityType)!;
        var transfers = (IList)activityType.GetProperty("Downloads")!.GetValue(activity)!;
        var transferType = transfers.GetType().GetGenericArguments()[0];
        var timestamp = activityType.GetProperty("CollectedUtc")!;
        timestamp.SetValue(activity, DateTimeOffset.UtcNow.ToString("o"));
        for (int i = 0; i < 8; i++)
        {
            var transfer = Activator.CreateInstance(transferType)!;
            transferType.GetProperty("Id")!.SetValue(transfer, Guid.NewGuid().ToString());
            transferType.GetProperty("State")!.SetValue(transfer, "Transferring");
            transferType.GetProperty("LocalName")!.SetValue(transfer, @"C:\Windows\SoftwareDistribution\Download\" + new string('a', 100) + i + ".cab");
            transfers.Add(transfer);
        }
        downloads[host] = activity;
        ((Expander)window.FindName("BackgroundGroup")).IsExpanded = true;
        var details = (TextBox)window.FindName("BackgroundDetails");
        var speed = (Button)window.FindName("DownloadPriorityButton");

        void Refresh()
        {
            type.GetMethod("UpdateWsusStage", members)!.Invoke(window, null);
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        }

        Refresh();
        var owner = (DependencyObject?)window.InputHitTest(speed.TranslatePoint(new Point(speed.ActualWidth / 2, speed.ActualHeight - 4), window));
        check(speed.IsVisible && speed.ActualHeight > 8 && owner is not null &&
              (ReferenceEquals(owner, speed) || speed.IsAncestorOf(owner)), "the speed button is fully hit-testable at 1000×640 with eight long paths");
        check(details.ExtentHeight > details.ViewportHeight && details.ViewportHeight > 0,
            "long transfer details scroll below the controls");
        var jobs = ((IList)type.GetProperty("History")!.GetValue(window)!).Count;
        var dialogOpened = false;
        window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            var dialog = Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w.Title == "Скорость загрузки");
            if (dialog is not null)
            {
                dialogOpened = true;
                dialog.Close();
            }
        }));
        speed.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check(dialogOpened && ((IList)type.GetProperty("History")!.GetValue(window)!).Count == jobs,
            "the speed button opens the action dialog and dismissing it sends no job");

        details.Focus();
        details.Select(0, Math.Min(30, details.Text.Length));
        string selected = details.SelectedText;
        Refresh();
        ApplicationCommands.Copy.Execute(null, details);
        check(selected.Length > 0 && details.SelectedText == selected && Clipboard.GetText() == selected,
            "an unchanged snapshot preserves selection and the clipboard receives the selected details");
        timestamp.SetValue(activity, DateTimeOffset.UtcNow.AddMinutes(-3).ToString("o"));
        Refresh();
        check(!speed.IsVisible && details.Text.Contains(".cab", StringComparison.Ordinal),
            "an expired snapshot hides the speed action but retains the detailed reading");
        downloads.Remove(host);
        Refresh();
    }
}
