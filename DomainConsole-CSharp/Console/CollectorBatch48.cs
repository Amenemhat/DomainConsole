namespace DomainConsole;

// Cancellation stops admission, not an already admitted remote cleanup. The latter
// must finish its bounded stop/ownership verification and report its real outcome.
internal sealed class CollectorBatch48(int? parallelism=null)
{
 public bool StopRequested { get; private set; }
 public int Started { get; private set; }
 public int Finished { get; private set; }
 public void Stop() => StopRequested = true;
 public async Task Run<T>(IReadOnlyList<T> targets, Func<bool> allowed, Func<T,Task> execute)
 {
  int cursor=0;
  async Task Worker(){
   while(cursor<targets.Count&&!StopRequested&&allowed()){
    var target=targets[cursor++];
    Started++;
    try{await execute(target);}
    finally{Finished++;}
   }
  }
  await Task.WhenAll(Enumerable.Range(0,parallelism??Limits234.Batch("group",targets.Count)).Select(_=>Worker()));
 }
}
