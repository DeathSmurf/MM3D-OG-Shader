using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Win32;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Data;

partial class App {
 ContextMenu menu;Window w;Engine e;bool busy,locked,languageChanging;int languageRevision;
 public const string HenrikoPatreonUrl="https://www.patreon.com/cw/henrikomagnifico";
 public const string HenrikoWebsiteUrl="https://www.henrikomagnifico.com/texture-packs";
 TextBlock henrikoSubtitle;Button henrikoPatreon,henrikoWebsite;
 readonly string languageFile;
 readonly Func<bool> gameRunning;
 readonly Action<string> openLink;
 readonly Func<bool> windowsDark;
 ThemePalette palette;ThemeIcon themeIcon;bool manualTheme;
 readonly System.Collections.Generic.Dictionary<Button,SolidColorBrush> linkBrushes=new System.Collections.Generic.Dictionary<Button,SolidColorBrush>();
 App(string languageFile=null,Func<bool> gameRunning=null,Action<string> openLink=null,Func<bool> windowsDark=null){this.languageFile=languageFile??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MM3D OG-Shader","language.txt");this.gameRunning=gameRunning??GameActivity.IsRunning;this.openLink=openLink??OpenExternalLink;this.windowsDark=windowsDark??ThemePalette.WindowsDark;}
 void ApplyTheme(bool dark){
 palette.Set(dark,true);themeIcon.SetTheme(dark);foreach(var button in new[]{henrikoPatreon,henrikoWebsite})if(button!=null)LinkColor(button,true,280);UpdateThemeName();}
 void UpdateThemeName(){if(t!=null)System.Windows.Automation.AutomationProperties.SetName(B("theme"),t[palette.Dark?42:43]);}
 void LinkColor(Button button,bool animate,int duration=180){
 Color target=palette.Target(button.IsMouseOver||button.IsKeyboardFocused?"AccentIcon":"PrimaryText");
 SolidColorBrush brush;
 if(!linkBrushes.TryGetValue(button,out brush)){brush=new SolidColorBrush(target);linkBrushes[button]=brush;button.Foreground=brush;}
 Color from=brush.Color;brush.BeginAnimation(SolidColorBrush.ColorProperty,null);brush.Color=target;
 if(animate&&from!=target){var fade=new ColorAnimation(from,target,TimeSpan.FromMilliseconds(duration)){FillBehavior=FillBehavior.Stop};
 fade.Completed+=delegate{brush.BeginAnimation(SolidColorBrush.ColorProperty,null);};brush.BeginAnimation(SolidColorBrush.ColorProperty,fade);}}
 static void OpenExternalLink(string url){Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
 void LoadLanguage(){
 t=strings[0];
 try{if(File.Exists(languageFile)){string saved=File.ReadAllText(languageFile).Trim();t=strings.FirstOrDefault(l=>l[0]==saved)??strings[0];}}
 catch(IOException ex){Debug.WriteLine(ex);}catch(UnauthorizedAccessException ex){Debug.WriteLine(ex);}}
 void SelectLanguage(string[] language){
 try{Directory.CreateDirectory(Path.GetDirectoryName(languageFile));File.WriteAllText(languageFile,language[0]);}
 catch(IOException ex){Debug.WriteLine(ex);}catch(UnauthorizedAccessException ex){Debug.WriteLine(ex);}
 if(!languageChanging&&t==language)return;
 int revision=++languageRevision;
 if(!w.IsLoaded){t=language;Render();return;}
 languageChanging=true;var targets=LanguageElements().ToArray();
 for(int i=0;i<targets.Length;i++){
 var fade=new DoubleAnimation(targets[i].Opacity,0,TimeSpan.FromMilliseconds(140)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut}};
 if(i==0)fade.Completed+=delegate{
 if(revision!=languageRevision)return;t=language;Render();
 for(int j=0;j<targets.Length;j++){
 var appear=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(220)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut}};
 if(j==0)appear.Completed+=delegate{if(revision!=languageRevision)return;foreach(var target in targets)target.BeginAnimation(UIElement.OpacityProperty,null);languageChanging=false;};
 targets[j].BeginAnimation(UIElement.OpacityProperty,appear);}};
 targets[i].BeginAnimation(UIElement.OpacityProperty,fade);}}
 System.Collections.Generic.IEnumerable<UIElement> LanguageElements(){
 foreach(string name in new[]{"languageName","title","settings","presetLabel","keyLabel","tested","operation","status","lockTitle","lockText"})yield return L(name);
 foreach(var label in names.Concat(states).Concat(new[]{henrikoSubtitle}))yield return label;
 foreach(var button in new[]{B("browse"),B("select"),actions[0],actions[2]}){
 button.ApplyTemplate();var caption=button.Template.FindName("buttonCaption",button) as UIElement;if(caption!=null)yield return caption;}}
 readonly DispatcherTimer watch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
 bool Blocked(){
 if(!gameRunning())return false;
 if(!locked)LockScreen();return true;}
 void Watch(){if(!manualTheme){bool dark=windowsDark();if(dark!=palette.Dark)ApplyTheme(dark);}if(!Blocked()&&locked)UnlockScreen();}
 static DoubleAnimation Fade(double from,double to){return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(380)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut}};}
 void LockScreen(){
 locked=true;timer.Stop();menu.IsOpen=false;foreach(var badge in Indicators())Mark(badge,false);
 var body=(FrameworkElement)w.FindName("workspace");
 var blur=body.Effect as BlurEffect;if(blur==null){blur=new BlurEffect{Radius=0,KernelType=KernelType.Gaussian};body.Effect=blur;}
 body.IsEnabled=false;blur.BeginAnimation(BlurEffect.RadiusProperty,Fade(blur.Radius,10));
 B("lang").IsEnabled=true;
 L("lockTitle").Text=t[31];L("lockText").Text=t[32];
 var screen=(FrameworkElement)w.FindName("lockScreen");screen.IsHitTestVisible=true;screen.Visibility=Visibility.Visible;screen.BeginAnimation(UIElement.OpacityProperty,Fade(screen.Opacity,1));
 B("close").Focus();}
 void UnlockScreen(){
 locked=false;RenderIndicators();var body=(FrameworkElement)w.FindName("workspace");body.IsEnabled=true;
 var blur=body.Effect as BlurEffect;if(blur!=null){var animation=Fade(blur.Radius,0);animation.Completed+=delegate{if(!locked)body.Effect=null;};blur.BeginAnimation(BlurEffect.RadiusProperty,animation);}
 var screen=(FrameworkElement)w.FindName("lockScreen");screen.IsHitTestVisible=false;
 var fade=Fade(screen.Opacity,0);fade.Completed+=delegate{if(!locked)screen.Visibility=Visibility.Collapsed;};screen.BeginAnimation(UIElement.OpacityProperty,fade);
 path.IsEnabled=B("browse").IsEnabled=!busy;if(!busy){Disable();OperationInfo(t[17]);timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(650);timer.Start();}}
 string[][] strings=Engine.Str("languages.txt").Trim().Split('\n').Select(l=>l.Trim().Split('|')).ToArray();
 string[] t;
 TextBlock[] names=new TextBlock[3],states=new TextBlock[3],checks=new TextBlock[3]; Button[] actions=new Button[3];
 Button B(string n){return (Button)w.FindName(n);}
 TextBlock L(string n){return (TextBlock)w.FindName(n);}
 TextBox path;DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(380)};
 static Brush C(string c){return (Brush)new BrushConverter().ConvertFromString(c);}
 void Mark(TextBlock b,bool ok,bool modified=false,bool optional=false){b.Text=locked?"":optional?"−":ok?"✓":"×"; b.FontFamily=new FontFamily("Segoe UI Symbol"); b.FontSize=15;b.FontWeight=FontWeights.Bold;b.TextAlignment=TextAlignment.Center;b.Foreground=Brushes.White;b.Height=22;b.Width=22;var g=new GeometryDrawing(C(locked?"#515359":modified||optional?"#A46B17":ok?"#32762C":"#B03230"),new Pen(C(locked?"#898B91":modified||optional?"#FFCB6F":ok?"#93E971":"#FF746A"),1.5),new EllipseGeometry(new Point(11,11),10,10));b.Background=new DrawingBrush(g);}
 System.Collections.Generic.IEnumerable<TextBlock> Indicators(){return checks.Concat(new[]{L("valid"),L("presetOk"),L("dot")});}
 void RenderIndicators(){
 Mark(L("valid"),e.valid);Mark(L("presetOk"),e.preset!=PresetKind.Missing,e.preset==PresetKind.Modified);
 var values=new[]{e.rs,e.hen,e.installed};for(int i=0;i<3;i++)Mark(checks[i],values[i],false,i==1&&!values[i]);RenderReadiness();}
 void RenderReadiness(){
 bool ready=e.valid&&e.rs&&e.installed&&e.selected&&e.preset!=PresetKind.Missing;
 Mark(L("dot"),ready,false,!ready);L("status").Text=t[ready?15:16];L("status").ToolTip=HelpTip(L("status").Text);}
 static void Accent(Button b,bool on){
 if(on){b.Background=C("#F5B343");b.BorderBrush=C("#FFD77F");b.Foreground=Brushes.Black;}
 else{b.SetResourceReference(Control.BackgroundProperty,"ButtonSurface");b.SetResourceReference(Control.BorderBrushProperty,"ButtonBorder");b.SetResourceReference(Control.ForegroundProperty,"ButtonText");}b.FontWeight=FontWeights.SemiBold;}
 static TextBlock Label(DockPanel p,double width){var b=new TextBlock{VerticalAlignment=VerticalAlignment.Center};var view=new Viewbox{Width=width,Height=33,StretchDirection=StretchDirection.DownOnly,Child=b,HorizontalAlignment=HorizontalAlignment.Left};p.Children.Add(view);return b;}
 ToolTip HelpTip(string content){
 var tip=new ToolTip{Style=(Style)w.FindResource("AppTooltip"),Content=content};
 tip.Resources.MergedDictionaries.Add(palette.Resources);
 tip.Opened+=delegate{tip.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});};return tip;}
 Button HenrikoLink(string url,bool patreon){
 var glyph=new System.Windows.Shapes.Path{Width=20,Height=20,Stretch=Stretch.Uniform};
 if(patreon)glyph.Data=Geometry.Parse("M2,2 H6 V24 H2 Z M24,9 A8,8 0 1 1 8,9 A8,8 0 1 1 24,9 Z");
 else{glyph.Data=Geometry.Parse("M10,1 A9,9 0 1 1 9.99,1 Z M10,1 C4.8,4.5 4.8,15.5 10,19 C15.2,15.5 15.2,4.5 10,1 M1,10 H19");glyph.StrokeThickness=1.4;}
 var button=new Button{Width=36,Height=32,Margin=new Thickness(24,0,0,0),Content=glyph,Style=(Style)w.FindResource("HenrikoLink"),ToolTip=HelpTip("")};
 glyph.SetBinding(patreon?System.Windows.Shapes.Shape.FillProperty:System.Windows.Shapes.Shape.StrokeProperty,new Binding("Foreground"){Source=button});
 button.MouseEnter+=delegate{LinkColor(button,true);};button.MouseLeave+=delegate{LinkColor(button,true);};
 button.GotKeyboardFocus+=delegate{LinkColor(button,true);};button.LostKeyboardFocus+=delegate{LinkColor(button,true);};LinkColor(button,false);
 button.Click+=delegate{try{openLink(url);}catch(Exception error){MessageBox.Show(w,error.Message,w.Title,MessageBoxButton.OK,MessageBoxImage.Warning);}};return button;}
 void Build(){
 w=(Window)XamlReader.Parse(Engine.Str("window.xaml"));path=(TextBox)w.FindName("path");
 palette=new ThemePalette(windowsDark());w.Resources.MergedDictionaries.Add(palette.Resources);
 themeIcon=new ThemeIcon(B("theme"),palette.Dark);
 B("theme").Click+=delegate{manualTheme=true;ApplyTheme(!palette.Dark);};
 var header=(Border)w.FindName("header");header.MouseLeftButtonDown+=(o,a)=>{if(a.LeftButton==System.Windows.Input.MouseButtonState.Pressed)w.DragMove();};
 B("close").Click+=delegate{w.Close();};B("mini").Click+=delegate{w.WindowState=WindowState.Minimized;};w.Closing+=(o,a)=>a.Cancel=busy;
 var rows=(Panel)w.FindName("rows");
 for(int i=0;i<3;i++){
 var p=new DockPanel{LastChildFill=false,Margin=new Thickness(12,0,6,0)};
 var row=new Border{Child=p,BorderThickness=new Thickness(0,0,0,i==2?0:1)};row.SetResourceReference(Border.BorderBrushProperty,"Divider");rows.Children.Add(row);
 var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(new[]{"M2,3H28V17H2Z M14,17V23 M8,23H19 M25,18A5,5 0 1 0 25.1,18 M25,15V20 M25,26V30 M17,23H22 M28,23H33","M1,9L16,2 31,9 16,16Z M1,15L16,22 31,15 M1,21L16,28 31,21","M16,6A10,10 0 1 1 15.99,6 M16,6V26 M16,0V4 M16,28V32 M0,16H4 M28,16H32 M5,5L8,8 M24,24L27,27 M5,27L8,24 M24,8L27,5"}[i]),Stroke=C("#FFE4A0"),StrokeThickness=2,Width=34,Height=34,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,26,0)};
 icon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"IconAccent");p.Children.Add(icon);TextBlock n;
 if(i==1){
 var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};n=new TextBlock();
 henrikoSubtitle=new TextBlock{FontSize=11,Margin=new Thickness(0,1,0,0)};henrikoSubtitle.SetResourceReference(TextBlock.ForegroundProperty,"SecondaryText");
 labels.Children.Add(n);labels.Children.Add(henrikoSubtitle);p.Children.Add(new Viewbox{Width=285,Height=42,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Child=labels});}
 else n=Label(p,285);
 names[i]=n;n.FontWeight=FontWeights.SemiBold;n.FontSize=17;n.MinWidth=280;
 checks[i]=new TextBlock{Margin=new Thickness(8,0,8,0),Width=38,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center};p.Children.Add(checks[i]);states[i]=Label(p,150);states[i].MinWidth=145;
 if(i!=1){int j=i;var a=actions[i]=new Button{Width=136,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(a,Dock.Right);p.Children.Add(a);a.Click+=delegate{Run(j==0?"rs":"tex");};}
 else{var links=new StackPanel{Orientation=Orientation.Horizontal,Width=136,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(links,Dock.Right);p.Children.Add(links);links.Children.Add(henrikoPatreon=HenrikoLink(HenrikoPatreonUrl,true));links.Children.Add(henrikoWebsite=HenrikoLink(HenrikoWebsiteUrl,false));}
 }
 menu=new ContextMenu{Style=(Style)w.FindResource("LanguageList"),VerticalOffset=5};
 menu.Resources.MergedDictionaries.Add(palette.Resources);
 foreach(var line in strings){var l=line;var item=new MenuItem{Header=line[0],Style=(Style)w.FindResource("LanguageItem")};item.Click+=delegate{SelectLanguage(l);};menu.Items.Add(item);}
 B("lang").Click+=delegate{foreach(MenuItem opt in menu.Items)opt.IsChecked=(string)opt.Header==t[0];menu.PlacementTarget=B("lang");menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;};
 B("browse").Click+=delegate{var d=new OpenFileDialog{Filter="Project Kafei|Project Kafei.exe"};if(d.ShowDialog(w)==true)path.Text=Path.GetDirectoryName(d.FileName);};
 foreach(string n in new[]{"select","reset","eight","home"}){string v=n;B(v).Click+=delegate{Run(v);};}
 B("reset").ToolTip=HelpTip("");
 LoadLanguage();path.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Project Kafei");
 timer.Tick+=delegate{timer.Stop();Scan();};path.TextChanged+=delegate{timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(380);Disable();timer.Start();};
 w.Activated+=delegate{if(!busy&&w.IsLoaded&&!timer.IsEnabled)Scan();};
 w.Width=Math.Min(810,SystemParameters.WorkArea.Width);w.Height=Math.Min(606,SystemParameters.WorkArea.Height);
 watch.Tick+=delegate{Watch();};w.Closed+=delegate{watch.Stop();timer.Stop();languageRevision++;};
 if(Blocked()){e=new Engine("");Render();}
 else Scan();watch.Start();}
 void Disable(){foreach(var b in new[]{actions[0],actions[2],B("eight"),B("home"),B("select"),B("reset")})b.IsEnabled=false;}
 void Progress(int n){L("percent").Text=n+"%";((Border)w.FindName("fill")).Width=7.62*n;}
 void OperationInfo(string text){L("operation").Text=text;L("operation").ToolTip=HelpTip(text);}
 void Scan(){if(Blocked())return;try{e=new Engine(path.Text);Render();}catch(Exception ex){
 int code=ex.HResult&0xFFFF;bool sharing=ex is IOException&&(code==32||code==33||code==2||code==3);
 if(e==null||!e.Matches(path.Text))e=new Engine("");
 Render();Disable();OperationInfo(sharing?t[17]:ex.Message);L("operation").ToolTip=HelpTip(ex.Message);
 if(sharing){timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(700);timer.Start();}}}
 void Render(){
 UpdateThemeName();
 L("lockTitle").Text=t[31];L("lockText").Text=t[32];
 ((ToolTip)B("reset").ToolTip).Content=t[33];System.Windows.Automation.AutomationProperties.SetName(B("reset"),t[33]);L("tested").Text=t[34];
 henrikoSubtitle.Text=t[38];((ToolTip)henrikoPatreon.ToolTip).Content=t[40];((ToolTip)henrikoWebsite.ToolTip).Content=t[41];System.Windows.Automation.AutomationProperties.SetName(henrikoPatreon,t[40]);System.Windows.Automation.AutomationProperties.SetName(henrikoWebsite,t[41]);
 w.Title=L("title").Text="MM3D "+t[1];L("languageName").Text=t[0];B("browse").Content=t[2];L("settings").Text=t[10];L("presetLabel").Text=t[11];L("keyLabel").Text=t[12];B("select").Content=t[e.preset==PresetKind.Missing?8:30];
 bool ok=e.valid;L("presetOk").ToolTip=HelpTip(t[e.preset==PresetKind.Original?35:e.preset==PresetKind.Modified?36:37]);var vals=new[]{e.rs,e.hen,e.installed};
 for(int i=0;i<3;i++){names[i].Text=new[]{"ReShade",t[3],t[28]}[i];states[i].Text=i==1&&!e.hen?t[39]:i==2&&e.partial?t[21]:t[vals[i]?(i==1?5:4):(i==1?7:6)];if(i!=1){bool remove=i==0?e.rs:e.managed;actions[i].Content=i==2&&e.external?t[26]:i==2?t[remove?30:29]:t[remove?9:8];Accent(actions[i],!remove&&i==2);}}
 actions[0].IsEnabled=B("reset").IsEnabled=B("select").IsEnabled=ok;actions[2].IsEnabled=ok&&e.id!=null&&!e.external;
 B("eight").IsEnabled=B("home").IsEnabled=ok&&e.rs;
 Accent(B("eight"),e.key==56);Accent(B("home"),e.key==36);
 OperationInfo(ok?t[14]:t[17]);Progress(ok?100:0);RenderIndicators();if(busy||timer.IsEnabled)Disable();}
 async void Run(string mode){
 if(busy||locked||timer.IsEnabled||Blocked())return;busy=true;Disable();path.IsEnabled=B("browse").IsEnabled=B("lang").IsEnabled=false;
 try{
 if(Blocked())return;
 var x=new Engine(path.Text);if(!x.valid||x.rs!=e.rs||x.id!=e.id||x.managed!=e.managed||x.external!=e.external||mode=="select"&&x.preset!=e.preset){Scan();return;}
 bool rs=mode=="rs",tex=mode=="tex",reset=mode=="reset",removePreset=mode=="select"&&x.preset!=PresetKind.Missing;var label=rs||tex?(rs?t[x.rs?9:8]:t[x.managed?30:29])+" · "+(rs?"ReShade":t[28]):reset?t[33]+" · LightingTweaks.ini":mode=="select"?t[removePreset?30:8]+" · LightingTweaks.ini":"KeyOverlay • "+(mode=="eight"?"8":"Home");
 if((rs||tex)&&MessageBox.Show(w,label+"\n"+(rs?t[20]+"\n"+x.exe+"\n"+(x.rs?"":t[27]+"\n"):"")+t[22]+" → "+x.store+"\n\n"+t[25],w.Title,MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
 if(Blocked())return;OperationInfo(label);Progress(0);
 int last=-1;x.progress=(a,b)=>{int v=a*99/b;if(v!=last){last=v;w.Dispatcher.Invoke(()=>Progress(v));}};
 if(rs)L("percent").Text="Vulkan";
 await Task.Run(()=>{if(rs)x.Setup();else if(tex)x.Textures();else if(reset)x.ResetPreset();else if(removePreset)x.RemovePreset();else x.Set(mode=="select"?0:mode=="eight"?56:36);});
 Scan();bool done=rs?e.rs!=x.rs:tex?x.managed?!e.managed:e.installed:reset?File.ReadAllBytes(Path.Combine(x.root,"LightingTweaks.ini")).SequenceEqual(Engine.Bytes("LightingTweaks.ini")):mode=="select"?removePreset?e.preset==PresetKind.Missing:e.preset!=PresetKind.Missing:e.key==(mode=="eight"?56:36);OperationInfo(done?t[24]:t[21]+" · "+label);
 }catch(Exception err){Scan();OperationInfo(err.Message);MessageBox.Show(w,err.Message,w.Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
 finally{busy=false;path.IsEnabled=B("browse").IsEnabled=!locked;B("lang").IsEnabled=true;string msg=L("operation").Text;object tip=L("operation").ToolTip;Render();if(timer.IsEnabled)Disable();L("operation").Text=msg;L("operation").ToolTip=tip;}}
 [STAThread]static void Main(string[] args){try{if(args.Length>0&&args[0]=="--test-editing"){TestEditing(64);return;}if(args.Length>0&&args[0]=="--test-large-editing"){TestEditing(512);return;}if(args.Length>0&&args[0]=="--test-configuration"){TestConfiguration();return;}if(args.Length>0&&args[0]=="--test-memory"){TestMemory();return;}if(args.Length>0&&args[0]=="--test-theme"){TestThemes();return;}if(args.Length>0&&args[0]=="--test-ui"){TestV11();return;}if(args.Length>0&&args[0]=="--test-resources"){Tests.Resources();return;}if(args.Length>0&&args[0]=="--test-language"){TestLanguage();return;}var app=new App();app.Build();if(args.Length>0&&args[0]=="--test"){app.Test();return;}new Application().Run(app.w);}catch(Exception ex){if(args.Length>0){File.WriteAllText("error.txt",ex.ToString());Environment.ExitCode=1;}else MessageBox.Show(ex.Message);}}
 static void CheckTheme(App app,bool dark,bool? moon=null){
 PumpUntil(()=>!app.palette.Transitioning&&!app.themeIcon.Transitioning);app.w.UpdateLayout();
 if(app.palette.Dark!=dark||app.palette.Transitioning||app.themeIcon.Transitioning||app.themeIcon.ShowingMoon!=(moon??dark)||((SolidColorBrush)((Border)app.w.FindName("shell")).Background).Color!=((SolidColorBrush)C(dark?"#1B1C20":"#F4F3EF")).Color||((SolidColorBrush)app.path.Foreground).Color!=((SolidColorBrush)C(dark?"#F4F4F5":"#25282E")).Color)throw new Exception("Theme did not settle on the requested palette and symbol");}
 static void TestThemes(){
 var folder=Path.Combine(Path.GetTempPath(),"MM3D-theme-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 bool windowsDark=false,running=false;var app=new App(Path.Combine(folder,"language.txt"),()=>running,null,()=>windowsDark);App reopened=null;
 try{
 app.Build();app.w.WindowStartupLocation=WindowStartupLocation.Manual;app.w.Left=-10000;app.w.Top=-10000;app.w.Show();app.w.UpdateLayout();CheckTheme(app,false);
 app.t=app.strings[0];app.Render();app.w.UpdateLayout();Capture(app.w,"v2.0-light-preview.png");
 app.themeIcon.Hover(true);Pump(150);Capture(app.w,"v2.0-icon-moving-up.png");
 if(app.palette.Dark||!app.themeIcon.Transitioning||!app.themeIcon.ShowingMoon)throw new Exception("Hover must animate toward the moon without changing the light theme");
 app.themeIcon.Hover(false);CheckTheme(app,false,true);Capture(app.w,"v2.0-light-theme-hover.png");
 app.Watch();app.Render();CheckTheme(app,false,true);
 app.themeIcon.Hover(true);Pump(70);app.themeIcon.Hover(false);app.themeIcon.Hover(true);app.themeIcon.Hover(false);app.themeIcon.Hover(true);app.themeIcon.Hover(false);CheckTheme(app,false);
 app.B("lang").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));app.menu.UpdateLayout();
 var menuFace=(Border)app.menu.Template.FindName("languageMenuFace",app.menu);
 if(((SolidColorBrush)menuFace.Background).Color!=app.palette.Target("MenuSurface"))throw new Exception("Language popup must follow the light theme");
 var menuImage=new RenderTargetBitmap(180,410,96,96,PixelFormats.Pbgra32);menuImage.Render(app.menu);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(menuImage));using(var output=File.Create("v2.0-light-languages.png"))encoder.Save(output);app.menu.IsOpen=false;
 var tip=(ToolTip)app.B("reset").ToolTip;tip.ApplyTemplate();var tipFace=(Border)tip.Template.FindName("tooltipFace",tip);
 if(((SolidColorBrush)tipFace.Background).Color!=app.palette.Target("TooltipSurface"))throw new Exception("Tooltips must follow the light theme");
 windowsDark=true;app.Watch();if(!app.palette.Transitioning)throw new Exception("Windows theme changes must animate");Pump(100);
 Color halfway=((SolidColorBrush)((Border)app.w.FindName("shell")).Background).Color;
 if(halfway==((SolidColorBrush)C("#F4F3EF")).Color||halfway==((SolidColorBrush)C("#1B1C20")).Color)throw new Exception("Theme colors must change gradually");
 CheckTheme(app,true);if(((SolidColorBrush)tipFace.Background).Color!=app.palette.Target("TooltipSurface")||((SolidColorBrush)menuFace.Background).Color!=app.palette.Target("MenuSurface"))throw new Exception("Existing popups must update with the theme");
 app.themeIcon.Hover(true);PumpUntil(()=>!app.themeIcon.Transitioning);app.themeIcon.Hover(false);app.Watch();app.Render();CheckTheme(app,true,false);Capture(app.w,"v2.0-dark-theme-hover.png");
 app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(70);app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));CheckTheme(app,true);
 windowsDark=false;app.Watch();CheckTheme(app,true);
 reopened=new App(Path.Combine(folder,"restart-language.txt"),()=>false,null,()=>windowsDark);reopened.Build();if(reopened.palette.Dark)throw new Exception("A new session must detect the current Windows theme");reopened.w.Close();reopened=null;
 running=true;app.Watch();if(!app.locked||!app.B("theme").IsEnabled)throw new Exception("The theme button must remain available during the ROM lock");
 app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));CheckTheme(app,false);CheckNeutral(app);
 foreach(var language in app.strings){app.t=language;app.Render();if(System.Windows.Automation.AutomationProperties.GetName(app.B("theme"))!=language[43])throw new Exception("Localized theme action: "+language[0]);CheckNeutral(app);}
 app.t=app.strings[0];app.Render();PumpUntil(()=>((FrameworkElement)app.w.FindName("lockScreen")).Opacity>=.99);Capture(app.w,"v2.0-light-blocked.png");
 app.SelectLanguage(app.strings[1]);app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));PumpUntil(()=>!app.languageChanging);CheckTheme(app,true);CheckNeutral(app);
 if(app.L("languageName").Text!=app.strings[1][0]||((FrameworkElement)app.w.FindName("workspace")).IsEnabled)throw new Exception("Theme and language transitions must preserve the ROM lock");
 running=false;app.Watch();PumpUntil(()=>!app.timer.IsEnabled);if(app.locked)throw new Exception("ROM unlock after changing theme");
 File.WriteAllText("theme-test.txt","Windows theme detection at startup and live updates: OK\r\nSmooth color transition and rapid toggle reversal: OK\r\nManual theme selection lasts for the session: OK\r\nLanguage menu and existing tooltips follow both palettes: OK\r\nTheme switching during ROM lock and language transition: OK\r\nLocalized theme action: 12/12 OK\r\n");
 }finally{if(reopened!=null)reopened.w.Close();if(app.w!=null)app.w.Close();if(Directory.Exists(folder))Directory.Delete(folder,true);}}
 static void TestLanguage(){
 var folder=Path.Combine(Path.GetTempPath(),"MM3D-language-test-"+Guid.NewGuid().ToString("N"));
 string file=Path.Combine(folder,"settings","language.txt");var app=new App(file,()=>true);App reopened=null;
 try{
 app.Build();if(app.t!=app.strings[0]||File.Exists(file))throw new Exception("Default language");
 // Also test the transition to a lock while the language selector was disabled by an operation.
 app.B("lang").IsEnabled=false;app.LockScreen();app.w.Show();app.w.UpdateLayout();
 foreach(MenuItem item in app.menu.Items){
 app.B("lang").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(!app.B("lang").IsEnabled||!app.menu.IsOpen)throw new Exception("Locked language selector");
 item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));app.menu.IsOpen=false;
 PumpUntil(()=>!app.languageChanging);
 if(app.languageChanging)throw new Exception("Language transition did not finish");
 if(app.L("languageName").Text!=(string)item.Header||app.L("lockTitle").Text!=app.t[31]||app.L("lockText").Text!=app.t[32])throw new Exception("Locked translation");
 if(!app.locked||((FrameworkElement)app.w.FindName("workspace")).IsEnabled||((FrameworkElement)app.w.FindName("lockScreen")).Visibility!=Visibility.Visible)throw new Exception("Installer lock");CheckNeutral(app);
 reopened=new App(file,()=>true);reopened.Build();
 if(reopened.t[0]!=(string)item.Header)throw new Exception("Language persistence");
 reopened.w.Close();reopened=null;
 }
 string previousTitle=app.L("title").Text;app.SelectLanguage(app.strings[1]);
 if(!app.languageChanging||app.L("title").Text!=previousTitle||File.ReadAllText(file)!=app.strings[1][0])throw new Exception("Language must persist immediately and change its text only after fading out");
 Pump(60);if(app.L("languageName").Opacity<=0||app.L("languageName").Opacity>=1||app.L("title").Text!=previousTitle)throw new Exception("Language change must fade smoothly before replacing text");
 app.SelectLanguage(app.strings[2]);PumpUntil(()=>app.t==app.strings[2]);
 if(!app.languageChanging)throw new Exception("New language must fade in");
 app.SelectLanguage(app.strings[3]);app.SelectLanguage(app.strings[4]);PumpUntil(()=>!app.languageChanging);
 if(app.languageChanging||app.t!=app.strings[4]||app.L("languageName").Text!=app.strings[4][0]||File.ReadAllText(file)!=app.strings[4][0]||app.LanguageElements().Any(target=>Math.Abs(target.Opacity-1)>.001))throw new Exception("Rapid language changes must settle on the last selection");CheckNeutral(app);
 File.WriteAllText(file,"unknown language");app.LoadLanguage();if(app.t!=app.strings[0])throw new Exception("Invalid language fallback");
 File.WriteAllText(file,"");app.LoadLanguage();if(app.t!=app.strings[0])throw new Exception("Empty language fallback");
 // A settings path that is a file must not prevent changing the UI language.
 File.Delete(file);Directory.Delete(Path.GetDirectoryName(file));File.WriteAllText(Path.GetDirectoryName(file),"blocked");
 app.SelectLanguage(app.strings[1]);PumpUntil(()=>!app.languageChanging);if(app.L("languageName").Text!=app.strings[1][0])throw new Exception("Unwritable settings");
 File.WriteAllText("language-test.txt","Language selector and lock translations: 12/12 OK\r\nLanguage restored by new instances: 12/12 OK\r\nMissing, invalid, empty and unwritable settings: OK\r\nSmooth language fade-out/fade-in with immediate persistence: OK\r\nRapid changes during both animation phases use the last selected language: OK\r\nInstaller remains locked: OK\r\n");
 }finally{if(reopened!=null)reopened.w.Close();if(app.w!=null)app.w.Close();if(Directory.Exists(folder))Directory.Delete(folder,true);}}
 static void Pump(int milliseconds){
 var frame=new DispatcherFrame();var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};
 delay.Tick+=delegate{delay.Stop();frame.Continue=false;};delay.Start();Dispatcher.PushFrame(frame);}
 static void PumpUntil(Func<bool> ready){for(int i=0;i<120&&!ready();i++)Pump(25);}
 static void Capture(Visual visual,string file){
 var image=new RenderTargetBitmap(810,606,96,96,PixelFormats.Pbgra32);image.Render(visual);
 var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var stream=File.Create(file))encoder.Save(stream);}
 static void CheckPreset(App app,PresetKind expected,string color){
 app.Scan();if(app.e.preset!=expected||app.L("presetOk").Text!=(expected==PresetKind.Missing?"×":"✓"))throw new Exception("Preset state: "+expected);
 if(BadgeColor(app.L("presetOk"))!=((SolidColorBrush)C(color)).Color)throw new Exception("Preset indicator color: "+expected);}
 static Color BadgeColor(TextBlock badge){return ((SolidColorBrush)((GeometryDrawing)((DrawingBrush)badge.Background).Drawing).Brush).Color;}
 static void CheckReadiness(App app,bool ready){
 if(app.L("status").Text!=app.t[ready?15:16]||app.L("dot").Text!=(ready?"✓":"−")||BadgeColor(app.L("dot"))!=((SolidColorBrush)C(ready?"#32762C":"#A46B17")).Color||(string)((ToolTip)app.L("status").ToolTip).Content!=app.L("status").Text)throw new Exception("Footer must show only readiness or missing resources");}
 static void TestReadiness(App app){
 var savedEngine=app.e;var savedLanguage=app.t;
 try{foreach(var language in app.strings){app.t=language;
 app.e=new Engine(""){valid=true,rs=true,installed=true,selected=true,preset=PresetKind.Original};app.Render();CheckReadiness(app,true);
 app.e.hen=true;app.Render();CheckReadiness(app,true);app.e.preset=PresetKind.Modified;app.Render();CheckReadiness(app,true);
 for(int missing=0;missing<5;missing++){
 app.e=new Engine(""){valid=missing!=0,rs=missing!=1,installed=missing!=2,selected=missing!=3,preset=missing==4?PresetKind.Missing:PresetKind.Original};app.Render();CheckReadiness(app,false);}
 app.OperationInfo("Changes saved / temporary error");CheckReadiness(app,false);}}
 finally{app.e=savedEngine;app.t=savedLanguage;app.Render();}}
 static void CheckNeutral(App app){
 if(app.Indicators().Count()!=6||app.Indicators().Any(b=>b.Text!=""||BadgeColor(b)!=((SolidColorBrush)C("#515359")).Color))throw new Exception("All locked indicators must be gray and empty");}
 static void TestV11(){
 var previousContext=System.Threading.SynchronizationContext.Current;System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
 var folder=Path.Combine(Path.GetTempPath(),"MM3D-v11-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 bool running=false;var openedLinks=new System.Collections.Generic.List<string>();var app=new App(Path.Combine(folder,"settings","language.txt"),()=>running,url=>openedLinks.Add(url),()=>true);Window native=null;App startup=null;
 try{
 int pid=Process.GetCurrentProcess().Id;
 native=new Window{Title="Project Kafei · Launcher",Width=200,Height=100,WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000,ShowInTaskbar=false,ShowActivated=false};
 native.Show();native.UpdateLayout();
 if(GameActivity.ForProcesses(pid)||GameActivity.IsGameTitle("Project Kafei v1.2.0 Launcher"))throw new Exception("Launcher must remain allowed");
 native.Title="Project Kafei";if(!GameActivity.ForProcesses(pid))throw new Exception("Running game window");
 native.WindowState=WindowState.Minimized;if(!GameActivity.ForProcesses(pid))throw new Exception("Minimized game window");
 native.Hide();if(GameActivity.ForProcesses(pid))throw new Exception("Hidden inactive game window");native.Close();native=null;
 app.Build();app.w.WindowStartupLocation=WindowStartupLocation.Manual;app.w.Left=-10000;app.w.Top=-10000;app.w.Show();app.w.UpdateLayout();
 var subtitlePanel=app.henrikoSubtitle.Parent as StackPanel;
 if(subtitlePanel==null||subtitlePanel.Children.Count!=2||!subtitlePanel.Children.Contains(app.names[1])||app.names[0].Parent is StackPanel||app.names[2].Parent is StackPanel)throw new Exception("Only the Henriko row may have a subtitle");
 if(app.henrikoPatreon.TranslatePoint(new Point(),app.w).X>=app.henrikoWebsite.TranslatePoint(new Point(),app.w).X)throw new Exception("Henriko link order");
 app.henrikoPatreon.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));app.henrikoWebsite.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(!openedLinks.SequenceEqual(new[]{"https://www.patreon.com/cw/henrikomagnifico","https://www.henrikomagnifico.com/texture-packs"}))throw new Exception("Henriko link destinations");
 bool detectedHenriko=app.e.hen;
 foreach(var language in app.strings){
 if(language.Length!=44)throw new Exception("Translation fields: "+language[0]);app.t=language;app.Render();
 if((string)((ToolTip)app.B("reset").ToolTip).Content!=language[33]||app.L("tested").Text!=language[34]||!app.L("tested").Text.Contains("v1.2.0")||app.henrikoSubtitle.Text!=language[38]||(string)((ToolTip)app.henrikoPatreon.ToolTip).Content!=language[40]||(string)((ToolTip)app.henrikoWebsite.ToolTip).Content!=language[41])throw new Exception("New translations: "+language[0]);
 app.e.hen=false;app.Render();if(app.checks[1].Text!="−"||BadgeColor(app.checks[1])!=((SolidColorBrush)C("#A46B17")).Color||app.states[1].Text!=language[39])throw new Exception("Optional Henriko state: "+language[0]);
 app.e.hen=true;app.Render();if(app.checks[1].Text!="✓"||BadgeColor(app.checks[1])!=((SolidColorBrush)C("#32762C")).Color||app.states[1].Text!=language[5])throw new Exception("Detected Henriko state: "+language[0]);}
 app.e.hen=detectedHenriko;app.t=app.strings[1];app.Render();TestReadiness(app);
 string game=Path.Combine(folder,"game");Directory.CreateDirectory(game);
 File.Copy(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Project Kafei","Project Kafei.exe"),Path.Combine(game,"Project Kafei.exe"));
 app.path.Text=game;Pump(500);
 if(!app.B("reset").IsEnabled||app.locked)throw new Exception("Reset availability without ReShade");
 string preset=Path.Combine(game,"LightingTweaks.ini");byte[] custom=System.Text.Encoding.UTF8.GetBytes("damaged custom preset");
 if(!app.B("select").IsEnabled||(string)app.B("select").Content!="Install")throw new Exception("Missing preset must offer installation");
 app.B("select").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));for(int i=0;i<200&&app.busy;i++)Pump(25);
 if(app.busy||!File.ReadAllBytes(preset).SequenceEqual(Engine.Bytes("LightingTweaks.ini"))||(string)app.B("select").Content!="Remove")throw new Exception("Preset installation button");CheckReadiness(app,false);
 foreach(string config in app.e.ini)if(Engine.Get(config,"GENERAL","PresetPath")!=preset)throw new Exception("Installed preset must be selected");
 File.WriteAllBytes(preset,custom);File.AppendAllText(app.e.ini[0],"[STYLE]\r\nTheme=4\r\n");
 File.WriteAllText(app.e.ini[1],"[GENERAL]\r\nPresetPath=other.ini\r\n[STYLE]\r\nTheme=5\r\n");byte[] otherConfig=File.ReadAllBytes(app.e.ini[1]);app.Scan();
 app.B("select").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));for(int i=0;i<200&&app.busy;i++)Pump(25);
 if(app.busy||File.Exists(preset)||(string)app.B("select").Content!="Install"||Engine.Get(app.e.ini[0],"GENERAL","PresetPath")!=""||Engine.Get(app.e.ini[0],"STYLE","Theme")!="4"||!File.ReadAllBytes(app.e.ini[1]).SequenceEqual(otherConfig))throw new Exception("Preset removal must retain unrelated configuration");CheckReadiness(app,false);
 string removed=Directory.GetDirectories(app.e.store,"preset-remove-*").Single();var removalRows=File.ReadAllLines(Path.Combine(removed,"manifest.txt"));int removedIndex=Array.FindIndex(removalRows,row=>row.Split('|')[0]==preset);
 if(removedIndex<0||!File.ReadAllBytes(Path.Combine(removed,removedIndex+".bak")).SequenceEqual(custom))throw new Exception("Modified preset must be backed up before removal");
 foreach(string config in app.e.ini)File.Delete(config);app.Scan();File.WriteAllBytes(preset,custom);
 app.B("reset").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));for(int i=0;i<200&&app.busy;i++)Pump(25);
 if(app.busy||!File.ReadAllBytes(preset).SequenceEqual(Engine.Bytes("LightingTweaks.ini")))throw new Exception("Reset button did not replace damaged preset");
 string backup=Directory.GetDirectories(Path.Combine(game,".MM3D-backups"),"preset-reset-*").SelectMany(job=>Directory.GetFiles(job,"0.bak")).Single();
 if(!File.ReadAllBytes(backup).SequenceEqual(custom)||File.Exists(Path.Combine(game,"ReShade.ini")))throw new Exception("Reset backup or unrelated configuration");
 File.Delete(preset);app.B("reset").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));for(int i=0;i<200&&app.busy;i++)Pump(25);
 if(app.busy||!File.ReadAllBytes(preset).SequenceEqual(Engine.Bytes("LightingTweaks.ini")))throw new Exception("Reset button did not recreate missing preset");
 CheckPreset(app,PresetKind.Original,"#32762C");File.WriteAllText(preset,"customized preset");CheckPreset(app,PresetKind.Modified,"#A46B17");
 File.Delete(preset);CheckPreset(app,PresetKind.Missing,"#B03230");File.WriteAllBytes(preset,Engine.Bytes("LightingTweaks.ini"));
 Tests.ScanLocks(game);app.Scan();
 string log=Path.Combine(game,@"user\log\azahar_log.txt");
 using(var writer=new FileStream(log,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete)){
 running=true;app.Watch();running=false;app.Watch();PumpUntil(()=>!app.timer.IsEnabled);
 if(!app.e.valid||!app.e.hen||app.e.id!="0004000000125500")throw new Exception("Detection must survive unlocking with open log");
 startup=new App(Path.Combine(folder,"restart","language.txt"),()=>false);startup.Build();startup.path.Text=game;PumpUntil(()=>!startup.timer.IsEnabled);
 if(!startup.e.valid||!startup.e.hen)throw new Exception("Detection must survive installer restart with open log");startup.w.Close();startup=null;}
 string ini=Path.Combine(game,"ReShade.ini");File.WriteAllText(ini,"[INPUT]\r\nKeyOverlay=36,0,0,0\r\n");File.WriteAllText(Path.Combine(game,"ReShade2.ini"),File.ReadAllText(ini));app.Scan();
 var verified=app.e;using(var writer=new FileStream(ini,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
 app.Scan();if(!Object.ReferenceEquals(verified,app.e)||!app.e.valid||!app.e.hen||!app.timer.IsEnabled||app.B("reset").IsEnabled)throw new Exception("Busy file must retain verified snapshot and schedule retry");}
 PumpUntil(()=>!app.timer.IsEnabled);if(app.timer.IsEnabled||!app.e.valid||!app.e.hen||!app.B("reset").IsEnabled)throw new Exception("Automatic detection retry must recover");
 if(((SolidColorBrush)app.B("reset").Background).Color!=((SolidColorBrush)C("#F5B343")).Color||app.B("reset").Foreground!=Brushes.Black)throw new Exception("Rebuild button palette");
 foreach(var control in new FrameworkElement[]{app.B("reset"),app.henrikoPatreon,app.henrikoWebsite,app.L("presetOk"),app.L("status")}){
 var tip=control.ToolTip as ToolTip;if(tip==null||tip.Style!=(Style)app.w.FindResource("AppTooltip"))throw new Exception("Consistent dark tooltip style");
 tip.PlacementTarget=control;tip.IsOpen=true;PumpUntil(()=>tip.HasAnimatedProperties);
 if(!tip.HasAnimatedProperties)throw new Exception("Tooltip fade");PumpUntil(()=>tip.Opacity>=0.99);tip.IsOpen=false;}
 app.path.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Project Kafei");Pump(500);app.w.UpdateLayout();Capture(app.w,"v1.3-preview.png");
 app.t=app.strings[0];app.Render();app.w.UpdateLayout();Capture(app.w,"v1.3-es-preview.png");
 app.henrikoPatreon.Focus();Pump(250);Capture(app.w,"v2.0-patreon-highlight.png");
 app.henrikoWebsite.Focus();Pump(250);Capture(app.w,"v2.0-website-highlight.png");
 app.B("close").Focus();Pump(250);app.t=app.strings[1];app.Render();
 detectedHenriko=app.e.hen;app.e.hen=false;app.Render();app.w.UpdateLayout();Capture(app.w,"v1.3-optional.png");app.e.hen=detectedHenriko;app.Render();
 var expectedSymbols=app.Indicators().Select(b=>b.Text).ToArray();var expectedColors=app.Indicators().Select(BadgeColor).ToArray();
 running=true;app.Watch();var body=(FrameworkElement)app.w.FindName("workspace");var blur=body.Effect as BlurEffect;var screen=(FrameworkElement)app.w.FindName("lockScreen");
 if(!app.locked||body.IsEnabled||blur==null||!blur.HasAnimatedProperties||!app.B("lang").IsEnabled)throw new Exception("ROM lock transition");CheckNeutral(app);
 Pump(160);if(blur.Radius<=0||blur.Radius>=10||screen.Opacity<=0||screen.Opacity>=1)throw new Exception("Lock must animate gradually");
 PumpUntil(()=>blur.Radius>=9.9&&screen.Opacity>=0.99);if(blur.Radius<9.9||screen.Opacity<0.99)throw new Exception("Completed lock animation: "+blur.Radius+" / "+screen.Opacity);Capture(app.w,"v1.3-blocked.png");
 running=false;app.Watch();if(!app.Indicators().Select(b=>b.Text).SequenceEqual(expectedSymbols)||!app.Indicators().Select(BadgeColor).SequenceEqual(expectedColors))throw new Exception("Unlock must restore verification indicators immediately");PumpUntil(()=>body.Effect==null&&screen.Visibility==Visibility.Collapsed);
 if(app.locked||!body.IsEnabled||body.Effect!=null||screen.Visibility!=Visibility.Collapsed)throw new Exception("Return to launcher must unlock");
 running=true;app.Watch();Pump(120);running=false;app.Watch();Pump(100);running=true;app.Watch();PumpUntil(()=>((BlurEffect)body.Effect).Radius>=9.9&&screen.Opacity>=0.99);
 if(!app.locked||((BlurEffect)body.Effect).Radius<9.9||screen.Opacity<0.99)throw new Exception("Interrupted lock transition");
 running=false;app.Watch();PumpUntil(()=>body.Effect==null&&screen.Visibility==Visibility.Collapsed);
 startup=new App(Path.Combine(folder,"startup","language.txt"),()=>true);startup.Build();
 if(!startup.locked||!startup.B("lang").IsEnabled)throw new Exception("ROM running before installer startup");CheckNeutral(startup);
 File.WriteAllText("ui-test.txt","Launcher, game, minimized and hidden window detection: OK\r\nReset button replaces damaged and missing presets, preserving backup: OK\r\nRebuild tooltip, compatibility footer and preset labels: 12/12 languages OK\r\nGradual blur and overlay, unlock and interrupted transitions: OK\r\nStartup ROM lock and language selector: OK\r\nShared/exclusive logs, log rotation, unlock and installer restart: OK\r\nVerified snapshot retained on busy configuration; automatic retry: OK\r\nOriginal/modified/missing preset indicators: green/orange/red OK\r\nRebuild button colors and tooltip fade: OK\r\nHenriko-only subtitle, optional/detected states: 12/12 languages OK\r\nPatreon on the left, website on the right; exact link destinations: OK\r\nSix empty gray indicators during lock and restored indicators on unlock: OK\r\n");
 }finally{if(startup!=null&&startup.w!=null)startup.w.Close();if(native!=null)native.Close();if(app.w!=null)app.w.Close();if(Directory.Exists(folder))Directory.Delete(folder,true);System.Threading.SynchronizationContext.SetSynchronizationContext(previousContext);}}
 void Test(){
 var r=new System.Text.StringBuilder();r.AppendLine("real "+e.valid+" "+e.id+" "+e.rs+" "+e.hen+" "+e.selected+" "+e.key);
 foreach(var l in strings){if(l.Length!=44)throw new Exception(l[0]);t=l;Render();if(actions[2].Content.ToString()!=l[e.external?26:e.managed?30:29]||names[2].Text!=l[28])throw new Exception(l[0]);}
 t=strings[0];Render();w.Show();w.UpdateLayout();var bmp=new RenderTargetBitmap(810,606,96,96,PixelFormats.Pbgra32);bmp.Render(w);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using(var fs=File.Create("preview.png"))encoder.Save(fs);
 B("lang").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));menu.UpdateLayout();
 var pic=new RenderTargetBitmap(180,410,96,96,PixelFormats.Pbgra32);pic.Render(menu);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(pic));using(var fs=File.Create("menu.png"))png.Save(fs);menu.IsOpen=false;w.Hide();
 Tests.Run(r);File.WriteAllText("test.txt",r.ToString());}
}
