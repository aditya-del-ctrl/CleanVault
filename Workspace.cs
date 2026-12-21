using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Vault {
 static void Theme(Window w){
 string[] keys={"Base","Side","Card","Ink","Muted","Line","Accent","Active"};
 var values=(light?"F3F6F8 ECF1F3 FFFFFF 14252A 4A5B65 DCE3E6 006F5D D5F3EB":"0D1015 11151B 151920 F0F4F5 A0AAB7 272D35 73EAC4 1B3634").Split(' ');
 for(int i=0;i<keys.Length;i++)w.Resources[keys[i]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+values[i]));
 }
 static void DrawWaves(Window w){
 var c=(Canvas)w.FindName("waves");
 for(int i=0;i<54;i++){
 double t=i/53.0;
 var geo=new StreamGeometry();
 using(var ctx=geo.Open()){
 ctx.BeginFigure(new Point(0,122+t*52),false,false);
 ctx.BezierTo(new Point(133,130-t*92),new Point(171,224-t*76),new Point(292,92+t*30),true,false);
 ctx.BezierTo(new Point(420,-42+t*83),new Point(440,31+t*161),new Point(625,72-t*50),true,false);}
 var brush=new LinearGradientBrush();
 brush.StartPoint=new Point(0,0);brush.EndPoint=new Point(1,0);
 brush.GradientStops.Add(new GradientStop(Color.FromArgb(0,40,200,192),0));
 brush.GradientStops.Add(new GradientStop(Color.FromArgb(175,77,234,178),.46));
 brush.GradientStops.Add(new GradientStop(Color.FromArgb(229,177,255,226),.61));
 brush.GradientStops.Add(new GradientStop(Color.FromArgb(105,87,160,232),1));
 c.Children.Add(new System.Windows.Shapes.Path{Data=geo,Stroke=brush,StrokeThickness=i%5==0?1.2:.65,Opacity=.42+.5*Math.Pow(Math.Cos(t*3.14),2)});
 }}
 static void Preview(Window w,DataGrid grid,string filename){
 w.UpdateLayout();var b=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);b.Render(w);
 var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));using(var s=File.Create(filename))encoder.Save(s);
 }
}
