using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Vault {
 sealed class VaultField {
   const int W=800,H=242;
   readonly Window owner;
   readonly bool preview;
   readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
   readonly Stopwatch clock=new Stopwatch();
   readonly WriteableBitmap display=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
   readonly int[] pixels=new int[W*H];
   readonly int[] scratch=new int[W*H];
   readonly Int32Rect bounds=new Int32Rect(0,0,W,H);
   readonly GifBitmapDecoder gif;
   readonly List<int> starts=new List<int>();
   int duration,current=-1;
   bool closed;
   public VaultField(Window window,bool sample){
     owner=window;preview=sample;
     var resource=Application.GetResourceStream(new Uri("pack://application:,,,/vaultstream.gif"));
     using(var s=resource.Stream)gif=new GifBitmapDecoder(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
     foreach(var frame in gif.Frames){
       if(frame.PixelWidth!=W||frame.PixelHeight!=H)throw new InvalidOperationException("Expected full-size GIF frames");
       var data=(BitmapMetadata)frame.Metadata;
       starts.Add(duration);
       duration+=Math.Max(20,10*Convert.ToInt32(data.GetQuery("/grctlext/Delay")));
     }
     ((Image)window.FindName("field")).Source=display;
     Paint(0);
     timer.Tick+=delegate{Paint((int)(clock.ElapsedMilliseconds%duration));};
     window.Activated+=delegate{Sync();};window.Deactivated+=delegate{Pause();};
     window.StateChanged+=delegate{Sync();};window.Closed+=delegate{closed=true;Pause();};
     Sync();
   }
   void Pause(){timer.Stop();clock.Stop();}
   public void Sync(){
     Pause();
     if(closed||preview||!motion||!owner.IsActive||owner.WindowState==WindowState.Minimized)return;
     clock.Start();Paint((int)(clock.ElapsedMilliseconds%duration));
   }
   public void Sample(int ms){if(preview)Paint(ms%duration);}
   void Paint(int ms){
     int target=starts.BinarySearch(ms);if(target<0)target=~target-1;
     if(target<current)current=-1;
     if(current!=target){
       // This GIF stores only changing pixels after its first opaque frame.
       while(current<target){
         var frame=gif.Frames[++current];
         var source=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);
         source.CopyPixels(scratch,W*4,0);
         for(int i=0;i<scratch.Length;i++)if(scratch[i]!=0)pixels[i]=scratch[i];
       }
       display.WritePixels(bounds,pixels,W*4,0);
     }
     int next=target+1<starts.Count?starts[target+1]:duration;
     timer.Interval=TimeSpan.FromMilliseconds(Math.Max(5,next-ms));
   }
 }
}
