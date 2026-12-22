using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Vault {
 static bool daily;
 static string schedule {get{return Path.Combine(prefs,"daily");}}
 static bool Due(){
   if(!daily || !File.Exists(schedule) || !Plain(schedule))return false;
   return File.ReadAllText(schedule)!=DateTime.Today.ToString("yyyy-MM-dd");
 }
 static int AutoReview(){
   if(!Due())return 0;
   int moved=0;
   foreach(var x in Scan(0,"").Where(x=>x.kind==0||x.kind==1)){
     try{Change(x,0);Log("Scheduled move",x);moved++;}catch{Log("Skipped",x);}
   }
   File.WriteAllText(schedule,DateTime.Today.ToString("yyyy-MM-dd"));
   return moved;
 }
 static long Measure(string root,out DateTime last,out bool incomplete){
   long n=0;last=Directory.GetLastWriteTime(root);incomplete=false;
   var queue=new Stack<string>();queue.Push(root);
   while(queue.Count>0&&!stop.IsCancellationRequested){
     var d=queue.Pop();
     try{
       if(Excluded(d)||!Plain(d)){incomplete=true;continue;}
       foreach(var entry in new DirectoryInfo(d).EnumerateFileSystemInfos()){
         if(stop.IsCancellationRequested)return n;if(Excluded(entry.FullName)||(entry.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.System))!=0){incomplete=true;continue;}
         if(entry is DirectoryInfo){queue.Push(entry.FullName);continue;}
         var f=(FileInfo)entry;n+=f.Length;if(f.LastWriteTime>last)last=f.LastWriteTime;
       }
     }catch{skipped++;incomplete=true;}
   }
   return n;
 }
 static Item Project(string p,string n){
   DateTime last;bool incomplete;
   long bytes=Measure(p,out last,out incomplete);
   var parent=Path.GetDirectoryName(p);
   var manifest=new[]{"package-lock.json","pnpm-lock.yaml","yarn.lock","requirements.txt","poetry.lock","uv.lock","Cargo.lock","package.json","pyproject.toml"}.FirstOrDefault(f=>File.Exists(Path.Combine(parent,f)));
   return new Item{Category=n,kind=3,Location=p,Modified=last.ToString("yyyy-MM-dd"),Size=Size(bytes)+(incomplete?" +":""),bytes=bytes,Notes=manifest==null?"No recognized dependency manifest nearby":"Nearby file: "+manifest};
 }
 static void Dashboard(Window w,DataGrid table){
   var gauge=(System.Windows.Controls.Primitives.UniformGrid)w.FindName("gauge");
   var percent=(TextBlock)w.FindName("percent");
   var meter=(ProgressBar)w.FindName("usage");
   Action paint=()=>{
     gauge.Children.Clear();
     percent.Text=Math.Round(meter.Value)+"%";
     for(int i=0;i<48;i++){
       var tick=new Border{CornerRadius=new CornerRadius(1.4),Margin=new Thickness(0,0,2,0)};
       if(i<meter.Value*.48)tick.Background=new SolidColorBrush(Color.FromRgb(12,(byte)(184+i),(byte)(250-i)));
       else tick.SetResourceReference(Border.BackgroundProperty,"Line");
       gauge.Children.Add(tick);
     }
   };
   meter.ValueChanged+=delegate{paint();};paint();
   var drive=(ComboBox)w.FindName("drive");
   foreach(var d in DriveInfo.GetDrives())try{if(d.IsReady && (d.DriveType==DriveType.Fixed||d.DriveType==DriveType.Removable))drive.Items.Add(d.Name);}catch{}
   drive.SelectionChanged+=delegate{
     try{var d=new DriveInfo((string)drive.SelectedItem);
       ((TextBlock)w.FindName("capacity")).Text=Size(d.AvailableFreeSpace)+" free of "+Size(d.TotalSize);
       var bar=(ProgressBar)w.FindName("usage");bar.Value=100.0*(1-(double)d.TotalFreeSpace/d.TotalSize);
     }catch{((TextBlock)w.FindName("capacity")).Text="Drive unavailable";meter.Value=0;percent.Text="—";}
   };
   drive.SelectedItem=Path.GetPathRoot(local);
   table.SelectionChanged+=delegate{
     var list=table.SelectedItems.Cast<Item>().ToList();
     ((TextBlock)w.FindName("selection")).Text=list.Count==0?"No files selected":list.Count+" selected • "+Size(list.Sum(x=>x.bytes));
   };
 }
 static void Transition(TextBlock t,long value){
   if(!motion){t.Text=Size(value);return;}
   var transform=new TranslateTransform();t.RenderTransform=transform;
   transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(12,0,TimeSpan.FromSeconds(.38)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
   var clock=System.Diagnostics.Stopwatch.StartNew();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(24)};
   t.Tag=timer;timer.Tick+=delegate{
     if(t.Tag!=timer){timer.Stop();return;}
     double f=Math.Min(1,clock.Elapsed.TotalSeconds/.23);
     t.Text=Size((long)(value*(1-Math.Pow(1-f,3))));if(f>=1)timer.Stop();
   };timer.Start();
 }
 static void MoreTests(){
   string logs=Path.Combine(local,roots[0]);Directory.CreateDirectory(logs);
   string log=Path.Combine(logs,"2025-01-01T00_00_00_000Z-debug-0.log");
   File.WriteAllText(log,"log");File.SetCreationTimeUtc(log,DateTime.UtcNow.AddDays(-50));File.SetLastWriteTimeUtc(log,DateTime.UtcNow.AddDays(-50));
   string keep=Path.Combine(local,@"Temp\oldkeep.tmp");File.WriteAllText(keep,"keep");File.SetCreationTimeUtc(keep,DateTime.UtcNow.AddDays(-50));File.SetLastWriteTimeUtc(keep,DateTime.UtcNow.AddDays(-50));
   Directory.CreateDirectory(prefs);File.WriteAllText(schedule,"");daily=true;
   if(AutoReview()!=1||Due()||File.Exists(log)||!File.Exists(keep))throw new Exception("Scheduled scope");
   Change(Scan(2,"").Single(),1);daily=false;
   var project=Path.Combine(local,"Project");var deps=Path.Combine(project,"node_modules");Directory.CreateDirectory(deps);
   File.WriteAllText(Path.Combine(project,"package-lock.json"),"{}");File.WriteAllBytes(Path.Combine(deps,"file"),new byte[2048]);
   var result=Scan(1,project).Single();if(result.bytes!=2048||!result.Notes.Contains("package-lock"))throw new Exception("Project sizing");
   try{Change(result,0);throw new Exception("Project modified");}catch(IOException){}
 }
}
