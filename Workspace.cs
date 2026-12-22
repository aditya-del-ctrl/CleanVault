using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Vault {
 static void StyleDialog(Window dlg,Window owner){
   foreach(string key in new[]{"Side","Base","Card","Ink","Line","Muted","Active","Accent"})dlg.Resources[key]=owner.Resources[key];var ink=(Brush)owner.Resources["Ink"];var card=(Brush)owner.Resources["Card"];
   dlg.Background=(Brush)owner.Resources["Side"];dlg.Foreground=ink;dlg.FontSize=14;
   Action<FrameworkElement> style=null;
   style=el=>{
     if(el is Panel)foreach(FrameworkElement child in ((Panel)el).Children)style(child);
     if(el is CheckBox)((CheckBox)el).Foreground=ink;
     if(el is ListBox){var list=(ListBox)el;list.Background=card;list.Foreground=ink;list.BorderBrush=(Brush)owner.Resources["Line"];list.Padding=new Thickness(8);list.Margin=new Thickness(0,8,0,8);}
     if(el is Button){var b=(Button)el;b.Style=(Style)owner.FindResource(typeof(Button));b.Foreground=ink;b.Background=card;b.Margin=new Thickness(4,3,4,3);b.Padding=new Thickness(12,8,12,8);b.HorizontalContentAlignment=HorizontalAlignment.Center;
     if((string)b.Content=="Save settings"){b.Background=(Brush)owner.Resources["Active"];b.Foreground=(Brush)owner.Resources["Accent"];}}
   };style((FrameworkElement)dlg.Content);
 }
 static void Theme(Window w){
 string[] keys={"Base","Side","Card","Ink","Muted","Line","Accent","Active"};
 var values=(light?"F3F6F8 ECF1F3 FFFFFF 14252A 4A5B65 DCE3E6 006F5D D5F3EB":"090C13 111620 151B26 F1F5FE 9CAAC2 293244 76B2FF 1D3558").Split(' ');
 for(int i=0;i<keys.Length;i++){var brush=Tint("#"+values[i]);if(keys[i]=="Card"||keys[i]=="Side")brush.Opacity=.84;w.Resources[keys[i]]=brush;}
 }
 static void Preview(Window w,DataGrid grid,string filename){
 w.UpdateLayout();var root=(FrameworkElement)w.Content;var visual=new DrawingVisual();int width=(int)root.ActualWidth,height=(int)root.ActualHeight;using(var ctx=visual.RenderOpen()){var rect=new Rect(0,0,width,height);ctx.DrawRectangle(w.Background,null,rect);ctx.DrawRectangle(new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=rect},null,rect);}var b=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);b.Render(visual);
 var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));using(var s=File.Create(filename))encoder.Save(s);
 }
}
