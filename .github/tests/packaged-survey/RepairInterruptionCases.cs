using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows;

internal static class RepairInterruptionCases
{
    const string Source = "http://wsus.survey.invalid:8530";
    const string SharedId = "676d8a57-3854-40e8-ab08-03cd5a94ecc5";
    static readonly string[] Machines = ["6daa8f57-4bb3-43ed-a8a4-82804cea4c40", "6b7a29c2-742f-45be-ac6b-588483772f4c"];
    static readonly string[] NewIds = ["d44bb41e-0e91-40f5-9fe5-7f6d2fb981fa", "be26a049-a92d-4c48-bd43-29698b06cedd"];

    static object? Get(object item, string name) => item.GetType().GetProperty(name)!.GetValue(item);
    static void Set(object item, string name, object value) => item.GetType().GetProperty(name)!.SetValue(item, value);

    internal static async Task Exercise<TTarget, TIdentity, TSettings, TReply>(Window window, object[] rows,
        MethodInfo run, int phase, Action<bool, string> check) where TIdentity : new() where TReply : new()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = window.GetType();
        var ledger = (IDictionary)type.GetField("identityRepairs58", flags)!.GetValue(window)!;
        var history = (IList)type.GetProperty("History")!.GetValue(window)!;
        int originalJobs = history.Count;
        var members = rows.Skip(2).Take(2).ToArray();
        var hosts = members.Select(row => (string)Get(row, "Host")!).ToArray();
        var keys = Machines.Select(machine => $"{Source}|{SharedId}|{machine}").ToArray();
        var jobs = Enumerable.Range(1, 2).Select(i => $"2b61d452-ba64-431e-bcee-1da288588f2{i}").ToArray();

        if (phase == 2)
        {
            var now = DateTimeOffset.UtcNow;
            for (int i = 0; i < members.Length; i++)
            {
                var attempt = Activator.CreateInstance(ledger.GetType().GetGenericArguments()[1])!;
                Set(attempt, "Host", hosts[i]); Set(attempt, "Key", keys[i]); Set(attempt, "OldId", SharedId);
                Set(attempt, "JobId", jobs[i]); Set(attempt, "StartedUtc", now.AddMinutes(-1).ToString("o"));
                Set(attempt, "At", now.ToString("o")); Set(attempt, "DeadlineUtc", now.AddMinutes(8).ToString("o"));
                Set(attempt, "Phase", "Передача подтверждена");
                ledger.Add(keys[i], attempt);
            }
        }

        object completed = ledger[keys[0]]!;
        object pending = ledger[keys[1]]!;
        bool IsConfirmed(object attempt) => Equals(Get(attempt, "Phase"), "Подтверждено");
        string Result() => ((IDictionary)Get(type.GetField("survey", flags)!.GetValue(window)!, "Results")!)[hosts[1]]!.ToString()!;
        int serverReads = 0;
        bool reachable = phase != 2;

        Task<TIdentity> Client(TTarget target, CancellationToken _)
        {
            string host = (string)Get(target!, "Host")!;
            int i = Array.IndexOf(hosts, host);
            if (i == 1 && !reachable) throw new IOException("Isolated WinRM connection lost after the old ID was removed");
            var identity = new TIdentity();
            Set(identity!, "Host", host); Set(identity!, "Name", host); Set(identity!, "Machine", Machines[i]);
            Set(identity!, "At", DateTimeOffset.UtcNow.ToString("o")); Set(identity!, "Server", Source);
            Set(identity!, "UseWUServer", 1); Set(identity!, "SusClientId", i == 1 && phase == 2 ? "" : NewIds[i]);
            return Task.FromResult(identity);
        }

        Task<TReply> Server(TSettings _, string id, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            serverReads++;
            int i = Array.IndexOf(NewIds, id);
            if (i == 1 && phase == 3) throw new IOException("Isolated WSUS connection lost after the new ID was read");
            var reply = new TReply();
            Set(reply!, "Id", id); Set(reply!, "Name", hosts[i]);
            Set(reply!, "ReportedUtc", DateTimeOffset.UtcNow.ToString("o"));
            Set(reply!, "Groups", new List<string> { "All Computers" });
            return Task.FromResult(reply);
        }

        Task Verify() => (Task)run.Invoke(window, [members[1], false, false,
            (Func<TTarget, CancellationToken, Task<TIdentity>>)Client,
            (Func<TSettings, string, CancellationToken, Task<TReply>>)Server, true])!;

        if (phase == 2)
        {
            await Verify();
            check(IsConfirmed(completed) && !IsConfirmed(pending) && Result().Contains("Не удалось проверить"),
                "A lost client read leaves the group partly complete and preserves the successful member.");
            reachable = true;
            await Verify();
            check(Result().Contains("некорректен SusClientId") && Equals(Get(pending, "NewId"), "") && serverReads == 1,
                "A client with its old ID removed remains unresolved and does not trigger a server lookup or another reset.");
        }
        else if (phase == 3)
        {
            check(IsConfirmed(completed) && !IsConfirmed(pending) && Equals(Get(pending, "NewId"), ""),
                "A separate process restores the original pending operation after deletion of the old ID.");
            await Verify();
            check(Equals(Get(pending, "NewId"), NewIds[1]) && !IsConfirmed(pending) && serverReads == 1,
                "The new ID is persisted when the WSUS confirmation connection fails.");
        }
        else
        {
            check(IsConfirmed(completed) && !IsConfirmed(pending) && Equals(Get(pending, "NewId"), NewIds[1]),
                "A separate process restores both the confirmed member and the unconfirmed replacement ID.");
            await Verify();
            await Verify();
            check(IsConfirmed(pending) && serverReads == 1,
                "Repeated verification confirms a fresh WSUS report once and leaves both client registrations untouched.");
        }
        check(history.Count == originalJobs && Equals(Get(pending, "JobId"), jobs[1]),
            "The verification states retain the original dispatch and create zero reset jobs.");
    }
}
