using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DomainConsole.Agent {
 internal static partial class Program {
  sealed class CommandStopUnconfirmed195(string message,Exception inner=null):Exception(message,inner) { }

  static void WaitForCommand195(CommandProcess command,Task stdout,Task stderr){
   bool escalate=Job!=null&&Job.PlainManualCommand195();
   var clock=Stopwatch.StartNew();
   long? interruptAt=null,forcedAt=null;
   bool signalSent=false;
   while(true){
    bool forceRequested=File.Exists(FilePath("force-stop.flag"));
    bool interruptRequested=forceRequested||File.Exists(FilePath("stop-now.flag"));
    bool exited=command.Process.HasExited;
    if(exited&&stdout.IsCompleted&&stderr.IsCompleted&&(!interruptRequested||!CommandGroupAlive195(command)))break;

    if(interruptRequested){
     if(!forceRequested&&!interruptAt.HasValue){
      interruptAt=clock.ElapsedMilliseconds;
      signalSent=!exited&&command.Interrupt();
      if(signalSent)CommandStopStatus195("InterruptSent","Отправлен Ctrl+C; ожидается завершение команды.");
     }
     bool needsForce=interruptAt.HasValue&&(!signalSent||clock.ElapsedMilliseconds-interruptAt.Value>=5000);
     if(!forcedAt.HasValue&&(forceRequested||(escalate&&needsForce))){
      try{command.Force();}
      catch(Exception ex){throw new CommandStopUnconfirmed195("Остановка группы процессов команды не подтверждена: "+ex.Message,ex);}
      forcedAt=clock.ElapsedMilliseconds;
      CommandStopStatus195("Forced","Останавливаем группу процессов команды и проверяем завершение.");
     }else if(!forcedAt.HasValue&&needsForce&&State.StopStatus!="ForceRequired"){
      CommandStopStatus195("ForceRequired","Команда или её дочерний процесс не завершились после Ctrl+C. Доступно принудительное завершение.");
     }else if(forcedAt.HasValue&&clock.ElapsedMilliseconds-forcedAt.Value>=8000){
      throw new CommandStopUnconfirmed195("Не удалось подтвердить закрытие процессов и выводов команды после остановки.");
     }
    }

    // A descendant may keep the inherited pipes open after the shell exits.
    // Continue checking stop flags until both pipes close.
    if(exited)Thread.Sleep(100);
    else command.Process.WaitForExit(250);
   }
   Task.WaitAll(stdout,stderr);
  }

  static bool CommandGroupAlive195(CommandProcess command){
   try{return command.HasActiveProcesses();}
   catch(Exception ex){throw new CommandStopUnconfirmed195("Не удалось проверить завершение группы процессов команды: "+ex.Message,ex);}
  }

  static void CommandStopStatus195(string status,string message){
   lock(Gate){State.StopStatus=status;State.StopMessage=message;Save();}
  }
 }
}
