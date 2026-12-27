using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

partial class App {
 static void TestMemory(){
 var folder=Path.Combine(Path.GetTempPath(),"MM3D-memory-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(folder);
 App app=null;
 var report=new StringBuilder("Stage,WorkingSetMiB,PrivateMiB,ManagedMiB\r\n");
 long privateBytes=0,warmedPrivate=0;
 Action<string> sample=stage=>{using(var process=Process.GetCurrentProcess()){
 process.Refresh();privateBytes=process.PrivateMemorySize64;report.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0},{1:F2},{2:F2},{3:F2}\r\n",stage,process.WorkingSet64/1048576.0,process.PrivateMemorySize64/1048576.0,GC.GetTotalMemory(false)/1048576.0);File.WriteAllText("memory-test.csv",report.ToString());}};
 try{
 sample("before-constructor");app=new App(Path.Combine(folder,"language.txt"),()=>false,null,()=>false);sample("after-constructor");
 app.Build();sample("after-build");app.w.WindowStartupLocation=WindowStartupLocation.Manual;app.w.Left=-10000;app.w.Top=-10000;app.w.Show();Pump(500);sample("startup");
 var brushes=new Dictionary<object,SolidColorBrush>();foreach(object key in app.palette.Resources.Keys)brushes[key]=(SolidColorBrush)app.palette.Resources[key];
 if(GC.GetTotalMemory(false)>64L*1024*1024)throw new Exception("Startup retains too much managed memory");
 for(int i=0;i<120;i++){
 app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 CheckTheme(app,(i%2)==0);
 if(i==19||i==69||i==119)sample("switches-"+(i+1));
 if(i==19)warmedPrivate=privateBytes;
 foreach(var brush in brushes)if(!Object.ReferenceEquals(brush.Value,app.palette.Resources[brush.Key])||brush.Value.HasAnimatedProperties)throw new Exception("Theme brush replaced or completed animation retained");
 }
 for(int i=0;i<100;i++){app.B("theme").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(10);}
 CheckTheme(app,false);Pump(1000);sample("rapid-100");
 if(privateBytes-warmedPrivate>64L*1024*1024)throw new Exception("Private memory grew excessively after theme changes");
 foreach(var link in new[]{app.henrikoPatreon,app.henrikoWebsite}){
 link.Focus();Pump(300);
 if(((SolidColorBrush)app.palette.Resources["PrimaryText"]).Color!=app.palette.Target("PrimaryText"))throw new Exception("Link highlight modified the shared text brush");
 if(((SolidColorBrush)link.Foreground).HasAnimatedProperties)throw new Exception("Link color animation retained");}
 // Collection is diagnostic only; the application's normal UI never forces it.
 GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();Pump(500);sample("retained-after-GC");
 File.WriteAllText("memory-test.csv",report.ToString());
 }finally{if(app!=null&&app.w!=null)app.w.Close();Directory.Delete(folder,true);}
 }
}
