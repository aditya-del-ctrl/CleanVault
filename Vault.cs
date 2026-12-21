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
 public static int skipped;
 public static List<Item> Scan(int mode,string folder){
 skipped=0;var a=new List<Item>();
 if(mode==0)foreach(var r in roots)try{string d=Path.Combine(local,r);if(!Excluded(d)&&Directory.Exists(d)&&Plain(d))foreach(var p in Directory.GetFiles(d))try{int k=Kind(p);if(k>=0){var x=Read(p,k);if(x!=null)a.Add(x);}}catch{skipped++;}}catch{skipped++;}
 if(mode==2&&Directory.Exists(home)&&Plain(home))foreach(var d in Directory.GetDirectories(home))try{
 Guid g;if(!Guid.TryParseExact(Path.GetFileName(d),"N",out g)||!Plain(d)||!Plain(d+@"\info")||!Plain(d+@"\data"))continue;
 var lines=File.ReadAllLines(d+@"\info");var x=Read(d+@"\data",4);x.Location=lines[0];x.hash=lines[1];x.kind=Kind(x.Location);x.Category="Recovery";x.id=d;a.Add(x);}catch{skipped++;}
 if(mode==3)Inventory(a);if(mode==1){
 var stack=new Stack<string>();stack.Push(folder);
 while(stack.Count>0){var d=stack.Pop();try{if(Excluded(d)||!Plain(d))continue;
 foreach(var p in Directory.GetDirectories(d)){if(Excluded(p)||!Plain(p))continue;var n=Path.GetFileName(p);
 if(new[]{"node_modules",".venv","venv","target",".next","dist","build",".vite",".gradle","__pycache__"}.Contains(n)){
 a.Add(Project(p,n));}
 else if(n!=".git")stack.Push(p);}
 foreach(var p in Directory.GetFiles(d))if(!Excluded(p)&&new FileInfo(p).Length>=104857600){var x=Read(p,4);if(x!=null)a.Add(x);}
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
 Func<string,Button> btn=n=>(Button)w.FindName(n);
 var grid=(DataGrid)w.FindName("grid");var status=(TextBlock)w.FindName("status");var total=(TextBlock)w.FindName("total");var title=(TextBlock)w.FindName("title");var panel=(Grid)w.FindName("panel");
 w.SourceInitialized+=delegate{try{int v=1;var h=new WindowInteropHelper(w).Handle;DwmSetWindowAttribute(h,20,ref v,4);v=2;DwmSetWindowAttribute(h,38,ref v,4);}catch{}};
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
 Func<int,Task> scan=async m=>{
 mode=m;total.Tag=null;panel.IsEnabled=false;grid.ItemsSource=null;status.Text="Scanning…";total.Text="···";
 title.Text=new[]{"Cache review","Developer & large files","Recovery","App storage • read only"}[m];
 btn("move").Visibility=m==0?Visibility.Visible:Visibility.Collapsed;btn("restore").Visibility=btn("erase").Visibility=m==2?Visibility.Visible:Visibility.Collapsed;
 try{var list=await Task.Run(()=>Scan(m,folder));grid.ItemsSource=list;Transition(total,list.Sum(x=>x.bytes));
 status.Text=list.Count+" items   •   "+skipped+" skipped   •   "+new[]{"30+ days old • Review each file. Moving frees no space.","Read only • Dependency folders and files ≥ 100 MB","Restore to original path or erase permanently to free space.","Folder totals include active data. These are not reclaimable estimates."}[m];
 if(motion)grid.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(.45)));}
 catch(Exception e){status.Text=e.Message;}finally{panel.IsEnabled=true;}};
 btn("apps").Click+=async delegate{await scan(3);};btn("scan").Click+=async delegate{await scan(0);};btn("recover").Click+=async delegate{await scan(2);};
 btn("dev").Click+=async delegate{using(var f=new System.Windows.Forms.FolderBrowserDialog()){if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK){folder=f.SelectedPath;await scan(1);}}};
 foreach(var name in new[]{"move","restore","erase"})btn(name).Click+=async delegate{
 int op=Array.IndexOf(new[]{"move","restore","erase"},name);var rows=grid.SelectedItems.Cast<Item>().ToList();if(rows.Count==0){MessageBox.Show("Select files first.");return;}
 if(MessageBox.Show(w,new[]{"Move to recovery","Restore","Permanently delete (cannot undo)"}[op]+" • "+rows.Count+" files, "+Size(rows.Sum(x=>x.bytes))+"?\n\n"+string.Join("\n",rows.Take(6).Select(x=>x.Location))+(rows.Count>6?"\n…":""),"CleanVault",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 panel.IsEnabled=false;int failed=0;await Task.Run(()=>{foreach(var x in rows)try{Change(x,op);Log(new[]{"Moved","Restored","Erased"}[op],x);}catch{failed++;}});await scan(mode);MessageBox.Show((rows.Count-failed)+" completed, "+failed+" skipped or incomplete.");};
  var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMinutes(5)};
 Func<Task> tick=async ()=>{
   if(!panel.IsEnabled||!w.IsActive||!daily)return;
   panel.IsEnabled=false;
   try{if(Due()){var n=await Task.Run(()=>AutoReview());await scan(mode);status.Text="Scheduled review • "+n+" moved to Recovery. No permanent deletions.";}}
   catch{status.Text="Scheduled review unavailable.";}finally{panel.IsEnabled=true;}
 };
 timer.Tick+=async delegate{await tick();};
 w.Loaded+=async delegate{await scan(0);if(!args.Contains("--smoke")){timer.Start();await tick();}if(args.Contains("--smoke")){if(grid.ItemsSource==null)Environment.Exit(1);w.Close();}};new Application().Run(w);}
}
