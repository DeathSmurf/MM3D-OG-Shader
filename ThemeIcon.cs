using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

sealed class ThemeIcon {
 const double Distance=34;
 const int Duration=320;
 sealed class Slot {
  public Grid View;public TranslateTransform Motion;public Grid Trails;public BlurEffect Blur;
 }
 readonly Slot sun,moon;
 bool displayedMoon,desiredMoon;int revision;
 public bool Transitioning {get;private set;}
 public bool ShowingMoon {get{return desiredMoon;}}
 public ThemeIcon(Button button,bool dark){
 var viewport=new Grid{Width=32,Height=34,ClipToBounds=true,IsHitTestVisible=false};
 sun=CreateSlot(button,false);moon=CreateSlot(button,true);viewport.Children.Add(sun.View);viewport.Children.Add(moon.View);button.Content=viewport;
 SetTheme(dark,false);button.MouseEnter+=delegate{Hover(true);};button.MouseLeave+=delegate{Hover(false);};
 button.Unloaded+=delegate{MoveTo(desiredMoon,false);};}
 static FrameworkElement Symbol(Button button,bool moon){
 var icon=new Grid{Width=28,Height=28,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 if(moon){var crescent=new Path{Data=new CombinedGeometry(GeometryCombineMode.Exclude,new EllipseGeometry(new Point(14,14),11,11),new EllipseGeometry(new Point(19,9),10,10))};
 crescent.SetBinding(Shape.FillProperty,new Binding("Foreground"){Source=button});icon.Children.Add(crescent);}
 else{var center=new Ellipse{Width=12,Height=12,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};center.SetBinding(Shape.FillProperty,new Binding("Foreground"){Source=button});icon.Children.Add(center);
 var rays=new Path{Data=Geometry.Parse("M14,1 V4 M14,24 V27 M1,14 H4 M24,14 H27 M4.8,4.8 L7,7 M21,21 L23.2,23.2 M4.8,23.2 L7,21 M21,7 L23.2,4.8"),StrokeThickness=2.2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};rays.SetBinding(Shape.StrokeProperty,new Binding("Foreground"){Source=button});icon.Children.Add(rays);}
 return icon;}
 static Slot CreateSlot(Button button,bool moon){
 var slot=new Slot{View=new Grid{Width=32,Height=34},Motion=new TranslateTransform(),Trails=new Grid{Opacity=0},Blur=new BlurEffect{Radius=0,KernelType=KernelType.Gaussian}};
 slot.View.RenderTransform=slot.Motion;slot.View.Effect=slot.Blur;
 for(int i=3;i>=1;i--){var trail=Symbol(button,moon);trail.Opacity=.3/(i*i);trail.RenderTransform=new TranslateTransform(0,i*2);slot.Trails.Children.Add(trail);}
 slot.View.Children.Add(slot.Trails);slot.View.Children.Add(Symbol(button,moon));return slot;}
 public void SetTheme(bool dark,bool animate=true){MoveTo(dark,animate);}
 public void Hover(bool inside){if(inside)MoveTo(!desiredMoon,true);}
 void MoveTo(bool showMoon,bool animate){
 desiredMoon=showMoon;
 if(!animate){revision++;Transitioning=false;displayedMoon=showMoon;Reset(sun,showMoon?Distance:0);Reset(moon,showMoon?0:Distance);return;}
 if(!Transitioning&&displayedMoon!=desiredMoon)Roll();}
 static void Reset(Slot slot,double offset){
 slot.Motion.BeginAnimation(TranslateTransform.YProperty,null);slot.Motion.Y=offset;
 slot.Blur.BeginAnimation(BlurEffect.RadiusProperty,null);slot.Blur.Radius=0;
 slot.Trails.BeginAnimation(UIElement.OpacityProperty,null);slot.Trails.Opacity=0;}
 static DoubleAnimationUsingKeyFrames MotionBlur(double peak){
 var animation=new DoubleAnimationUsingKeyFrames();
 animation.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.Zero)));
 animation.KeyFrames.Add(new LinearDoubleKeyFrame(peak,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90))));
 animation.KeyFrames.Add(new LinearDoubleKeyFrame(peak,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220))));
 animation.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(Duration))));return animation;}
 void Roll(){
 bool next=desiredMoon;int current=++revision;Transitioning=true;
 var outgoing=displayedMoon?moon:sun;var incoming=next?moon:sun;Reset(outgoing,0);Reset(incoming,Distance);
 var ease=new CubicEase{EasingMode=EasingMode.EaseInOut};
 var enter=new DoubleAnimation(Distance,0,TimeSpan.FromMilliseconds(Duration)){EasingFunction=ease};
 enter.Completed+=delegate{if(current!=revision)return;displayedMoon=next;Reset(outgoing,Distance);Reset(incoming,0);Transitioning=false;if(displayedMoon!=desiredMoon)Roll();};
 outgoing.Motion.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,-Distance,TimeSpan.FromMilliseconds(Duration)){EasingFunction=ease});
 foreach(var slot in new[]{outgoing,incoming}){slot.Blur.BeginAnimation(BlurEffect.RadiusProperty,MotionBlur(.7));slot.Trails.BeginAnimation(UIElement.OpacityProperty,MotionBlur(1));}
 incoming.Motion.BeginAnimation(TranslateTransform.YProperty,enter);}
}
