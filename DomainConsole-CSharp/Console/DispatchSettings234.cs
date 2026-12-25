using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DomainConsole.Shared;

namespace DomainConsole;

// The same values drive dispatch, on-demand reads and the snapshot sent to new agents.
internal static class Limits234 {
 internal const string FileName="dispatch-234.json";
 internal record Field(string Group,string Key,string Caption,int Initial,int Min=0,int Max=10000);
 internal static readonly Field[] Fields=[
  new("Подключения","total","Общий лимит обычных подключений",0),
  new("Подключения","background","Фоновые подключения",10),
  new("Подключения","endpoint","Независимые фоновые подключения к ПК",1,1),
  new("Подключения","manual","Ручные подключения",4),
  new("Подключения","control","Управление",2),
  new("Подключения","stop","Остановка",4),
  new("Подключения","prepare","Подготовка ручных заданий",10),
  new("Подключения","results","Опрос заданий",10),
  new("Подключения","manualResults","Ответы ручных команд",4),
  new("Подключения","reports","Чтение отчётов WSUS",5),
  new("Подключения","group","Групповые операции с ПК",5),
  new("Автоматика","steps","Шаги сценариев",10),
  new("Автоматика","search","Поиск Windows Update",5),
  new("Автоматика","download","Запуск скачиваний",5),
  new("Автоматика","install","Запуск установок",5),
  new("Автоматика","bits","Наблюдение BITS",10),
  new("Автоматика","review","Проверка отставших установок",10),
  new("Автоматика","plans","Планы обслуживания",10),
  new("Автоматика","links","Проверки связи",10),
  new("Автоматика","boots","Проверки перезагрузки",10),
  new("Автоматика","repairReports","Восстановление отчётов",5),
  new("Автоматика","batch","ПК в одном запросе WSUS",10,1),
  new("Таймауты · секунды","connect","Проверка связи",30,1),
  new("Таймауты · секунды","wsusRead","Чтение отчёта WSUS",30,1),
  new("Таймауты · секунды","bitsRead","Управление BITS",65,1),
  new("Повторы и сроки","policy","Актуальность политики, мин",30,1),
  new("Повторы и сроки","handoff","Контроль установки после BITS, мин",2),
  new("Повторы и сроки","suspended","Проверка паузы BITS, мин",5),
  new("Таймауты · секунды","read","Чтение результата",20,1),
  new("Таймауты · секунды","probe","Один запрос сборщика",30,1),
  new("Таймауты · секунды","snapshot","Получение снимка",90,1),
  new("Таймауты · секунды","activity","Порог медленного чтения активности",18,1),
  new("Таймауты · секунды","send","Передача задания",90,1),
  new("Таймауты · секунды","command","Служебное выполнение",120,1),
  new("Таймауты · секунды","controlTime","Чтение заданий",45,1),
  new("Таймауты · секунды","stopGrace","Штатная остановка до проверки процесса",120,1),
  new("Повторы и сроки","exitWatch","Наблюдение за выходом исполнителя, мин",30,1),
  new("Интервалы · секунды","linkRetry","После ошибки связи",60),
  new("Интервалы · секунды","activePoll","Текущая команда",5,1),
  new("Интервалы · секунды","latePoll","Результат и перезагрузка",120,1),
  new("Повторы и сроки","reportEpisode","Повтор восстановления отчётности, ч",24),
  new("Повторы и сроки","wuaRetries","Повторов поиска при 0x80244010",5,0,20),
  new("Интервалы · секунды","wuaFirst","Первый повтор поиска WUA",60,1),
  new("Интервалы · секунды","wuaSecond","Второй повтор поиска WUA",120,1),
  new("Интервалы · секунды","wuaLater","Последующие повторы поиска WUA",300,1),
  new("Таймауты · секунды","stopTime","Подтверждение остановки",30,1),
  new("Таймауты · секунды","admission","Допуск агента",300,1),
  new("Таймауты · секунды","installer","Ожидание установщика Windows",300,1),
  new("Таймауты · секунды","abort","Подтверждение отмены поиска",45,1),
  new("Таймауты · секунды","recheck","Повтор проверки отмены",30,1),
  new("Интервалы · секунды","busy","Повтор занятого подключения",10),
  new("Интервалы · секунды","manualWait","Ожидание занятого ручного канала",30),
  new("Интервалы · секунды","cache","Повторное использование снимка",45,0,90),
  new("Интервалы · секунды","owner","Срок сведений о владельце",90,1),
  new("Интервалы · секунды","poll","Опрос задания",10,1),
  new("Интервалы · секунды","installerPoll","Повтор при занятом установщике",30,1),
  new("Повторы и сроки","reportHours","Восстановление отчётности, ч",2,1),
  new("Повторы и сроки","reportWatch","Дополнительное наблюдение за отчётом, ч",24,1),
  new("Интервалы · секунды","retry","Повтор шага сценария",60),
  new("Интервалы · секунды","reviewTime","Проверка ожидающей установки",300),
  new("Интервалы · секунды","planTime","Обслуживание",60),
  new("Интервалы · секунды","reportPoll","Перепроверка отчёта",30,1),
  new("Повторы и сроки","queued","Срок отправки из очереди, мин",5),
  new("Повторы и сроки","report","Ожидание отчёта, мин",10,1),
  new("Повторы и сроки","reportRetry","Повтор ошибок обзора, мин",5),
  new("Повторы и сроки","reportAttempts","Повторов ошибок обзора",3),
  new("Повторы и сроки","scope","Актуальность назначения, мин",45,1),
  new("Повторы и сроки","scopeSearch","Актуальность проверки WSUS, мин",40,1),
  new("Повторы и сроки","cycles","Циклов установки",3),
  new("Повторы и сроки","planHours","План обслуживания, ч",48,1),
  new("Повторы и сроки","observe","Наблюдение за заданием, ч",48,1),
  new("Повторы и сроки","bootHours","Возврат после перезагрузки, ч",48,1),
  new("Повторы и сроки","ready","Готовность служб, мин",10,1),
  new("Повторы и сроки","recovery","Восстановление сценария, ч",72,1),
  new("Повторы и сроки","stopPause","Возврат после остановки, мин",15,1),
  new("Повторы и сроки","series1","Пауза после первой серии, ч",6,1),
  new("Повторы и сроки","series2","Пауза после повторной серии, ч",12,1),
  new("Повторы и сроки","series3","Пауза после следующих серий, ч",24,1),
  new("Повторы и сроки","noProgress060","Повторов без продвижения",3,1,20),
  new("Повторы и сроки","first","Первый повтор, мин",5,1),
  new("Повторы и сроки","second","Второй повтор, мин от сбоя",15,1),
  new("Повторы и сроки","third","Третий повтор, мин от сбоя",30,1),
  new("Повторы и сроки","hourly","Затем в первые сутки, мин",60,1),
  new("Повторы и сроки","late","После суток, мин",180,1),
  new("Повторы и сроки","spread","Разброс повторов, с",60),
  new("Сборщик","failures","Сбоев до восстановления",3,1),
  new("Сборщик","repairs","Попыток автовосстановления",1),
  new("Сборщик","repairTime","Срок восстановления, с",105,1),
  new("Подключения","linkFirst","Уточнение связи, с",30,1),
  new("Подключения","linkHour","После часа без связи, мин",30,1),
  new("Подключения","linkLong","После восьми часов, мин",60,1),
  new("Сборщик","back1","После первого сбоя, с",120),
  new("Сборщик","back2","После второго сбоя, с",300),
  new("Сборщик","back3","Следующие повторы, с",900),
  new("Передачи BITS","sample","Интервал замеров, с",60,1),
  new("Передачи BITS","gap","Интервал до перепроверки, с",90,1),
  new("Передачи BITS","samples","Замеров для автоматики",3,2),
  new("Передачи BITS","effect","Проверка эффекта, мин",3,1),
  new("Передачи BITS","transfer","Наблюдение за передачей, ч",12,1),
  new("Передачи BITS","native","Ожидание пакета WUA, мин",25,1)
 ];
 static readonly Dictionary<string,Field> Catalog=Fields.ToDictionary(f=>f.Key);
 static volatile Dictionary<string,int> values=Store.Read(FileName,new Dictionary<string,int>());
 internal static int Get(string key){
  var field=Catalog[key];
  return Math.Clamp(values.GetValueOrDefault(key,field.Initial),field.Min,field.Max);
 }
 internal static bool Free(string key,int active)=>Get(key)==0||active<Get(key);
 internal static int Batch(string key,int available)=>Get(key)==0?available:Math.Min(available,Get(key));
 internal static int Back(int failures)=>Get(failures<=1?"back1":failures==2?"back2":"back3");
 internal static TimeSpan Seconds(string key)=>TimeSpan.FromSeconds(Get(key));
 internal static TimeSpan Hours(string key)=>TimeSpan.FromHours(Get(key));
 internal static TimeSpan Minutes(string key)=>TimeSpan.FromMinutes(Get(key));
 internal static void Apply(Dictionary<string,int> next){values=next;Capacity234.Changed();}
}

