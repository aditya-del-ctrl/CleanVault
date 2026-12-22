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
 // Native adaptation of living-sphere.html. A single pooled pixel surface,
 // a bounded worker and no visual element per particle.
 sealed class Orb {
   const int N=12800,S=320;
   readonly double[] x=new double[N], y=new double[N], z=new double[N], seed=new double[N];
   readonly byte[] pixels=new byte[S*S*4];
   readonly WriteableBitmap map=new WriteableBitmap(S,S,96,96,PixelFormats.Pbgra32,null);
   readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
   bool busy,closed;
   double time=1.4;
   static double Smooth(double d){d=Math.Max(0,Math.Min(1,d));return d*d*(3-2*d);}
   void Draw(double t){
     Array.Clear(pixels,0,pixels.Length);
     double a=t*.1,b=-.12+.08*Math.Sin(t*.17);
     double ca=Math.Cos(a),sa=Math.Sin(a),cb=Math.Cos(b),sb=Math.Sin(b);
     for(int i=0;i<N;i++){
       double u=x[i],v=y[i],w=z[i],s=seed[i];
       double wave=Math.Sin(u*8+Math.Sin(w*6+t*.28)*1.5+t*.22)*Math.Cos(v*10-w*5+t*.31);
       double f=1+.045*wave+.018*Math.Sin(v*17+u*8-t*.4)+(s-.5)*.025;
       double q=-sa*u+ca*w,py=(cb*v-sb*q)*f,pz=(sb*v+cb*q)*f;
       double k=492/(3.8-pz);
       double px=160+(ca*u+sa*w)*f*k,h=160-py*k;
       double blue=Smooth(py/.75),red=Smooth(-py/.75);
       double r=140-112*blue+112*red,g=39+87*blue+11*red,bl=232+23*blue-199*red;
       double rim=1-Math.Min(1,Math.Abs(pz));
       double lum=(.49+.28*rim*rim+.42*Smooth((wave-.25)/.65))*(.85+.15*Math.Sin(t*1.4+s*62.8));
       for(int j=(int)h-1;j<=(int)h+1;j++)for(int l=(int)px-1;l<=(int)px+1;l++){
         if(j<0||l<0||j>=S||l>=S)continue;
         double d=((px-l)*(px-l)+(h-j)*(h-j))/(.75+1.6*s);
         if(d>=1)continue;
         double m=(1-d)*lum;
         int p=(j*S+l)*4;
         pixels[p]=(byte)Math.Min(255,pixels[p]+bl*m);
         pixels[p+1]=(byte)Math.Min(255,pixels[p+1]+g*m);
         pixels[p+2]=(byte)Math.Min(255,pixels[p+2]+r*m);
         pixels[p+3]=Math.Max(pixels[p],Math.Max(pixels[p+1],pixels[p+2]));
       }
     }
   }
   void Present(){map.WritePixels(new Int32Rect(0,0,S,S),pixels,S*4,0);}
   public void TestFrame(){var first=(byte[])pixels.Clone();Draw(2.8);if(first.SequenceEqual(pixels)||!pixels.Any(v=>v>100))throw new Exception("Static sphere");Present();}
   public Orb(Window owner){
     var rng=new Random(14);
     for(int i=0;i<N;i++){
       y[i]=1-2*(i+.5)/N;
       double radius=Math.Sqrt(1-y[i]*y[i]),a=i*2.39996323+(rng.NextDouble()-.5)*.09;
       x[i]=radius*Math.Cos(a);z[i]=radius*Math.Sin(a);seed[i]=rng.NextDouble();
     }
     ((Image)owner.FindName("orb")).Source=map;Draw(time);Present();
     timer.Interval=TimeSpan.FromMilliseconds(50);
     timer.Tick+=async delegate{
       if(busy||!motion||!owner.IsActive||owner.WindowState==WindowState.Minimized)return;
       busy=true;
       try{time+=.05;await Task.Run(()=>Draw(time));if(!closed)Present();}
       finally{busy=false;}
     };
     owner.Activated+=delegate{timer.Start();};owner.Deactivated+=delegate{timer.Stop();};
     owner.Closed+=delegate{closed=true;timer.Stop();};
   }
 }
 static Brush Tint(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
 static void Breakdown(Window w,IEnumerable<Item> items){
   var host=(StackPanel)w.FindName("groups");host.Children.Clear();
   var data=items.GroupBy(i=>i.Category).Select(g=>new {Name=g.Key,Bytes=g.Sum(i=>i.bytes)}).OrderByDescending(g=>g.Bytes).ToList();
   long sum=Math.Max(1,data.Sum(g=>g.Bytes));int index=0;
   if(data.Count==0){var msg=new TextBlock{Text="No categories to display",Margin=new Thickness(0,10,0,0),FontSize=13};msg.SetResourceReference(TextBlock.ForegroundProperty,"Muted");host.Children.Add(msg);}
   foreach(var entry in data){
     string name=entry.Name;
     var color=Tint(new[]{"#448BFD","#22C4B4","#9A88EB","#58AFDB"}[index++%4]);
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
