using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Markup;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Windows.Interop;
partial class Vault {
 public static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), home=Path.Combine(local,"CleanVaultRecovery");
 public static string[] roots={@"npm-cache\_logs",@"pip\Cache\selfcheck",@"Temp"};
 public static string[] labels={"npm logs","pip version checks","Temporary files","Project review","Large files"};
 public class Item {
 public string Category{get;set;} public string Location{get;set;} public string Size{get;set;} public string Modified{get;set;}
 public string DisplayName{get{return Path.GetFileName(Location);}}
 public string ParentPath{get{return Path.GetDirectoryName(Location);}}
 public string Details{get{return Location+Environment.NewLine+Notes;}}
 public string Glyph{get{return kind==3||Category=="Recovery"?"\uE8B7":kind==0?"\uE9D5":"\uE7C3";}}
 public long ByteCount{get{return bytes;}}
 public string Notes{get;set;} public long bytes,time; public string id,hash; public int kind;
 }
 public static string Size(long n){double v=n;int i=0;while(v>=1024&&i<4){i++;v/=1024;}return v.ToString("0.#")+" "+new[]{"B","KB","MB","GB","TB"}[i];}
 public static bool Plain(string p){
 for(string s=Path.GetFullPath(p);s!=null;s=Path.GetDirectoryName(s))
 if((File.GetAttributes(s)&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Offline))!=0 && s!=Path.GetPathRoot(s))return false;
 return true;}
 public static int Kind(string p){
 for(int i=0;i<3;i++)if(Path.GetDirectoryName(p)==Path.Combine(local,roots[i])&&System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),new[]{@"^\d{4}-\d\d-\d\dT[\d_:-]+Z-debug-\d+\.log$",@"^[a-f0-9]{56}$",@"^[A-Za-z0-9_-]{6,64}\.tmp$"}[i]))return i;
 return -1;}
 static string Digest(string p){using(var f=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.None))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f));}
 public static Item Read(string p,int k){
 var f=new FileInfo(p);if(!Plain(p)||(k<3&&Excluded(p)))return null;
 if(k<3&&(Kind(p)!=k||f.LastWriteTimeUtc>DateTime.UtcNow.AddDays(-30)||f.CreationTimeUtc>DateTime.UtcNow.AddDays(-30)||f.Length>67108864||(f.Attributes&~(FileAttributes.Normal|FileAttributes.Archive|FileAttributes.Temporary))!=0))return null;
 return new Item{Location=p,Category=labels[k],kind=k,bytes=f.Length,time=f.LastWriteTimeUtc.Ticks,Size=Size(f.Length),Modified=f.LastWriteTime.ToString("yyyy-MM-dd"),hash=k<3?Digest(p):null};}
 [ThreadStatic] public static int skipped; [ThreadStatic] static System.Threading.CancellationToken stop;
 public static List<Item> Scan(int mode,string folder){
 skipped=0;var a=new List<Item>();
 if(mode==0)foreach(var r in roots)try{string d=Path.Combine(local,r);if(!Excluded(d)&&Directory.Exists(d)&&Plain(d))foreach(var p in Directory.EnumerateFiles(d))try{if(stop.IsCancellationRequested)return a;int k=Kind(p);if(k>=0){var x=Read(p,k);if(x!=null)a.Add(x);}}catch{skipped++;}}catch{skipped++;}
 if(mode==2&&Directory.Exists(home)&&Plain(home))foreach(var d in Directory.GetDirectories(home))try{
 if(stop.IsCancellationRequested)return a;Guid g;if(!Guid.TryParseExact(Path.GetFileName(d),"N",out g)||!Plain(d)||!Plain(d+@"\info")||!Plain(d+@"\data"))continue;
 var lines=File.ReadAllLines(d+@"\info");var x=Read(d+@"\data",4);x.Location=lines[0];x.hash=lines[1];x.kind=Kind(x.Location);x.Category=x.kind<0?"Unknown":labels[x.kind];x.id=d;a.Add(x);}catch{skipped++;}
 if(mode==3)Inventory(a);if(mode==1){
 var stack=new Stack<string>();stack.Push(folder);
 while(stack.Count>0&&!stop.IsCancellationRequested){var d=stack.Pop();try{if(Excluded(d)||!Plain(d)||d==home||d==prefs)continue;
 foreach(var p in Directory.EnumerateDirectories(d)){if(stop.IsCancellationRequested)return a;if(Excluded(p)||!Plain(p))continue;var n=Path.GetFileName(p);
 if(new[]{"node_modules",".venv","venv","target",".next","dist","build",".vite",".gradle","__pycache__"}.Contains(n)){
 a.Add(Project(p,n));}
 else if(n!=".git")stack.Push(p);}
 foreach(var p in new DirectoryInfo(d).EnumerateFiles()){if(stop.IsCancellationRequested)return a;if(p.Length>=104857600&&!Excluded(p.FullName)){var x=Read(p.FullName,4);if(x!=null)a.Add(x);}}
 }catch{skipped++;}}}
 return a.OrderByDescending(x=>x.bytes).ToList();}
 public static void Change(Item x,int op){
 string p=x.Location;if(x.kind<0||x.kind>=3||Kind(p)!=x.kind||Path.GetFullPath(p)!=p)throw new IOException();
 if(op!=1&&(Excluded(p)||Excluded(home)))throw new IOException();if(op==0){
 var y=Read(p,x.kind);if(y==null||x.time!=y.time||x.hash!=y.hash||x.id!=null)throw new IOException();
 Directory.CreateDirectory(home);if(!Plain(home))throw new IOException();
 var d=home+@"\"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(d);
 File.WriteAllLines(d+@"\info",new[]{p,x.hash});File.Move(p,d+@"\data");}
 else{
 var d=x.id;Guid g;if(Path.GetDirectoryName(d)!=home||!Guid.TryParseExact(Path.GetFileName(d),"N",out g)||!Plain(d+@"\data")||!Plain(d+@"\info")||Digest(d+@"\data")!=x.hash)throw new IOException();
 if(op==1){if(!Plain(Path.GetDirectoryName(p)))throw new IOException();File.Move(d+@"\data",p);}
 else if(op==2)File.Delete(d+@"\data");else throw new IOException();
 File.Delete(d+@"\info");Directory.Delete(d);}
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n);
 [STAThread]public static void Main(string[] args){
 var w=(Window)XamlReader.Parse(new StreamReader(typeof(Vault).Assembly.GetManifestResourceStream("ui")).ReadToEnd());
 Visuals(w);
 Func<string,Button> btn=n=>(Button)w.FindName(n);
 var grid=(DataGrid)w.FindName("grid");var status=(TextBlock)w.FindName("status");var total=(TextBlock)w.FindName("total");var title=(TextBlock)w.FindName("title");var panel=(Grid)w.FindName("panel");
 EdgeWindow(w,w,(Panel)w.FindName("captionActions"),true);
 if(args.Contains("--test")){
 local=Path.Combine(Path.GetTempPath(),"CVtest"+Guid.NewGuid().ToString("N"));home=Path.Combine(local,"Recovery");Directory.CreateDirectory(local+@"\Temp");
 string p=local+@"\Temp\sample123.tmp";Action seed=()=>{File.WriteAllText(p,"fixture");File.SetCreationTimeUtc(p,DateTime.UtcNow.AddDays(-40));File.SetLastWriteTimeUtc(p,DateTime.UtcNow.AddDays(-40));};
 seed();File.WriteAllText(local+@"\Temp\important.txt","keep");File.WriteAllText(local+@"\Temp\recent123.tmp","keep");
 var t=Scan(0,"").Single();File.AppendAllText(p,"changed");try{Change(t,0);throw new Exception();}catch(IOException){}
 seed();excludes.Add(local);if(Scan(0,"").Count!=0)throw new Exception();excludes.Clear();using(var f=File.Open(p,FileMode.Open,FileAccess.Read,FileShare.None))if(Scan(0,"").Count!=0)throw new Exception();
 Change(Scan(0,"").Single(),0);var b=Scan(2,"").Single();File.WriteAllText(p,"new");try{Change(b,1);throw new Exception();}catch(IOException){}
 if(File.ReadAllText(p)!="new")throw new Exception();File.Delete(p);Change(b,1);if(File.ReadAllText(p)!="fixture")throw new Exception();
 Change(Scan(0,"").Single(),0);Change(Scan(2,"").Single(),2);if(Scan(2,"").Count!=0||Directory.GetFiles(local+@"\Temp").Length!=2)throw new Exception();
 MoreTests();Dashboard(w,grid);Settings(w,panel,grid);w.Show();w.UpdateLayout();w.Close();return;}
 Load();Dashboard(w,grid);Settings(w,panel,grid);int mode=0;string folder="";
 var filter=(TextBox)w.FindName("filter");
 Func<string,TextBlock> label=n=>(TextBlock)w.FindName(n);
 bool preview=args.Contains("--preview");if(preview)w.Dispatcher.UnhandledException+=(sender,error)=>{File.WriteAllText("preview-error.txt",error.Exception.ToString());Environment.Exit(9);};
 if(preview){daily=false;motion=false;light=false;w.Width=1210;w.Height=800;w.WindowState=WindowState.Normal;}
 btn("details").Click+=delegate{
   var menu=new ContextMenu{Background=(Brush)w.Resources["Side"],Foreground=(Brush)w.Resources["Ink"],FontFamily=w.FontFamily,Padding=new Thickness(8),BorderBrush=(Brush)w.Resources["Line"]};
   foreach(var g in grid.Items.Cast<Item>().GroupBy(x=>x.Category).OrderByDescending(g=>g.Sum(x=>x.bytes)))
     menu.Items.Add(new MenuItem{Header=g.Key+"     "+Size(g.Sum(x=>x.bytes)),IsHitTestVisible=false,Focusable=false});
   menu.PlacementTarget=btn("details");menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;
 };
 Action update=()=>{
 int count=grid.Items.Count;bool has=filter.Text.Length!=0;
 bool blank=count==0&&!has;
 btn("details").Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
 ((DockPanel)w.FindName("searchRow")).Visibility=blank?Visibility.Collapsed:Visibility.Visible;
 ((Border)w.FindName("footer")).Visibility=blank?Visibility.Collapsed:Visibility.Visible;
 grid.Visibility=blank?Visibility.Collapsed:Visibility.Visible;
 label("hint").Visibility=has?Visibility.Collapsed:Visibility.Visible;
 label("results").Text=(has?"Search results":new[]{"Files","Project contents","Recovery","App folders"}[mode])+"  ·  "+count;
 ((StackPanel)w.FindName("empty")).Visibility=count==0?Visibility.Visible:Visibility.Collapsed;
 label("emptyLabel").Text=has?"No matching results":new[]{"Nothing to review","No large files or dependencies","Recovery is empty","No known app folders found"}[mode];
 label("emptyNote").Text=has?"Try a different filename, folder or category.":new[]{"Only files at least 30 days old qualify for review.","Choose another folder to inspect.","Files you move here can be restored.","Only supported locations are included."}[mode];
 };
  var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};
 Action applySearch=()=>{delay.Stop();if(grid.ItemsSource==null)return;var query=filter.Text;
 grid.Items.Filter=String.IsNullOrWhiteSpace(query)?null:(Predicate<object>)(row=>{var x=(Item)row;return x.Location.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||x.Category.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;});update();};
 delay.Tick+=delegate{applySearch();};
 filter.TextChanged+=delegate{delay.Stop();if(grid.Items.Count>300&&filter.Text.Length>0){delay.Start();}else applySearch();};
 var field=new VaultField(w,preview);w.Tag=field;Action selection=()=>{field.Select(grid.SelectedItems.Cast<Item>().Sum(x=>x.bytes));if(mode==1||mode==3)label("selection").Text="Read only";else if(grid.SelectedItems.Count==0)label("selection").Text="No files selected";foreach(string key in new[]{"move","restore","erase"})btn(key).IsEnabled=(mode==0||mode==2)&&grid.SelectedItems.Count>0;};
 grid.SelectionChanged+=delegate{selection();};selection();
 System.Threading.CancellationTokenSource running=null;
 w.Closed+=delegate{if(running!=null)running.Cancel();};
 Func<int,Task> scan=async m=>{
 if(running!=null)running.Cancel();
 var job=new System.Threading.CancellationTokenSource();running=job;field.Scanning();
 var token=job.Token;var target=folder;int missed=0;
 delay.Stop();filter.IsEnabled=false;btn("options").IsEnabled=false;grid.ItemsSource=null;
 btn("refresh").Content="Stop scan";btn("refresh").Tag="\uE711";

 string active=new[]{"scan","dev","recover","apps"}[m];
 foreach(var key in new[]{"scan","dev","recover","apps"}){var b=btn(key);b.ClearValue(Button.BorderBrushProperty);b.ClearValue(Button.BackgroundProperty);b.ClearValue(Button.ForegroundProperty);if(key==active){b.SetResourceReference(Button.BackgroundProperty,"Active");b.SetResourceReference(Button.ForegroundProperty,"Accent");}}
 label("state").Text="Scanning";((StackPanel)w.FindName("empty")).Visibility=Visibility.Collapsed;label("results").Text="Scanning…";filter.Clear();label("metric").Text="";
 label("summary").Text="Scanning folders…";
 mode=m;total.Tag=null;status.Text="Scanning…";total.Text="···";
 title.Text=new[]{"Cleanup","Projects","Recovery","App storage"}[m];
 btn("move").Visibility=m==0?Visibility.Visible:Visibility.Collapsed;btn("restore").Visibility=btn("erase").Visibility=m==2?Visibility.Visible:Visibility.Collapsed;
  try{var list=preview?new List<Item>():await Task.Run(()=>{
   stop=token;
   try{var found=Scan(m,target);missed=skipped;return found;}
   finally{stop=default(System.Threading.CancellationToken);}
 });
 if(token.IsCancellationRequested||running!=job)return;
 skipped=missed;
 if(preview){label("capacity").Text="186 GB free of 512 GB";((ProgressBar)w.FindName("usage")).Value=64;}if(preview&&!args.Contains("--empty")){
 int i=0;foreach(string name in new[]{"build_0412.tmp","2026-07-12T12_14_08_623Z-debug-0.log","workspace_cache.tmp","install_2084.tmp","session_data.tmp","fc32444e3b20ad56095a0c6d1e2830c8c8a384b4104a099f1c3fd553"}){
 int k=i==1?0:i==5?1:2;long n=new long[]{61,43,31,25,17,9}[i]*1048576L;
 if(m==2&&i>1)break;list.Add(new Item{kind=k,Category=labels[k],Location=@"C:\Users\Demo\AppData\Local\"+roots[k]+@"\"+name,Modified="2026-07-"+(18-i),bytes=n,Size=Size(n)});i++;}
 label("capacity").Text="186 GB free of 512 GB";((ProgressBar)w.FindName("usage")).Value=64;}
 if(preview&&(m==1||m==3)){
 list.Clear();int ix=0;
 foreach(var name in m==1?new[]{"node_modules",".venv","target","dist"}:new[]{"npm-cache","pip","Yarn","pnpm"}){
 long length=new long[]{1514,937,587,288}[ix++]*1048576L;
 list.Add(new Item{kind=3,Category=name,Location=(m==1?@"D:\Projects\Studio\":@"C:\Users\Demo\AppData\Local\")+name,Modified=m==1?"2026-06-14":"Review only",bytes=length,Size=Size(length)});}
}
 grid.ItemsSource=list;update();selection();label("state").Text=skipped==0?"Scan complete":skipped+" skipped";
 label("metric").Text=new[]{"to review","in this folder","in recovery","in app folders"}[m];label("summary").Text=new[]{"Temporary files and logs at least 30 days old.","Dependencies and files of 100 MB or more.","Restore files or delete them permanently.","These totals include files still in use."}[m];long volume=list.Sum(x=>x.bytes);field.Finish(volume);if(list.Count==0){total.Text=new[]{"All clear","No matches","Nothing here","No folders"}[m];label("metric").Text="";label("summary").Text=new[]{"No old cache files were found.","Try a different project folder.","Files you move here will appear below.","No supported folders were found."}[m];if(skipped>0){total.Text="Scan incomplete";label("summary").Text="Some locations could not be checked.";}}else Transition(total,volume);
 status.Text=new[]{daily?"Daily review is on. Moving files does not free space.":"Moving files to recovery keeps them on this drive.","Project files stay in place.","Permanent deletion cannot be undone.","App files stay in place."}[m];
 if(motion)grid.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.7,1,TimeSpan.FromSeconds(.14)));}
  catch(Exception e){if(running==job){field.Finish(0);label("state").Text="Scan failed";status.Text=e.Message;}}
 finally{if(running==job){if(token.IsCancellationRequested){field.Finish(0);label("state").Text="Stopped";label("summary").Text="Scan cancelled";label("results").Text="No results";status.Text="Scan stopped. No files changed.";total.Text="—";}
 running=null;btn("refresh").Content="Scan again";btn("refresh").Tag="\uE72C";filter.IsEnabled=true;btn("options").IsEnabled=true;panel.IsEnabled=true;}job.Dispose();}};
 btn("refresh").Click+=async delegate{if(running!=null){running.Cancel();return;}await scan(mode);};btn("apps").Click+=async delegate{await scan(3);};btn("scan").Click+=async delegate{await scan(0);};btn("recover").Click+=async delegate{await scan(2);};
 btn("dev").Click+=async delegate{using(var f=new System.Windows.Forms.FolderBrowserDialog()){if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK){folder=f.SelectedPath;await scan(1);}}};
 foreach(var name in new[]{"move","restore","erase"})btn(name).Click+=async delegate{
 int op=Array.IndexOf(new[]{"move","restore","erase"},name);var rows=grid.SelectedItems.Cast<Item>().ToList();if(rows.Count==0){MessageBox.Show("Select files first.");return;}
 if(preview||!Confirm(w,rows,op))return;
 field.Scanning();panel.IsEnabled=false;int failed=0;long changed=0;label("state").Text=new[]{"Moving…","Restoring…","Erasing…"}[op];await Task.Run(()=>{foreach(var x in rows)try{Change(x,op);changed+=x.bytes;Log(new[]{"Moved","Restored","Erased"}[op],x);}catch{failed++;}});await scan(mode);if(rows.Count>failed){field.Complete(op);label("state").Text=Size(changed)+new[]{" moved"," restored"," erased"}[op];}status.Text=(rows.Count-failed)+" completed • "+failed+" skipped or incomplete • "+(op==2?"Erased recovery copies":op==1?"Restored to original paths":"Files moved to Recovery");};
  var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};
 Func<Task> tick=async ()=>{
   if(running!=null||!panel.IsEnabled||!w.IsActive||!daily)return;
   panel.IsEnabled=false;
   try{if(Due()){var n=await Task.Run(()=>AutoReview());await scan(mode);if(n>0)field.Complete(0);status.Text="Scheduled review • "+n+" moved to Recovery. No permanent deletions.";}}
   catch{status.Text="Scheduled review unavailable.";}finally{panel.IsEnabled=true;}
 };
 timer.Tick+=async delegate{await tick();};
 w.Loaded+=async delegate{await scan(0);if(preview){
 await Task.Delay(400);Preview(w,grid,args.Contains("--empty")?"empty.png":"workspace.png");
 if(!args.Contains("--empty")){
 GlyphTypeface loaded;if(!new Typeface(w.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out loaded)||!loaded.FamilyNames.Values.Contains("Lato"))Environment.Exit(18);if(w.WindowStyle!=WindowStyle.None||((Panel)w.FindName("captionActions")).Children.Count!=3)Environment.Exit(12);foreach(string tab in new[]{"options","history"})btn(tab).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));grid.SelectedItems.Add(grid.Items[0]);grid.SelectedItems.Add(grid.Items[1]);await Task.Delay(150);Preview(w,grid,"selected.png");field.Advance(.7);Preview(w,grid,"motion.png");
 if(File.ReadAllBytes("selected.png").SequenceEqual(File.ReadAllBytes("motion.png")))Environment.Exit(19);
 field.Scanning();field.Advance(.25);Preview(w,grid,"scanning.png");
 field.Finish(0);field.Complete(0);field.Advance(.35);Preview(w,grid,"success.png");field.Advance(2);if(!btn("move").IsEnabled||Confirm(w,grid.SelectedItems.Cast<Item>().ToList(),0,true))Environment.Exit(5);grid.UnselectAll();if(btn("move").IsEnabled)Environment.Exit(6);filter.Text="npm";if(grid.Items.Count!=1)Environment.Exit(2);
 filter.Text="missing-folder";if(grid.Items.Count!=0)Environment.Exit(3);
 filter.Clear();if(grid.Items.Count!=6)Environment.Exit(4);
 await scan(2);grid.SelectedItems.Add(grid.Items[0]);if(!btn("restore").IsEnabled||!btn("erase").IsEnabled)Environment.Exit(7);await Task.Delay(200);Preview(w,grid,"recovery.png");foreach(int m in new[]{1,3}){await scan(m);grid.SelectedItems.Add(grid.Items[0]);if(btn("move").IsEnabled||btn("erase").IsEnabled||btn("restore").IsEnabled)Environment.Exit(8);await Task.Delay(120);Preview(w,grid,m==1?"projects.png":"apps.png");}await scan(0);light=true;Theme(w);await Task.Delay(300);Preview(w,grid,"light.png");
 }
 if(args.Contains("--empty"))await CheckFrame(w);else w.Close();return;}if(!args.Contains("--smoke")){timer.Start();await tick();}if(args.Contains("--smoke")){if(grid.ItemsSource==null)Environment.Exit(1);w.Close();}};new Application().Run(w);}
}
