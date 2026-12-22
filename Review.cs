using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
partial class Vault {
 static bool Confirm(Window owner,List<Item> rows,int op,bool demo=false){
   string action=new[]{"Move to Recovery","Restore","Erase permanently"}[op];
   var dlg=new Window{Title="CleanVault  •  "+action,Owner=owner,Width=720,Height=410,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=(Brush)owner.Resources["Side"],Foreground=(Brush)owner.Resources["Ink"]};
   var layout=new DockPanel();dlg.Content=layout;
   var heading=new TextBlock{Text=action+"  •  "+rows.Count+" items  •  "+Size(rows.Sum(x=>x.bytes)),FontSize=21,Margin=new Thickness(0,0,0,10)};
   DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
   var note=new TextBlock{Text=new[]{"Review the original paths. Moving files does not free disk space.","Existing files will never be overwritten.","This destroys the selected recovery copies. You cannot undo it."}[op],TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)};
   DockPanel.SetDock(note,Dock.Top);layout.Children.Add(note);
   var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
   var cancel=new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(20,8,20,8)};
   var accept=new Button{Content=action,Padding=new Thickness(20,8,20,8),Margin=new Thickness(10,0,0,0),Background=op==2?Brushes.Maroon:Brushes.DarkSlateBlue,Foreground=Brushes.White};
   accept.Click+=delegate{dlg.DialogResult=true;};actions.Children.Add(cancel);actions.Children.Add(accept);
   DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
   var paths=new ListBox();foreach(var x in rows){var path=new StackPanel{Margin=new Thickness(5,7,5,7)};path.Children.Add(new TextBlock{Text=x.DisplayName+"     "+x.Size,FontWeight=FontWeights.SemiBold});path.Children.Add(new TextBlock{Text=x.Location,Foreground=(Brush)owner.Resources["Muted"],Margin=new Thickness(0,3,0,0)});paths.Items.Add(path);}layout.Children.Add(paths);StyleDialog(dlg,owner);paths.Background=(Brush)owner.Resources["Card"];paths.Foreground=(Brush)owner.Resources["Ink"];paths.BorderThickness=new Thickness(0);paths.Background=Brushes.Transparent;paths.Padding=new Thickness(7);layout.Children.Remove(paths);layout.Children.Add(Sheet(owner,paths,8));cancel.Style=accept.Style=(Style)owner.FindResource(typeof(Button));cancel.Margin=new Thickness(0,0,10,0);cancel.Background=(Brush)owner.Resources["Card"];cancel.BorderBrush=accept.BorderBrush=(Brush)owner.Resources["Edge"];accept.Background=op==2?Tint("#AD3048"):(Brush)owner.Resources["Blue"];accept.Foreground=Brushes.White;
   layout.Margin=new Thickness(22);dlg.Loaded+=delegate{cancel.Focus();};DialogShell(dlg,owner,layout,demo?"confirmation.png":null);return dlg.ShowDialog()==true;
 }
 static void Celebrate(Window w){
   if(!motion)return;
   var canvas=(Canvas)w.FindName("sparkles");canvas.Children.Clear();
   for(int i=0;i<32;i++){
     double angle=2*Math.PI*i/32,radius=45+(i%5)*10;
     var dot=new Ellipse{Width=4,Height=4,Fill=i%2==0?Brushes.Aquamarine:Brushes.MediumPurple};
     canvas.Children.Add(dot);
     var duration=TimeSpan.FromMilliseconds(550+i*10);
     dot.BeginAnimation(Canvas.LeftProperty,new DoubleAnimation(64,64+radius*Math.Cos(angle),duration));
     dot.BeginAnimation(Canvas.TopProperty,new DoubleAnimation(64,64+radius*Math.Sin(angle),duration));
     var fade=new DoubleAnimation(1,0,duration);fade.Completed+=delegate{canvas.Children.Remove(dot);};
     dot.BeginAnimation(UIElement.OpacityProperty,fade);
   }
 }
}
