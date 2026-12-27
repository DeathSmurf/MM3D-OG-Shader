using System;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Windows.Data;

sealed class ThemePalette {
 public readonly ResourceDictionary Resources=new ResourceDictionary();
 public bool Dark {get;private set;}
 public bool Transitioning {get;private set;}
 sealed class ColorSource:DependencyObject {
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(Color),typeof(ColorSource));
 public Color Value {get{return (Color)GetValue(ValueProperty);}set{SetValue(ValueProperty,value);}}
 }
 readonly Dictionary<string,ColorSource> sources=new Dictionary<string,ColorSource>();
 readonly Dictionary<string,Color> targets=new Dictionary<string,Color>();int revision;
 static readonly string[] colors={
 "PrimaryText|#F4F4F5|#25282E",
 "ButtonText|#FFFFFF|#292D34",
 "WindowSurface|#1B1C20|#F4F3EF",
 "WindowBorder|#5A5B5F|#B5B7BB",
 "HeaderSurface|#202125|#FCFBF8",
 "CardSurface|#222327|#FFFFFF",
 "CardBorder|#47484B|#D5D4CF",
 "ButtonSurface|#36373B|#ECEAE5",
 "ButtonBorder|#78797C|#A9AAA8",
 "LanguageSurface|#2D2E33|#FFFFFF",
 "LanguageBorder|#56575D|#BDBEBB",
 "FieldBorder|#848487|#A3A5A8",
 "PresetSurface|#2B2C30|#FAF9F6",
 "PresetBorder|#7B7B7E|#ABADA9",
 "Divider|#505156|#D5D4CF",
 "FooterSurface|#232428|#F9F8F4",
 "FooterBorder|#68696C|#C9C8C3",
 "MutedText|#ABADB5|#60656E",
 "SecondaryText|#B5B6BC|#666A70",
 "SectionAccent|#FFDA86|#9B5B00",
 "IconAccent|#FFE4A0|#A96B08",
 "GlobeAccent|#FFD074|#A96900",
 "SunAccent|#FFBD49|#C07800",
 "MenuSurface|#26272C|#FFFFFF",
 "MenuBorder|#55565B|#BDBEBB",
 "MenuText|#EEEEF0|#25282E",
 "MenuHover|#404147|#EEECE7",
 "MenuSelected|#493C2A|#FFF0D4",
 "MenuSelectedText|#FFCD77|#8D5200",
 "MenuTick|#FFCB69|#8D5200",
 "AccentHalo|#473923|#FFE8BC",
 "AccentIcon|#FFC363|#A65E00",
 "TooltipSurface|#2D2E33|#FFFCF5",
 "TooltipBorder|#F5B343|#BD7B15",
 "LockVeil|#73111418|#73E9E7E0",
 "LockSurface|#F424252A|#F4FFFFFF",
 "LockBorder|#66615A|#CBC4B7",
 "LockTitle|#FFCF7A|#925400",
 "LockText|#F2F2F4|#292D34",
 "ProgressTrack|#393A40|#DCDAD5"
 };
 public ThemePalette(bool dark){Set(dark);}
 public Color Target(string name){return targets[name];}
 public void Set(bool dark,bool animate=false){
 Dark=dark;int current=++revision;Transitioning=animate;bool completionAdded=false;
 foreach(var line in colors){var fields=line.Split('|');Color color=(Color)ColorConverter.ConvertFromString(fields[dark?1:2]);targets[fields[0]]=color;
 var brush=Resources[fields[0]] as SolidColorBrush;
 if(brush==null){var source=new ColorSource{Value=color};sources[fields[0]]=source;brush=new SolidColorBrush();
 BindingOperations.SetBinding(brush,SolidColorBrush.ColorProperty,new Binding("Value"){Source=source});Resources[fields[0]]=brush;continue;}
 // Preserve resource identity so DynamicResource users do not rebuild their references.
 Color from=brush.Color;brush.BeginAnimation(SolidColorBrush.ColorProperty,null);sources[fields[0]].Value=color;
 if(animate&&from!=color){
 var fade=new ColorAnimation(from,color,TimeSpan.FromMilliseconds(280)){FillBehavior=FillBehavior.Stop,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut}};
 bool completesTransition=!completionAdded;completionAdded=true;
 fade.Completed+=delegate{if(current!=revision)return;brush.BeginAnimation(SolidColorBrush.ColorProperty,null);if(completesTransition)Transitioning=false;};
 brush.BeginAnimation(SolidColorBrush.ColorProperty,fade);}
 }
 if(!completionAdded)Transitioning=false;}
 public static bool WindowsDark(){
 try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){
 object value=key==null?null:key.GetValue("AppsUseLightTheme");return !(value is int)||(int)value!=1;}}
 catch(IOException){return true;}catch(UnauthorizedAccessException){return true;}catch(SecurityException){return true;}}
}
