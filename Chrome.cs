using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Interop;
using System.Windows.Automation;

partial class Vault {
 static async System.Threading.Tasks.Task CheckFrame(Window window){
   var controls=(Panel)window.FindName("captionActions");
   if(window.WindowStyle!=WindowStyle.None||controls.Children.Count!=3)throw new InvalidOperationException("Frame");
   var zoom=(Button)controls.Children[1];var minimize=(Button)controls.Children[0];
   if(!WindowChrome.GetIsHitTestVisibleInChrome(zoom)||!WindowChrome.GetIsHitTestVisibleInChrome((Button)window.FindName("scan")))throw new InvalidOperationException("Caption targeting");
   zoom.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await System.Threading.Tasks.Task.Delay(150);
   if(window.WindowState!=WindowState.Maximized)throw new InvalidOperationException("Maximize");
   zoom.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await System.Threading.Tasks.Task.Delay(120);
   if(window.WindowState!=WindowState.Normal)throw new InvalidOperationException("Restore");
   minimize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await System.Threading.Tasks.Task.Delay(120);
   if(window.WindowState!=WindowState.Minimized)throw new InvalidOperationException("Minimize");
   window.WindowState=WindowState.Normal;
   await System.Threading.Tasks.Task.Delay(180);
   ((Button)controls.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 static void EdgeWindow(Window window,Window owner,Panel controls,bool main){
   window.WindowStyle=WindowStyle.None;
   window.ResizeMode=ResizeMode.CanResize;
   window.UseLayoutRounding=true;
   var chrome=new WindowChrome{
     CaptionHeight=main?57:45,
     ResizeBorderThickness=new Thickness(6),
     GlassFrameThickness=new Thickness(0),
     CornerRadius=new CornerRadius(0),
     UseAeroCaptionButtons=false
   };
   WindowChrome.SetWindowChrome(window,chrome);
   if(main){
     foreach(var key in new[]{"scan","dev","apps","recover","history","options"})
       WindowChrome.SetIsHitTestVisibleInChrome((Button)window.FindName(key),true);
   }
   Func<string,string,Action,Button> button=(name,glyph,command)=>{
     var b=new Button{Content=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=13,
       ToolTip=name,Width=37,Height=34,Padding=new Thickness(0),Style=(Style)owner.FindResource(typeof(Button)),
       VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center};
     if(main)b.Foreground=Brushes.White;else b.SetResourceReference(Control.ForegroundProperty,"Ink");
     if(!main&&name=="Close"){b.SetResourceReference(Control.ForegroundProperty,"Danger");b.Background=Tint("#18FF4666");}
     b.Click+=delegate{command();};
     AutomationProperties.SetName(b,name);
     WindowChrome.SetIsHitTestVisibleInChrome(b,true);
     controls.Children.Add(b);return b;
   };
   Button zoom=null;
   if(main){
     button("Minimize","\uE921",()=>window.WindowState=WindowState.Minimized);
     zoom=button("Maximize","\uE922",()=>window.WindowState=window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);
   }
   button("Close","\uE8BB",()=>window.Close());
   window.StateChanged+=delegate{
     bool large=window.WindowState==WindowState.Maximized;
     var frame=SystemParameters.WindowResizeBorderThickness;
     double size=Math.Max(7,frame.Left+4);
     ((FrameworkElement)window.Content).Margin=large?new Thickness(size):new Thickness(0);
     if(zoom!=null){zoom.Content=large?"\uE923":"\uE922";zoom.ToolTip=large?"Restore":"Maximize";AutomationProperties.SetName(zoom,(string)zoom.ToolTip);}
   };
   window.SourceInitialized+=delegate{
     try{var handle=new WindowInteropHelper(window).Handle;
       int square=1,none=unchecked((int)0xFFFFFFFE);
       DwmSetWindowAttribute(handle,33,ref square,4);
       DwmSetWindowAttribute(handle,34,ref none,4);
     }catch(EntryPointNotFoundException){}
   };
 }
}
