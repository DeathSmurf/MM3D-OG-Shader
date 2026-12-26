using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static class GameActivity {
 delegate bool WindowCallback(IntPtr window,IntPtr parameter);
 [DllImport("user32.dll")]static extern bool EnumWindows(WindowCallback callback,IntPtr parameter);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint command);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr window,StringBuilder text,int capacity);

 public static bool IsGameTitle(string title){
 if(String.IsNullOrWhiteSpace(title)||title.IndexOf("launcher",StringComparison.OrdinalIgnoreCase)>=0)return false;
 return Regex.IsMatch(title.Trim(),@"^Project Kafei(?: v?\d+(?:\.\d+){1,3})?$",RegexOptions.IgnoreCase)
     ||title.IndexOf("Majora",StringComparison.OrdinalIgnoreCase)>=0
     ||title.StartsWith("Project Kafei",StringComparison.OrdinalIgnoreCase)&&title.IndexOf("FPS",StringComparison.OrdinalIgnoreCase)>=0;}

 public static bool ForProcesses(params int[] processIds){
 if(processIds.Length==0)return false;
 var ids=new HashSet<int>(processIds);bool running=false;
 // Inspect live, visible top-level windows; minimized game windows still count.
 // Ignore dialogs owned by a visible window, while allowing hidden Qt/WPF owners.
 EnumWindows((window,parameter)=>{
 uint id;GetWindowThreadProcessId(window,out id);
 if(!ids.Contains((int)id)||!IsWindowVisible(window))return true;
 IntPtr owner=GetWindow(window,4);if(owner!=IntPtr.Zero&&IsWindowVisible(owner))return true;
 var title=new StringBuilder(1024);GetWindowText(window,title,title.Capacity);
 if(!IsGameTitle(title.ToString()))return true;
 running=true;return false;
 },IntPtr.Zero);
 return running;}

 public static bool IsRunning(){
 var processes=Process.GetProcessesByName("Project Kafei");
 try{return ForProcesses(processes.Select(p=>p.Id).ToArray());}
 finally{foreach(var process in processes)process.Dispose();}}
}
