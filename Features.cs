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
 Action apply=()=>{Theme(w); var root=(Grid)w.Content;var story=(Storyboard)w.Resources["Orbit"];
 story.Remove(w);panel.Opacity=1;if(motion&&w.WindowState!=WindowState.Minimized)story.Begin(w,true);};
 w.Loaded+=delegate{apply();};w.StateChanged+=delegate{apply();};
 bool sample=Environment.GetCommandLineArgs().Contains("--preview");
 ((Button)w.FindName("history")).Click+=delegate{ShowHistory(w,sample);};
 ((Button)w.FindName("options")).Click+=delegate{
 var dialog=new Window{Owner=w,Title="CleanVault  •  Settings",Width=602,Height=624,MinWidth=490,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var body=new DockPanel{Margin=new Thickness(22)};dialog.Content=body;StyleDialog(dialog,w);
 body.Children.Add(DialogTitle(w,"Settings","\uE713"));
 var box=new StackPanel();
 Func<string,bool,CheckBox> toggle=(title,state)=>new CheckBox{Style=(Style)w.Resources["switch"],Content=title,IsChecked=state,Foreground=(Brush)w.Resources["Ink"]};
 var m=toggle("Particle animation and transitions",sample||motion);
 var l=toggle("Light mode",light);
 var dailyOption=toggle("Daily cleanup while active",daily);
 var list=new ListBox{Height=78,Background=Brushes.Transparent,Foreground=(Brush)w.Resources["Ink"],BorderThickness=new Thickness(0),Margin=new Thickness(0,7,0,4)};
 if(sample)list.Items.Add(@"D:\Projects\Studio");else foreach(var p in excludes)list.Items.Add(p);
 Func<string,Button> action=text=>new Button{Content=text,Style=(Style)w.FindResource(typeof(Button)),Foreground=(Brush)w.Resources["Ink"],Background=(Brush)w.Resources["Side"],BorderBrush=(Brush)w.Resources["Edge"],HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(14,8,14,8)};
 var add=action("Protect folder…");var remove=action("Remove exclusion");var save=action("Save settings");var cancel=action("Cancel");cancel.IsCancel=true;
 save.Foreground=Brushes.White;save.Background=(Brush)w.Resources["Blue"];save.Margin=new Thickness(10,0,0,0);
 var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};buttons.Children.Add(cancel);buttons.Children.Add(save);DockPanel.SetDock(buttons,Dock.Bottom);body.Children.Add(buttons);
 var display=new StackPanel();display.Children.Add(Caption(w,"Appearance",16,true));display.Children.Add(m);display.Children.Add(l);
 box.Children.Add(Sheet(w,display,14));
 var scheduleBox=new StackPanel();scheduleBox.Children.Add(dailyOption);scheduleBox.Children.Add(Caption(w,"Moves only npm logs and pip version checks aged 30 days or more to Recovery. Files are never erased automatically.",12,false));
 var scheduleSheet=Sheet(w,scheduleBox,14);scheduleSheet.Margin=new Thickness(0,10,0,10);box.Children.Add(scheduleSheet);
 var excluded=new StackPanel();excluded.Children.Add(Caption(w,"Protected folders",16,true));excluded.Children.Add(list);
 var pair=new StackPanel{Orientation=Orientation.Horizontal};remove.Margin=new Thickness(8,0,0,0);remove.IsEnabled=false;list.SelectionChanged+=delegate{remove.IsEnabled=list.SelectedIndex>=0;};pair.Children.Add(add);pair.Children.Add(remove);excluded.Children.Add(pair);
 box.Children.Add(Sheet(w,excluded,14));
 body.Children.Add(new ScrollViewer{Content=box,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
 add.Click+=delegate{using(var f=new System.Windows.Forms.FolderBrowserDialog()){if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK&&!list.Items.Contains(f.SelectedPath))list.Items.Add(f.SelectedPath);}};
 remove.Click+=delegate{if(list.SelectedIndex>=0)list.Items.RemoveAt(list.SelectedIndex);};
 save.Click+=delegate{if(sample)return;try{Directory.CreateDirectory(prefs);if(!Plain(prefs))throw new IOException();
 excludes=list.Items.Cast<string>().ToList();motion=m.IsChecked==true;light=l.IsChecked==true;
 File.WriteAllLines(prefs+@"\exclude.txt",excludes);
 foreach(var key in new[]{"still","light"}){var path=Path.Combine(prefs,key);if(key=="still"?!motion:light)File.WriteAllText(path,"1");else File.Delete(path);}
 daily=dailyOption.IsChecked==true;if(daily&&!File.Exists(schedule))File.WriteAllText(schedule,"");else if(!daily&&File.Exists(schedule))File.Delete(schedule);apply();((TextBlock)w.FindName("guard")).Text=((Button)w.FindName("move")).Visibility==Visibility.Visible?(daily?"Daily review enabled":"Manual cleanup"):((TextBlock)w.FindName("guard")).Text;dialog.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};DialogShell(dialog,w,body,sample?"settings.png":null);dialog.ShowDialog();};}
 static void Inventory(List<Item> items){
 foreach(string rel in new[]{@"npm-cache\_cacache",@"pip\Cache\http-v2",@"Yarn\Cache",@"pnpm\store",@"Google\Chrome\User Data\Default\Cache",@"Microsoft\Edge\User Data\Default\Cache",@"Mozilla\Firefox\Profiles",@"CrashDumps",@"Docker\wsl"}){
 var d=Path.Combine(local,rel);try{if(!Directory.Exists(d)||Excluded(d)||!Plain(d))continue;
 long bytes=0;var stack=new Stack<string>();stack.Push(d);bool partialSize=false;
 while(stack.Count>0){string dir=stack.Pop();try{foreach(var child in Directory.GetDirectories(dir))if(!Excluded(child)&&Plain(child))stack.Push(child);
 foreach(var path in Directory.GetFiles(dir))if(!Excluded(path)&&Plain(path))bytes+=new FileInfo(path).Length;}catch{skipped++;partialSize=true;}}
 items.Add(new Item{kind=4,Category=rel.Split('\\')[0],Location=d,Size=Size(bytes)+(partialSize?" +":""),bytes=bytes,Modified="Review only"});
 }catch{skipped++;}}}
}
