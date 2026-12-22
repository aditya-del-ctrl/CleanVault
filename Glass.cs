using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Threading.Tasks;

partial class Vault {
 static void Palette(Window w){
   var keys="Base Side Card Ink Muted Accent Line Active SelectedRow Danger Good Blue Edge".Split(' ');
   var colors=(light?"FAFAFD F0F1F7 E8ECF4 202337 515D74 4247A1 DDE1EB E0E5FA DFE6FA B12E50 116957 5255AE CAD1DD":"10141F 151A28 1D2435 F1F3FB ABB4CB BDC9FF 262D3F 282F49 25314F FF98A8 7BDBBD 5B62BD 303B56").Split(' ');
   for(int i=0;i<keys.Length;i++)w.Resources[keys[i]]=Tint("#"+colors[i]);
 }
 static Grid BackgroundLayers(Window owner,FrameworkElement child){
   var g=new Grid{Background=(Brush)owner.Resources["Base"]};g.Children.Add(child);return g;
 }
 static Border Sheet(Window w,UIElement child,double pad){
   return new Border{BorderThickness=new Thickness(0,0,0,1),BorderBrush=(Brush)w.Resources["Line"],Padding=new Thickness(0,pad,0,pad),Child=child};
 }
 static void DialogShell(Window dlg,Window owner,FrameworkElement layout,string capture){
   dlg.Content=null;
   var surface=BackgroundLayers(owner,layout);
   var controls=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,15,16,0)};
   surface.Children.Add(controls);dlg.Content=surface;
   dlg.MinWidth=Math.Max(460,dlg.MinWidth);dlg.MinHeight=Math.Max(330,dlg.MinHeight);
   EdgeWindow(dlg,owner,controls,false);
   dlg.SourceInitialized+=delegate{try{int dark=light?0:1;DwmSetWindowAttribute(new WindowInteropHelper(dlg).Handle,20,ref dark,4);}catch{}};
   if(capture!=null)dlg.Loaded+=async delegate{await Task.Delay(230);Preview(dlg,null,capture);dlg.DialogResult=false;};
 }
 static TextBlock Caption(Window w,string text,int size,bool bold){
   return new TextBlock{Text=text,FontSize=size,Foreground=(Brush)w.Resources[bold?"Ink":"Muted"],FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
 }
 static DockPanel DialogTitle(Window w,string title,string icon){
   var row=new DockPanel{Margin=new Thickness(0,0,0,16)};
   var symbol=new TextBlock{Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=18,Foreground=(Brush)w.Resources["Accent"]};
   var mark=new Border{Child=symbol,Padding=new Thickness(0,8,0,8)};mark.Margin=new Thickness(0,0,12,0);row.Children.Add(mark);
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
