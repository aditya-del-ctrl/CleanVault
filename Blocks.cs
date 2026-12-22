using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

partial class Vault {
 // Retained vector tiles. Each scan establishes the scale for its own view.
 sealed class Blocks {
   readonly Canvas canvas;
   readonly long[] peak=new long[4];
   int previous,mode=-1;string SizeCaption;readonly List<Tuple<int,int,int,double>> cells;
   public Blocks(Window window){canvas=(Canvas)window.FindName("blocks");
     var layout=new List<Tuple<int,int,int,double>>();
     for(int i=0;i<6;i++)for(int j=0;j<6;j++)for(int h=0;h<6;h++)
       layout.Add(Tuple.Create(i,j,h,h+Math.Pow(i-2.5,2)*.39+Math.Pow(j-2.5,2)*.38+((i*13+j*5)%7)*.25));
     cells=layout.OrderBy(p=>p.Item4).ToList();
   }
   static void Face(DrawingContext dc,string color,Pen edge,params Point[] p){
     var shape=new StreamGeometry();
     using(var path=shape.Open()){path.BeginFigure(p[0],true,true);for(int i=1;i<p.Length;i++)path.LineTo(p[i],true,false);}
     shape.Freeze();dc.DrawGeometry(Tint(color),edge,shape);
   }
   static readonly Dictionary<Tuple<double,double,int>,DrawingGroup> tiles=new Dictionary<Tuple<double,double,int>,DrawingGroup>();
   static void Tile(DrawingContext dc,double x,double y,int tone){
     var key=Tuple.Create(x,y,tone);DrawingGroup tile;
     if(!tiles.TryGetValue(key,out tile)){
       tile=new DrawingGroup();
       using(var context=tile.Open())PaintTile(context,x,y,tone);
       tile.Freeze();tiles.Add(key,tile);
     }
     dc.DrawDrawing(tile);
   }
   static void PaintTile(DrawingContext dc,double x,double y,int tone){
     var edge=new Pen(Tint(tone<0?"#55538EB8":"#9937F6FF"),.65);
     Point a=new Point(x,y-7),b=new Point(x+14,y),c=new Point(x,y+7),d=new Point(x-14,y);
     if(tone>=0){
       Point e=new Point(x+14,y+12),f=new Point(x,y+19),g=new Point(x-14,y+12);
       Face(dc,new[]{"#085C8E","#28227E","#6D6613"}[tone],edge,b,c,f,e);
       Face(dc,new[]{"#078BB0","#2055C6","#C9A324"}[tone],edge,d,c,f,g);
     }
     Face(dc,tone<0?"#292685B9":new[]{"#55F4FA","#4089FF","#E5FF44"}[tone],edge,a,b,c,d);
   }
   public void Set(int view,long bytes,int count,bool reset){
     SizeCaption=count+" "+(count==1?"ITEM":"ITEMS");long value=count==0?0:Math.Max(1,bytes);
     if(reset)peak[view]=value;
     peak[view]=Math.Max(peak[view],value);
     int total=value==0?0:Math.Max(1,(int)Math.Round(84.0*value/peak[view]));
     int old=mode==view?previous:0;mode=view;previous=total;
     canvas.Children.Clear();
     var floor=new System.Windows.Shapes.Ellipse{Width=268,Height=114,Fill=Haze(.5,.5,.5,.5,"#7313EAFF")};
     Canvas.SetTop(floor,72);Canvas.SetLeft(floor,16);canvas.Children.Add(floor);
     for(int diagonal=0;diagonal<=10;diagonal++){
       foreach(var part in new[]{0,1,2}){
         var drawing=new DrawingGroup();
         using(var dc=drawing.Open()){
           if(part==0)for(int i=0;i<6;i++){
             int j=diagonal-i;if(j>=0&&j<6)Tile(dc,150+(i-j)*16,89+diagonal*8,-1);
           }
           for(int n=0;n<Math.Max(total,old);n++){
             var p=cells[n];if(p.Item1+p.Item2!=diagonal)continue;
             int type=n<Math.Min(total,old)?0:n<total?1:2;
             if(part!=type||(!motion&&type==2))continue;
             int depth=p.Item3;
             Tile(dc,150+(p.Item1-p.Item2)*16,76+diagonal*8-depth*14,depth<1?0:depth<3?1:2);
           }
         }
         if(drawing.Children.Count==0)continue;
         drawing.Freeze();
         var pic=new Image{Source=new DrawingImage(drawing),Width=drawing.Bounds.Width,Height=drawing.Bounds.Height,Stretch=Stretch.Fill};
         Canvas.SetLeft(pic,drawing.Bounds.Left);Canvas.SetTop(pic,drawing.Bounds.Top);canvas.Children.Add(pic);
         if(motion&&part!=0){
           bool drain=part==2;var trans=new TranslateTransform();pic.RenderTransform=trans;
           var ease=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
           var delay=TimeSpan.FromMilliseconds(18*diagonal);
           var shift=new System.Windows.Media.Animation.DoubleAnimation(drain?0:-32,drain?-58:0,TimeSpan.FromMilliseconds(360)){BeginTime=delay,EasingFunction=ease};
           var fade=new System.Windows.Media.Animation.DoubleAnimation(drain?1:0,drain?0:1,TimeSpan.FromMilliseconds(330)){BeginTime=delay};
           pic.Opacity=drain?1:0;
           trans.BeginAnimation(TranslateTransform.YProperty,shift);pic.BeginAnimation(UIElement.OpacityProperty,fade);
         }
       }
     }
     Signal(total);
   }
   void Signal(int total){
     var text=new TextBlock{Text=total==0?"[ EMPTY ]":SizeCaption,FontFamily=new FontFamily("Consolas"),FontSize=11,Foreground=Tint("#83DAED"),ToolTip="Item count"};
     text.Width=150;text.TextAlignment=TextAlignment.Center;Canvas.SetLeft(text,75);Canvas.SetTop(text,181);canvas.Children.Add(text);
     if(total==0){
       var icon=new TextBlock{Text="\uE73E",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=40,Foreground=Tint("#56FADF")};
       Canvas.SetLeft(icon,130);Canvas.SetTop(icon,46);canvas.Children.Add(icon);
     }
     for(int i=0;i<3&&total>0;i++){
       double x=new double[]{82,202,159}[i],y=new double[]{48,38,19}[i];
       var file=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0 0 H11 L17 6 V22 H0 Z M11 0 V6 H17 M4 11 H13 M4 15 H11"),Fill=Tint("#DB131B38"),Stroke=Tint(new[]{"#50F8FF","#E5FF44","#BBA3FF"}[i]),StrokeThickness=1.35};
       Canvas.SetLeft(file,x);Canvas.SetTop(file,y);canvas.Children.Add(file);
       var transform=new TranslateTransform();file.RenderTransform=transform;
       if(motion){
         var bob=new System.Windows.Media.Animation.DoubleAnimation(-3,4,TimeSpan.FromSeconds(1.4+i*.35)){AutoReverse=true,RepeatBehavior=new System.Windows.Media.Animation.RepeatBehavior(2),EasingFunction=new System.Windows.Media.Animation.SineEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseInOut}};
         transform.BeginAnimation(TranslateTransform.YProperty,bob);
       }
     }
   }
   public void Test(){
     Set(0,1000,4,true);if(previous!=84)throw new Exception("Fill");
     Set(0,500,2,false);if(previous!=42)throw new Exception("Drain");
     Set(0,0,0,false);if(previous!=0)throw new Exception("Empty");
   }
 }
 static readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
 static Brush Tint(string hex){
   Brush brush;
   if(brushes.TryGetValue(hex,out brush))return brush;
   brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));brush.Freeze();
   brushes.Add(hex,brush);return brush;
 }
 static void Breakdown(Window w,IEnumerable<Item> items){
   var host=(StackPanel)w.FindName("groups");host.Children.Clear();
   var data=items.GroupBy(i=>i.Category).Select(g=>new {Name=g.Key,Bytes=g.Sum(i=>i.bytes)}).OrderByDescending(g=>g.Bytes).ToList();
   long sum=Math.Max(1,data.Sum(g=>g.Bytes));int index=0;
   if(data.Count==0){var msg=new TextBlock{Text="No categories to display",Margin=new Thickness(0,10,0,0),FontSize=13};msg.SetResourceReference(TextBlock.ForegroundProperty,"Muted");host.Children.Add(msg);}
   foreach(var entry in data){
     string name=entry.Name;
     var color=Tint(new[]{"#20C7DB","#A78BFA","#F2BF42","#58AFDB"}[index++%4]);
     var line=new DockPanel{Margin=new Thickness(0,0,0,7)};
     var val=new TextBlock{Text=Size(entry.Bytes),FontWeight=FontWeights.SemiBold,FontSize=13};
     DockPanel.SetDock(val,Dock.Right);line.Children.Add(val);
     line.Children.Add(new TextBlock{Text=name,FontSize=13,TextTrimming=TextTrimming.CharacterEllipsis});
     var track=new Border{CornerRadius=new CornerRadius(3),Height=5,Margin=new Thickness(0,0,0,15)};
     track.SetResourceReference(Border.BackgroundProperty,"Line");
     var fill=new Border{Background=color,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left};
     track.Child=fill;track.SizeChanged+=delegate{fill.Width=track.ActualWidth*entry.Bytes/sum;};
     host.Children.Add(line);host.Children.Add(track);
   }
 }
}
