using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using DomainConsole.Agent;
using DomainConsole.Shared;

public sealed class FixtureCollection<T>
{
    public FixtureCollection(params T[] items) { Items = items; }
    readonly T[] Items;
    public int Count { get { return Items.Length; } }
    public T Item(int index) { return Items[index]; }
}

public sealed class FixtureContent
{
    public string DownloadUrl { get; set; }
}

public sealed class FixtureUpdate
{
    public FixtureCollection<FixtureContent> DownloadContents { get; set; }
    public FixtureCollection<FixtureUpdate> BundledUpdates { get; set; }
    public Identity54Fixture Identity { get; set; }
    public string Title { get; set; }
    public bool IsDownloaded { get; set; }
    public bool IsInstalled { get; set; }
}

public sealed class FixtureSearchResult
{
    public int ResultCode { get { return 2; } }
    public FixtureCollection<FixtureUpdate> Updates { get; set; }
}

public sealed class FixtureSearcher
{
    public int ServerSelection { get; set; }
    public bool Online { get; set; }
    public string Criteria { get; private set; }
    public FixtureUpdate Result { get; set; }

    public FakeSearchJob BeginSearch(string criteria, object callback, object context)
    {
        Criteria = criteria;
        return new FakeSearchJob();
    }

    public FixtureSearchResult EndSearch(object operation)
    {
        return new FixtureSearchResult { Updates = new FixtureCollection<FixtureUpdate>(Result) };
    }
}

public sealed class FixtureSession
{
    public readonly FixtureSearcher Search = new FixtureSearcher();
    public FixtureSession CreateUpdateInstaller() { return this; }
    public bool IsBusy { get { return false; } }
    public FixtureSearcher CreateUpdateSearcher() { return Search; }
}

public static class BundleObservation
{
    const string ChildA = "http://wsus.fixture.invalid/Content/part-a.cab";
    const string ChildB = "http://wsus.fixture.invalid/Content/part-b.cab";
    const string Source = "http://wsus.fixture.invalid:8530";
    static readonly Type Agent = typeof(ExistingUpdateTransfer).Assembly.GetType("DomainConsole.Agent.Program", true);
    const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

    public static void Main(string[] args)
    {
        RunObservation(args[0], false);
        RunObservation(args[0], true);
    }

    static void Check(bool success, string record)
    {
        if (!success) throw new InvalidOperationException(record);
        Console.WriteLine(record);
    }

    static void RunObservation(string evidenceRoot, bool cancel)
    {
        var folder = Path.Combine(evidenceRoot, cancel ? "cancelled" : "completed");
        Directory.CreateDirectory(folder);
        var state = new RemoteState { Status = "Running", ManagedSource54 = true };
        var id = new Identity54Fixture { UpdateID = Guid.NewGuid().ToString("D") };
        var bundle = new FixtureUpdate
        {
            Identity = id,
            Title = "Bundled update fixture",
            DownloadContents = new FixtureCollection<FixtureContent>(),
            BundledUpdates = new FixtureCollection<FixtureUpdate>(Component(ChildA), Component(ChildB))
        };
        var session = new FixtureSession();
        session.Search.Result = bundle;
        var firstJob = Guid.NewGuid().ToString("D");
        var competingJob = Guid.NewGuid().ToString("D");
        int samples = 0;
        Func<ExistingUpdateTransfer[]> readTransfers = delegate
        {
            switch (++samples)
            {
                case 1:
                    return new[] { Transfer(firstJob, 20, ChildA, ChildB) };
                case 2:
                    Check(state.Stage.Contains("Скачивает") && state.Progress == null && state.ManagedBits187 == null,
                        "One transfer carrying two bundle components is observed with no file percentage or automatic action.");
                    if (cancel)
                    {
                        File.WriteAllText(Path.Combine(folder, "cancel.flag"), "Stop observing");
                        return new[] { Transfer(firstJob, 20, ChildA, ChildB) };
                    }
                    return new[] { Transfer(firstJob, 30, ChildA), Transfer(competingJob, 40, ChildB) };
                case 3:
                    Check(state.Progress == null && state.ManagedBits187 == null,
                        "Two competing transfers for bundle components are not counted together.");
                    return new[] { Transfer(firstJob, 50, ChildA) };
                case 4:
                    Check(state.Progress == 50 && state.ManagedBits187.Id == firstJob,
                        "A single transfer reports its own confirmed bytes and GUID.");
                    return null;
                case 5:
                    Check(state.Progress == 50 && state.ManagedBits187.Id == firstJob && state.Stage.Contains("уточняем"),
                        "Losing the sample preserves the last confirmed transfer and marks the observation stale.");
                    Thread.Sleep(1100);
                    return new[] { Transfer(firstJob, 51, ChildA) };
                case 6:
                    Check(state.Progress == 51 && state.ManagedBits187.Id == firstJob && state.ManagedBits187.Bytes == 51,
                        "The same GUID reports fresh movement after a small byte increase.");
                    bundle.IsDownloaded = true;
                    return new ExistingUpdateTransfer[0];
                default:
                    throw new InvalidOperationException("Unexpected observation replay");
            }
        };
        SetAgentField("Folder", folder);
        SetAgentField("Job", new RemoteJob { SearchTimeoutMinutes37 = 1 });
        SetAgentField("State", state);
        SetAgentField("fixtureCom54", new Func<string, object>(name => { throw new InvalidOperationException(name); }));
        SetAgentField("fixtureTransfers54", readTransfers);
        var observe = Agent.GetMethod("ObserveExistingUpdate", PrivateStatic);
        var observed = observe.Invoke(null, new object[] { session, bundle, 1, "bundle", Stopwatch.StartNew(), false, true, Source });
        if (cancel)
            Check(observed == null && samples == 2 && session.Search.Criteria == null && state.ManagedBits187 == null,
                "Cancellation ends only the observer before searching, downloading, installing or restarting.");
        else
            Check(ReferenceEquals(observed, bundle) && samples == 6 && session.Search.ServerSelection == 1 &&
                !session.Search.Online && session.Search.Criteria.Contains("UpdateID='" + id.UpdateID + "'") &&
                session.Search.Criteria.Contains("RevisionNumber=3") && state.ManagedBits187 == null,
                "After the existing transfer ends, a cache search verifies the same update revision without a second download.");
    }

    static void SetAgentField(string name, object value)
    {
        Agent.GetField(name, PrivateStatic).SetValue(null, value);
    }

    static FixtureUpdate Component(string url)
    {
        return new FixtureUpdate
        {
            DownloadContents = new FixtureCollection<FixtureContent>(new FixtureContent { DownloadUrl = url }),
            BundledUpdates = new FixtureCollection<FixtureUpdate>()
        };
    }

    static ExistingUpdateTransfer Transfer(string id, long bytes, params string[] urls)
    {
        return new ExistingUpdateTransfer
        {
            Id = id,
            SystemOwned = true,
            State = "Transferring",
            Bytes = bytes,
            Total = 100,
            Files = urls.Length,
            Urls = urls
        };
    }
}