// FIFO admission. Reducing a limit only affects future admissions.
internal sealed class Capacity234(string key) {
 static readonly object sync=new();
 static readonly Dictionary<string,Capacity234> pools=new();
 readonly LinkedList<TaskCompletionSource> pending=new();
 int active;
 internal static Capacity234 For(string name){lock(sync)return pools.TryGetValue(name,out var pool)?pool:pools[name]=new(name);}
 internal static void Changed(){lock(sync)foreach(var pool in pools.Values)pool.Drain();}
 internal static string Usage(string name){lock(sync)return pools.TryGetValue(name,out var p)?$"{p.active} · ждут {p.pending.Count}":"";}
 void Drain(){
  while(pending.First is {} node&&Limits234.Free(key,active)){
   pending.RemoveFirst();
   if(node.Value.TrySetResult())active++;
  }
 }
 internal bool TryEnter(){lock(sync){if(pending.Count!=0||!Limits234.Free(key,active))return false;active++;return true;}}
 public async Task WaitAsync(CancellationToken token=default){
  token.ThrowIfCancellationRequested();
  LinkedListNode<TaskCompletionSource> node;
  lock(sync){
   if(pending.Count==0&&Limits234.Free(key,active)){active++;return;}
   node=pending.AddLast(new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
  }
  using var registration=token.Register(()=>{lock(sync){if(node.List!=null){pending.Remove(node);node.Value.TrySetCanceled(token);Drain();}}});
  await node.Value.Task.ConfigureAwait(false);
 }
 public void Release(){lock(sync){if(active==0)throw new InvalidOperationException(key);active--;Drain();}}
}
public partial class MainWindow {
 void DispatchSettings234_Click(object sender,RoutedEventArgs e){
  ShowSettings234();
 }
 void ShowSettings234(Action<Window,Dictionary<string,TextBox>>? inspect=null){
  var dialog=new Window{Owner=this,Title="Очереди и ожидания",Width=680,Height=690,MinWidth=500,MinHeight=360,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(BackgroundProperty,"PanelSurface");
  dialog.SetResourceReference(ForegroundProperty,"TextPrimary");
  var root=new DockPanel{Margin=new(14)};
  dialog.Content=root;
  var header=new TextBlock{Text="Лимиты действуют на операции консоли. Ноль в параллельности снимает лимит, в числе попыток отключает повторы, в интервалах убирает паузу. Справа показано текущее использование. Изменения действуют на новые запросы.",TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,10)};
  DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var body=new StackPanel();
  root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var inputs=new Dictionary<string,TextBox>();var counts=new Dictionary<string,TextBlock>();
  foreach(var group in Limits234.Fields.GroupBy(x=>x.Group)){
   var fields=new StackPanel{Margin=new(6)};
   body.Children.Add(new Expander{Header=group.Key,Content=fields,IsExpanded=group.Key=="Подключения",Margin=new(0,5,0,4)});
   foreach(var f in group){
    var line=new DockPanel{Margin=new(2)};
    var box=new TextBox{Width=82,VerticalContentAlignment=VerticalAlignment.Center,Text=Limits234.Get(f.Key).ToString(),ToolTip=$"{f.Min}–{f.Max} · исходное {f.Initial}",MinHeight=29};
    inputs.Add(f.Key,box);
    var count=new TextBlock{Width=121,VerticalAlignment=VerticalAlignment.Center,Margin=new(10,0,0,0)};
    counts.Add(f.Key,count);DockPanel.SetDock(count,Dock.Right);line.Children.Add(count);
    DockPanel.SetDock(box,Dock.Right);line.Children.Add(box);
    line.Children.Add(new Label{Target=box,Content=new TextBlock{Text=f.Caption+(f.Min!=0?"":f.Key=="cycles"||f.Key=="queued"||f.Group is "Подключения" or "Автоматика"?" · 0 без лимита":f.Key is "repairs" or "reportAttempts" or "wuaRetries"?" · 0 выключает":" · 0 без паузы"),TextWrapping=TextWrapping.Wrap}});
    fields.Children.Add(line);
   }
  }
  void Update(){foreach(var item in counts)item.Value.Text=Usage234(item.Key);}
  var refresh=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  refresh.Tick+=(_,_)=>Update();dialog.Closed+=(_,_)=>refresh.Stop();Update();refresh.Start();
  Button Add(string name){var b=new Button{Content=name,Margin=new(4,10,0,0),Padding=new(12,5,12,5)};actions.Children.Add(b);return b;}
  Add("По умолчанию").Click+=(_,_)=>{foreach(var f in Limits234.Fields)inputs[f.Key].Text=f.Initial.ToString();};
  Add("Отмена").IsCancel=true;
  Add("Сохранить").Click+=(_,_)=>{
   var next=new Dictionary<string,int>();
   foreach(var f in Limits234.Fields){
    if(!int.TryParse(inputs[f.Key].Text,out int value)||value<f.Min||value>f.Max){
     MessageBox.Show(dialog,$"{f.Caption} · допустимо от {f.Min} до {f.Max}");return;
    }
    next.Add(f.Key,value);
   }
   if(next["series1"]>next["series2"]||next["series2"]>next["series3"]){MessageBox.Show(dialog,"Паузы между сериями должны идти по возрастанию или совпадать.");return;}
   if(next["first"]>=next["second"]||next["second"]>=next["third"]){MessageBox.Show(dialog,"Укажите первые три срока в возрастающем порядке.");return;}
   try{Store.Write(Limits234.FileName,next);Limits234.Apply(next);dialog.DialogResult=true;ResourceReleased234();}
   catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
  };
  if(inspect!=null)dialog.ContentRendered+=(_,_)=>inspect(dialog,inputs);
  dialog.ShowDialog();
 }
}
