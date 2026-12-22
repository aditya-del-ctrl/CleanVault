using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
partial class Vault {
 static readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
 static Brush Tint(string hex){
   Brush brush;
   if(brushes.TryGetValue(hex,out brush))return brush;
   brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));brush.Freeze();
   brushes.Add(hex,brush);return brush;
 }
 static void Visuals(Window w){
   var root=new Uri("pack://application:,,,/");
   var type=new FontFamily(root,"./fonts/#Lato");
   w.Resources["Typeface"]=type;
   var bitmap=new BitmapImage();
   bitmap.BeginInit();bitmap.UriSource=new Uri(root,"dusk.png");bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.EndInit();bitmap.Freeze();
   ((Image)w.FindName("landscape")).Source=bitmap;
 }
}
