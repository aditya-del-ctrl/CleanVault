using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Threading.Tasks;

partial class Vault {
 static LinearGradientBrush Gradient(params string[] stops){
   var brush=new LinearGradientBrush{StartPoint=new Point(.13,0),EndPoint=new Point(.82,1)};
   for(int i=0;i<stops.Length;i++)brush.GradientStops.Add(new GradientStop(((SolidColorBrush)Tint(stops[i])).Color,(double)i/(stops.Length-1)));
   brush.Freeze();return brush;
 }
 static Brush Haze(double x,double y,double width,double height,string hex){
   var p=new Point(x,y);var col=((SolidColorBrush)Tint(hex)).Color;
   var brush=new RadialGradientBrush{Center=p,GradientOrigin=p,RadiusX=width,RadiusY=height};
   brush.GradientStops.Add(new GradientStop(col,0));col.A=(byte)(col.A*.4);
   brush.GradientStops.Add(new GradientStop(col,.45));col.A=0;brush.GradientStops.Add(new GradientStop(col,1));brush.Freeze();return brush;
 }
 static void Palette(Window w){
   var r=w.Resources;
   r["Base"]=light?Gradient("#E6F1FF","#F1F6FD","#DBEBF8"):Gradient("#0B1222","#080D19","#0B101E");
   r["Side"]=light?Gradient("#A5FFFFFF","#97E1F3FF"):Gradient("#8B304868","#B8121D37","#98142036");
   r["Card"]=light?Gradient("#DFFFFFFF","#99F9FCFF","#ACFFFFFF"):Gradient("#99344868","#9318243A","#A310182C","#961A2A42");
   r["Edge"]=light?Gradient("#FFFFFFFF","#5686ACD7","#B3FFFFFF"):Gradient("#7AA7D6FF","#315687A9","#2240639B","#4B6591B4");
   r["Line"]=Tint(light?"#356D8FBA":"#307FA3D4");
   r["Muted"]=Tint(light?"#405674":"#B5C5DD");
   r["Ink"]=Tint(light?"#102646":"#F2F7FF");
   r["Accent"]=Tint(light?"#174DAD":"#9DCEFF");
   r["Active"]=light?Gradient("#BBCEE7FF","#A6B9DBFF"):Gradient("#98689EFF","#7D22519A","#5D194C78");
   r["Blue"]=Gradient("#508FFF","#286CE1","#1A57CB");
   r["Halo"]=Haze(.32,.09,.51,.49,light?"#559DCDFF":"#A42F62BA");
   r["Teal"]=Haze(1,.56,.39,.55,light?"#563FD6DC":"#8A007F91");
   r["Violet"]=Haze(.04,.94,.55,.44,light?"#436D96FF":"#6B383D9E");
   r["Danger"]=Tint(light?"#A41B40":"#FF95A6");r["SelectedRow"]=light?Gradient("#ABACD6FF","#7A8ABAFB"):Gradient("#804778CC","#632E68B4","#48418BE3");r["Good"]=Tint(light?"#006A66":"#69F1D1");
 }
 static Grid BackgroundLayers(Window owner,FrameworkElement child){
   var g=new Grid{Background=(Brush)owner.Resources["Base"]};
   foreach(string key in new[]{"Halo","Teal","Violet"})g.Children.Add(new Rectangle{Fill=(Brush)owner.Resources[key],IsHitTestVisible=false});
   g.Children.Add(child);return g;
 }
 static Border Sheet(Window w,UIElement child,double pad){
   return new Border{Background=(Brush)w.Resources["Card"],BorderBrush=(Brush)w.Resources["Edge"],BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Padding=new Thickness(pad),Child=child};
 }
 static void DialogShell(Window dlg,Window owner,FrameworkElement layout,string capture){
   dlg.Content=null;dlg.Content=BackgroundLayers(owner,layout);
   dlg.SourceInitialized+=delegate{try{int dark=light?0:1;DwmSetWindowAttribute(new WindowInteropHelper(dlg).Handle,20,ref dark,4);}catch{}};
   if(capture!=null)dlg.Loaded+=async delegate{await Task.Delay(230);Preview(dlg,null,capture);dlg.DialogResult=false;};
 }
 static TextBlock Caption(Window w,string text,int size,bool bold){
   return new TextBlock{Text=text,FontSize=size,Foreground=(Brush)w.Resources[bold?"Ink":"Muted"],FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
 }
 static DockPanel DialogTitle(Window w,string title,string icon){
   var row=new DockPanel{Margin=new Thickness(0,0,0,16)};
   var symbol=new TextBlock{Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=18,Foreground=(Brush)w.Resources["Accent"]};
   var mark=Sheet(w,symbol,10);mark.Margin=new Thickness(0,0,12,0);row.Children.Add(mark);
   row.Children.Add(Caption(w,title,23,true));DockPanel.SetDock(row,Dock.Top);return row;
 }
 static void ShowHistory(Window w,bool sample){
   var dlg=new Window{Owner=w,Title="CleanVault  •  Activity history",Width=675,Height=500,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var path=System.IO.Path.Combine(prefs,"history.txt");
   var lines=sample?new[]{"Dec 18, 16:35   Restored   Temporary files   11 MB","Dec 18, 16:32   Moved   Temporary files   11 MB","Dec 17, 09:12   Scheduled move   npm logs   8 MB","Dec 15, 12:03   Erased   npm logs   4 MB"}:
    System.IO.File.Exists(path)?System.IO.File.ReadLines(path).Reverse().Take(500).ToArray():new string[0];
   var body=new DockPanel{Margin=new Thickness(22)};dlg.Content=body;StyleDialog(dlg,w);
   body.Children.Add(DialogTitle(w,"Activity history","\uE81C"));
   var note=Caption(w,"Latest 500 actions   /   Stored on this PC",12,false);DockPanel.SetDock(note,Dock.Bottom);note.Margin=new Thickness(0,12,0,0);body.Children.Add(note);
   var rows=new StackPanel();
   if(lines.Length==0)rows.Children.Add(Caption(w,"No cleanup actions recorded yet.",14,false));
   foreach(var line in lines){
     var parts=line.Split(new[]{"   "},StringSplitOptions.None);
     if(parts.Length!=4){rows.Children.Add(Caption(w,line,13,false));continue;}
     var item=new DockPanel{Margin=new Thickness(10,11,10,11)};
     var size=Caption(w,parts[3],14,true);DockPanel.SetDock(size,Dock.Right);item.Children.Add(size);
     var mark=Caption(w,parts[1]=="Restored"?"\uE777":parts[1]=="Erased"?"\uE74D":"\uE7B8",18,false);
     mark.FontFamily=new FontFamily("Segoe MDL2 Assets");mark.Foreground=parts[1]=="Erased"?(Brush)w.Resources["Danger"]:(Brush)w.Resources["Good"];mark.Margin=new Thickness(0,0,15,0);
     item.Children.Add(mark);
     var detail=new StackPanel();detail.Children.Add(Caption(w,parts[1]+"   /   "+parts[2],14,true));detail.Children.Add(Caption(w,parts[0],12,false));item.Children.Add(detail);
     rows.Children.Add(new Border{Child=item,BorderThickness=new Thickness(0,0,0,1),BorderBrush=(Brush)w.Resources["Line"]});
   }
   body.Children.Add(Sheet(w,new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},12));
   DialogShell(dlg,w,body,sample?"history.png":null);dlg.ShowDialog();
 }
}
