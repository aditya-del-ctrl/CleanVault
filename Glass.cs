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
   r["Base"]=light?Gradient("#E6F1FF","#F1F6FD","#DBEBF8"):Gradient("#070A13","#0B0B18","#100C21");
   r["Side"]=light?Gradient("#A5FFFFFF","#97E1F3FF"):Gradient("#8B304868","#B8121D37","#98142036");
   r["Card"]=light?Gradient("#DFFFFFFF","#99F9FCFF","#ACFFFFFF"):Gradient("#B422374B","#BB0E1B29","#BB090F1D","#AB122038");
   r["Edge"]=light?Gradient("#FFFFFFFF","#5686ACD7","#B3FFFFFF"):Gradient("#AA24EBFF","#315687A9","#2240639B","#6777CEE2");
   r["Line"]=Tint(light?"#356D8FBA":"#307FA3D4");
   r["Muted"]=Tint(light?"#405674":"#B5C5DD");
   r["Ink"]=Tint(light?"#102646":"#F2F7FF");
   r["Accent"]=Tint(light?"#174DAD":"#00F0FF");
   r["Active"]=light?Gradient("#BBCEE7FF","#A6B9DBFF"):Gradient("#7434CEDC","#6435659A","#6636267E");
   r["Blue"]=Gradient("#427AF8","#4741D7","#6436B6");
   r["Halo"]=Haze(.32,.09,.51,.49,light?"#559DCDFF":"#4F0C82AA");
   r["Teal"]=Haze(1,.56,.39,.55,light?"#563FD6DC":"#4807829B");
   r["Violet"]=Haze(.04,.94,.55,.44,light?"#436D96FF":"#493D27A0");
   r["Danger"]=Tint(light?"#A41B40":"#FF95A6");r["SelectedRow"]=light?Gradient("#ABACD6FF","#7A8ABAFB"):Gradient("#804778CC","#632E68B4","#48418BE3");r["Good"]=Tint(light?"#006A66":"#69F1D1");
 }
 static Grid BackgroundLayers(Window owner,FrameworkElement child){
   var g=new Grid{Background=(Brush)owner.Resources["Base"]};
   foreach(string key in new[]{"Halo","Teal","Violet"})g.Children.Add(new Rectangle{Fill=(Brush)owner.Resources[key],IsHitTestVisible=false});
   g.Children.Add(child);return g;
 }
  // XiphLoad-inspired chamfered frame. Vectors only change when the panel resizes.
 static void Bezel(Border border){
   if(border.Child==null||border.Tag as string=="framed")return;
   border.Tag="framed";
   var content=border.Child;var pad=border.Padding;
   border.Child=null;border.Padding=new Thickness(0);border.CornerRadius=new CornerRadius(0);
   border.BorderThickness=new Thickness(0);
   var layout=new Grid();border.Child=layout;
   layout.Children.Add(new Border{Padding=pad,Child=content});
   var outline=new Path{IsHitTestVisible=false,StrokeThickness=1.3};
   outline.SetResourceReference(Shape.StrokeProperty,"Edge");
   var cyan=new Path{IsHitTestVisible=false,StrokeThickness=2};
   cyan.SetResourceReference(Shape.StrokeProperty,"Accent");
   var yellow=new Path{IsHitTestVisible=false,StrokeThickness=2,Stroke=Tint("#F6C842")};
   var layer=new Canvas{IsHitTestVisible=false};layer.Children.Add(outline);layer.Children.Add(cyan);layer.Children.Add(yellow);layout.Children.Add(layer);
   layout.SizeChanged+=delegate{
     double x=layout.ActualWidth,y=layout.ActualHeight;
     if(x<36||y<30)return;
     double c=y<95?9:15;
     var shape=new StreamGeometry();
     using(var ctx=shape.Open()){
       ctx.BeginFigure(new Point(c,0),true,true);
       ctx.PolyLineTo(new[]{new Point(x-6,0),new Point(x,6),new Point(x,y-c),new Point(x-c,y),new Point(6,y),new Point(0,y-6),new Point(0,c)},true,false);
     }
     shape.Freeze();border.Clip=shape;outline.Data=shape;
     var top=new StreamGeometry();
     using(var ctx=top.Open()){
       ctx.BeginFigure(new Point(1,c+10),false,false);
       ctx.PolyLineTo(new[]{new Point(1,c),new Point(c,1),new Point(Math.Min(x-12,c+36),1)},true,false);
       for(int i=0;i<3;i++){ctx.BeginFigure(new Point(x-36+i*6,5),false,false);ctx.LineTo(new Point(x-32+i*6,1),true,false);}
     }
     top.Freeze();cyan.Data=top;
     var bottom=new StreamGeometry();using(var ctx=bottom.Open()){
       ctx.BeginFigure(new Point(x-c-16,y-1),false,false);
       ctx.PolyLineTo(new[]{new Point(x-c,y-1),new Point(x-1,y-c)},true,false);
     }
     bottom.Freeze();yellow.Data=bottom;
   };
 }
 static Border Sheet(Window w,UIElement child,double pad){
   var card=new Border{Background=(Brush)w.Resources["Card"],BorderBrush=(Brush)w.Resources["Edge"],BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(7),Padding=new Thickness(pad),Child=child};Bezel(card);return card;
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
