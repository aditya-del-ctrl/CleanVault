using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
partial class Vault {
 static string prefs {get{return Path.Combine(local,"CleanVaultSettings");}}
 static List<string> excludes=new List<string>();
 static bool motion=true,light;
 static bool Excluded(string p){return excludes.Any(x=>p.Equals(x,StringComparison.OrdinalIgnoreCase)||p.StartsWith(x.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase));}
 static void Log(string action,Item x){
 try{Directory.CreateDirectory(prefs);if(Plain(prefs))File.AppendAllText(prefs+@"\history.txt",DateTime.Now.ToString("g")+"   "+action+"   "+x.Category+"   "+x.Size+Environment.NewLine);}catch{}}
 static void Load(){
 if(Directory.Exists(prefs)&&!Plain(prefs))throw new IOException();
 if(File.Exists(prefs+@"\exclude.txt"))excludes=File.ReadAllLines(prefs+@"\exclude.txt").ToList();
 motion=SystemParameters.ClientAreaAnimation&&!File.Exists(prefs+@"\still");
 daily=File.Exists(schedule);light=File.Exists(prefs+@"\light");}
 static void Settings(Window w,Grid panel,DataGrid grid){
 var original=w.Background;
 var colors=new Dictionary<TextBlock,Brush>();
 Action<DependencyObject> remember=null;remember=o=>{var b=o as TextBlock;if(b!=null)colors[b]=b.Foreground;else for(int i=0;i<VisualTreeHelper.GetChildrenCount(o);i++)remember(VisualTreeHelper.GetChild(o,i));};remember(panel);
 Action apply=()=>{
 w.Background=light?Brushes.AliceBlue:original;
 foreach(var pair in colors)pair.Key.Foreground=light?Brushes.MidnightBlue:pair.Value;
 grid.RowBackground=light?Brushes.White:new SolidColorBrush(Color.FromArgb(16,0,0,0));
 grid.AlternatingRowBackground=light?Brushes.Lavender:new SolidColorBrush(Color.FromArgb(10,255,255,255));
 grid.Foreground=light?Brushes.MidnightBlue:Brushes.White;
 foreach(string name in new[]{"dev","recover","options","history"})((Button)w.FindName(name)).Background=light?Brushes.SlateBlue:new SolidColorBrush(Color.FromArgb(25,255,255,255));
 var root=(Grid)w.Content;var story=(Storyboard)w.Resources["Orbit"];
 story.Remove(w);panel.Opacity=1;if(motion&&w.WindowState!=WindowState.Minimized)story.Begin(w,true);};
 w.Loaded+=delegate{apply();};w.StateChanged+=delegate{apply();};
 ((Button)w.FindName("history")).Click+=delegate{
 var path=prefs+@"\history.txt";var dialog=new Window{Owner=w,Title="Cleanup history • most recent first",Width=560,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new ListBox{ItemsSource=File.Exists(path)?File.ReadLines(path).Reverse().Take(500).ToArray():new[]{"No actions recorded."}}};dialog.ShowDialog();};
 ((Button)w.FindName("options")).Click+=delegate{
 var dialog=new Window{Owner=w,Title="Appearance and protected folders",Width=550,Height=490,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var box=new StackPanel{Margin=new Thickness(20)};dialog.Content=box;
 var m=new CheckBox{Content="Animate background and status rings",IsChecked=motion};var l=new CheckBox{Content="Light mode",IsChecked=light,Margin=new Thickness(0,10,0,12)};
 var dailyOption=new CheckBox{Content="Daily while active • move 30+ day npm logs and pip checks to Recovery",IsChecked=daily,Margin=new Thickness(0,0,0,12)};var list=new ListBox{Height=175};foreach(var p in excludes)list.Items.Add(p);
 var add=new Button{Content="Protect folder…"};var remove=new Button{Content="Remove selected exclusion"};var save=new Button{Content="Save settings",Height=36};
 foreach(var c in new UIElement[]{m,l,dailyOption,new TextBlock{Text="Excluded from scans and cleanup"},list,add,remove,save})box.Children.Add(c);
 add.Click+=delegate{using(var f=new System.Windows.Forms.FolderBrowserDialog()){if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK&&!list.Items.Contains(f.SelectedPath))list.Items.Add(f.SelectedPath);}};
 remove.Click+=delegate{if(list.SelectedIndex>=0)list.Items.RemoveAt(list.SelectedIndex);};
 save.Click+=delegate{try{Directory.CreateDirectory(prefs);if(!Plain(prefs))throw new IOException();
 excludes=list.Items.Cast<string>().ToList();motion=m.IsChecked==true;light=l.IsChecked==true;
 File.WriteAllLines(prefs+@"\exclude.txt",excludes);
 foreach(var key in new[]{"still","light"}){var path=Path.Combine(prefs,key);if(key=="still"?!motion:light)File.WriteAllText(path,"1");else File.Delete(path);}
 daily=dailyOption.IsChecked==true;if(daily&&!File.Exists(schedule))File.WriteAllText(schedule,"");else if(!daily&&File.Exists(schedule))File.Delete(schedule);apply();dialog.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};dialog.ShowDialog();};}
 static void Inventory(List<Item> items){
 foreach(string rel in new[]{@"npm-cache\_cacache",@"pip\Cache\http-v2",@"Yarn\Cache",@"pnpm\store",@"Google\Chrome\User Data\Default\Cache",@"Microsoft\Edge\User Data\Default\Cache",@"Mozilla\Firefox\Profiles",@"CrashDumps",@"Docker\wsl"}){
 var d=Path.Combine(local,rel);try{if(!Directory.Exists(d)||Excluded(d)||!Plain(d))continue;
 long bytes=0;var stack=new Stack<string>();stack.Push(d);bool partialSize=false;
 while(stack.Count>0){string dir=stack.Pop();try{foreach(var child in Directory.GetDirectories(dir))if(!Excluded(child)&&Plain(child))stack.Push(child);
 foreach(var path in Directory.GetFiles(dir))if(!Excluded(path)&&Plain(path))bytes+=new FileInfo(path).Length;}catch{skipped++;partialSize=true;}}
 items.Add(new Item{kind=4,Category=rel.Split('\\')[0],Location=d,Size=Size(bytes)+(partialSize?" +":""),bytes=bytes,Modified="Review only"});
 }catch{skipped++;}}}
}
