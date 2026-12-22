using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;

partial class Vault {
 sealed class VaultField {
   const double Tau=2*Math.PI;
   readonly Window owner;
   readonly Image surface;
   readonly DrawingGroup sky=new DrawingGroup(), frame=new DrawingGroup();
   readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
   readonly Stopwatch clock=Stopwatch.StartNew();
   readonly Pen[] lines=new Pen[34];
   readonly Brush[] flecks=new Brush[6];
   readonly Geometry page=Geometry.Parse("M-8,-11 L3,-11 8,-6 8,11 -8,11 Z M3,-11 V-6 H8 M-4,-2 H4 M-4,2 H4 M-4,6 H1");
   readonly Geometry logo=Geometry.Parse("M 13,-11 A 17,17 0 1 0 13,11 L 7,5 A 9,9 0 1 1 7,-5 Z M2,0 Q9,0 10,-8 Q11,0 19,0 Q11,1 10,8 Q9,1 2,0");
   readonly Geometry check=Geometry.Parse("M-13,0 L-4,9 14,-10");
   readonly Brush core=Glow("#B414113A","#EC070D25");
   readonly Brush sheen=Gradient("#EADEFFFF","#9A76ACFF","#A99174FF");
   readonly Pen thin=Stroke("#6057B2FF",.8),light=Stroke("#DDDAFAFF",1.1),mint=Stroke("#FF6FFBE2",2.7);
   readonly Brush halo=Glow("#A4455AF2","#003032CC");
   readonly Brush spark=Glow("#CF7AEEFF","#00708BFF");
   readonly Brush violet=Glow("#A78F5DFF","#007139DB");
   long amount;double fraction,desired,phase,offset,px,py,tx,ty,last,done=-10;
   bool busy,closed,manual;int action=-1;
   static Pen Stroke(string color,double thick){
     var p=new Pen(Tint(color),thick){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
   }
   static Brush Glow(string a,string b){
     var g=new RadialGradientBrush(((SolidColorBrush)Tint(a)).Color,((SolidColorBrush)Tint(b)).Color);g.Freeze();return g;
   }
   static Brush Gradient(params string[] colors){
     var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.85,1)};
     for(int i=0;i<colors.Length;i++)g.GradientStops.Add(new GradientStop(((SolidColorBrush)Tint(colors[i])).Color,(double)i/(colors.Length-1)));
     g.Freeze();return g;
   }
   static Point Stream(double u,double band,double side){
     double x=u*(side<0?390:320);
     return new Point(side*(65+x),band*(23+80*u)+Math.Sin(u*5+band*.8)*side*47-8);
   }
   void Sky(){
     var rand=new Random(211);
     using(var d=sky.Open()){
       d.DrawRectangle(Brushes.Transparent,null,new Rect(-440,-121,800,242));
       d.DrawEllipse(halo,null,new Point(-6,6),287,180);
       d.DrawEllipse(violet,null,new Point(138,98),300,118);
       d.DrawEllipse(Glow("#5020BAEB","#000977CC"),null,new Point(-200,-65),250,145);
       for(int i=0;i<540;i++){
         double x=rand.NextDouble()*800-440,y=rand.NextDouble()*242-121,r=rand.NextDouble();
         d.DrawEllipse(flecks[i%4],null,new Point(x,y),r*.87,r*.87);
       }
       for(int side=-1;side<=1;side+=2)for(int j=-24;j<=24;j++){
         var path=new StreamGeometry();
         using(var p=path.Open()){
           double band=j/24.0;
           p.BeginFigure(Stream(0,band,side),false,false);
           for(int k=1;k<=66;k++)p.LineTo(Stream(k/66.0,band,side),true,true);
         }
         d.DrawGeometry(null,Stroke(j%6==0?"#4D82C6FF":"#1E8EABFF",j%6==0?.95:.6),path);
       }
     }
     sky.Freeze();
   }
   public VaultField(Window w,bool deterministic){
     owner=w;manual=deterministic;surface=(Image)w.FindName("field");
     for(int i=0;i<34;i++){
       double v=i/33.0;
       var b=new LinearGradientBrush(Color.FromArgb(200,54,(byte)(237-v*90),255),Color.FromArgb(211,(byte)(126+v*105),100,255),18);b.Freeze();
       lines[i]=new Pen(b,.8);lines[i].Freeze();
     }
     int k=0;foreach(var s in new[]{"#52507EA5","#8A98A1FC","#86AEE7FF","#477371C8","#FFC8FAFF","#FFD3B7FF"})flecks[k++]=Tint(s);
     Sky();
     var scene=new DrawingGroup();scene.ClipGeometry=new RectangleGeometry(new Rect(-440,-121,800,242));
          // Rasterize the static streamlines once, without rebuilding the background each tick.
     var backdrop=new DrawingVisual();
     using(var dc=backdrop.RenderOpen()){
       dc.PushTransform(new TranslateTransform(440,121));dc.DrawDrawing(sky);dc.Pop();
     }
     var cache=new System.Windows.Media.Imaging.RenderTargetBitmap(800,242,96,96,PixelFormats.Pbgra32);
     cache.Render(backdrop);cache.Freeze();
     scene.Children.Add(new ImageDrawing(cache,new Rect(-440,-121,800,242)));
     scene.Children.Add(frame);
     surface.Source=new DrawingImage(scene);
     timer.Tick+=delegate{Tick();};
     owner.Activated+=delegate{Sync();};owner.Deactivated+=delegate{timer.Stop();};
     owner.StateChanged+=delegate{Sync();};owner.Closed+=delegate{closed=true;timer.Stop();};
     owner.MouseMove+=(s,e)=>{if(!motion||manual||!owner.IsActive)return;var pt=e.GetPosition(surface);
       tx=Math.Max(-1,Math.Min(1,(pt.X-440)/315));ty=Math.Max(-1,Math.Min(1,(pt.Y-121)/180));};
     owner.MouseLeave+=delegate{tx=ty=0;};
     Draw();Sync();
   }
   public void Sync(){
     if(closed)return;
     timer.Stop();last=clock.Elapsed.TotalSeconds;
     if(motion&&!manual&&owner.IsActive&&owner.WindowState!=WindowState.Minimized){
       timer.Interval=TimeSpan.FromMilliseconds(busy?40:75);timer.Start();
     }else{fraction=desired;px=py=0;Draw();}
   }
   void Tick(){
     var now=clock.Elapsed.TotalSeconds;Advance(Math.Min(.1,now-last));last=now;
   }
   public void Advance(double dt){
     phase+=dt;offset+=dt*(busy?.58:.062);
     double k=1-Math.Exp(-dt*9);
     px+=k*(tx-px);py+=k*(ty-py);fraction+=k*(desired-fraction);
     Draw();
   }
   public void Scanning(){busy=true;desired=fraction=0;action=-1;Sync();if(timer.IsEnabled)Draw();}
   public void Finish(long bytes){amount=bytes;busy=false;desired=fraction=0;Sync();if(timer.IsEnabled)Draw();}
   public void Select(long bytes){
     desired=amount<=0?0:Math.Min(1,(double)bytes/amount);
     if(!timer.IsEnabled&&fraction!=desired){fraction=desired;Draw();}
   }
   public void Complete(int op){if(!motion&&!manual)return;action=op;done=phase;Draw();}
   void Draw(){
     double elapsed=phase-done;
     bool success=action>=0&&elapsed<1.45&&(motion||manual);
     double radius=78+2*Math.Sin(phase*1.4)+3*fraction+(busy?3:0);
     using(var d=frame.Open()){
       d.PushTransform(new TranslateTransform(6*px,5*py));
       for(int i=0;i<94;i++){
         int side=i%2==0?-1:1;double u=1-((i*.618033+offset*(1+i%4*.2))%1);
         double band=Math.Sin(i*31.58);
         var p=Stream(u,band,side);
         if(i%9==0)d.DrawEllipse(spark,null,p,4,4);
         d.DrawEllipse(flecks[i%6],null,p,i%9==0?1.3:.8,i%9==0?1.3:.8);
       }
       for(int i=0;i<6;i++){
         int side=i%2==0?-1:1;double u=1-((i/6.0+offset*.56+.19)%1);
         if(success&&action==1)u=1-u;
         var p=Stream(u,Math.Sin(i*9.1)*.83,side);
         double a=Math.Min(1,Math.Min(u,1-u)*8);
         d.PushOpacity(a*.94);d.PushTransform(new TranslateTransform(p.X,p.Y));
         d.PushTransform(new RotateTransform(12*Math.Sin(phase*.6+i*2.1)));
         double scale=.72+.25*(i%3)*.5;d.PushTransform(new ScaleTransform(scale,scale));
         d.DrawGeometry(sheen,light,page);
         d.Pop();d.Pop();d.Pop();d.Pop();
       }
       var center=new Point(0,0);
       d.DrawEllipse(halo,null,center,129,121);
       d.DrawEllipse(core,thin,center,radius,radius);
       double tilt=.42+.18*Math.Sin(phase*.52)+.22*ty;
       double co=Math.Cos(tilt),si=Math.Sin(tilt);
       for(int i=0;i<34;i++){
         var geo=new StreamGeometry();
         double y=(i-16.5)/17.1,rr=Math.Sqrt(1-y*y);
         using(var p=geo.Open()){
           for(int j=0;j<89;j++){
             double a=j*Tau/88+offset*1.8+px*.29;
             double x=rr*Math.Cos(a),z=rr*Math.Sin(a);
             double wave=.058*Math.Sin(a*3+phase*.77+y*5)+.042*Math.Cos(5*a-y*4-phase*.5);
             double h=y+wave*rr*.60,dist=radius*(1+wave*.53),depth=si*h+co*z;
             double perspective=3.6/(3.75-depth);
             var pos=new Point(dist*x*perspective,dist*(h*co-z*si)*perspective);
             if(j==0)p.BeginFigure(pos,false,false);else p.LineTo(pos,depth>-.12,true);
           }
         }
         d.DrawGeometry(null,lines[i],geo);
       }
       d.DrawEllipse(core,thin,center,31,31);
       if(success){
         d.DrawGeometry(null,mint,check);
         d.PushOpacity(Math.Max(0,1-elapsed/1.45));d.DrawEllipse(null,mint,center,32+elapsed*65,32+elapsed*65);d.Pop();
       }else d.DrawGeometry(Brushes.White,null,logo);
       d.DrawEllipse(null,thin,center,98,98);
       double sweep=busy?.25:fraction;
       if(sweep>.001){
         double start=busy?offset*Tau:-Math.PI/2,end=start+Tau*Math.Min(.9999,sweep);
         var arc=new StreamGeometry();var tip=new Point(98*Math.Cos(end),98*Math.Sin(end));
         using(var p=arc.Open()){p.BeginFigure(new Point(98*Math.Cos(start),98*Math.Sin(start)),false,false);p.ArcTo(tip,new System.Windows.Size(98,98),0,sweep>.5,SweepDirection.Clockwise,true,true);}
         d.DrawGeometry(null,mint,arc);d.DrawEllipse(spark,null,tip,12,12);d.DrawEllipse(Brushes.White,null,tip,3,3);
       }
       d.Pop();
     }
   }
 }
}
