using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Win32;
using P=System.IO.Path;

enum PresetKind {Missing,Original,Modified}

class Engine {
 public const string ReShadeSetup="ReShade_Setup_6.9.1_Addon.exe";
 public static ZipArchive data=new ZipArchive(typeof(Engine).Assembly.GetManifestResourceStream("data"));
 public static byte[] Bytes(string key){using(var s=data.GetEntry(key).Open())using(var b=new MemoryStream()){s.CopyTo(b);return b.ToArray();}}
 public static string Str(string key){return Encoding.UTF8.GetString(Bytes(key)).TrimStart('\uFEFF');}
 public string root,exe,id,dir,qt,store;
 public string[] ini;
 public bool valid,hen,rs,installed,selected,managed,partial,external;
 public PresetKind preset;
 public int key;
 public Action<int,int> progress=delegate{};
 public static string[] files=data.Entries.Where(x=>x.FullName.StartsWith("png/")).Select(x=>x.Name).ToArray();
 public static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
 static string Digest(string f){return File.Exists(f)?Hash(File.ReadAllBytes(f)):"-";}
 static string Tex(string f){return Regex.Match(P.GetFileName(f),@"(?i)^tex1_\d+x\d+_([a-f0-9]{16})_").Groups[1].Value.ToUpperInvariant();}
 public static string Read(string f){
 if(!File.Exists(f))return "";
 using(var stream=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var reader=new StreamReader(stream,Encoding.UTF8,true))return reader.ReadToEnd();}
 static string ReadLog(string f){try{return Read(f);}catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}}
 public static byte[] ReadSharedBytes(string f){
 using(var stream=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var buffer=new MemoryStream()){stream.CopyTo(buffer);return buffer.ToArray();}}
 public static PresetKind PresetStatus(string file){
 if(!File.Exists(file))return PresetKind.Missing;
 try{return ReadSharedBytes(file).SequenceEqual(Bytes("LightingTweaks.ini"))?PresetKind.Original:PresetKind.Modified;}
 catch(FileNotFoundException){return PresetKind.Missing;}}
 static string Section(string s,string group){return @"(?ims)^\["+Regex.Escape(group)+@"\][^\r\n]*\r?\n(?<body>.*?)(?=^\[|\z)";}
 public static string Get(string f,string group,string name){
 var m=Regex.Match(Read(f),Section("",group));return Regex.Match(m.Groups["body"].Value,@"(?im)^"+Regex.Escape(name)+@"[ \t]*=[ \t]*([^\r\n]*)").Groups[1].Value.Trim().Trim('"');}
 static byte[] Edit(string f,string group,Dictionary<string,string> kv){
 var b=File.Exists(f)?File.ReadAllBytes(f):new byte[0];var enc=new UTF8Encoding(false,true);var s=enc.GetString(b);var bom=s.StartsWith("\uFEFF",StringComparison.Ordinal)?"\uFEFF":"";s=s.Substring(bom.Length);
 var nl=s.Contains("\r\n")?"\r\n":"\n";var m=Regex.Match(s,Section(s,group));if(!m.Success){s+=nl+"["+group+"]"+nl;m=Regex.Match(s,Section(s,group));}
 var g=m.Groups["body"];string t=g.Value;
 foreach(var pair in kv){var r=new Regex(@"(?im)^"+Regex.Escape(pair.Key)+@"[ \t]*=[^\r\n]*");string v=pair.Key+"="+pair.Value;t=r.IsMatch(t)?r.Replace(t,x=>v):t.TrimEnd('\r','\n')+nl+v+nl;}
 return enc.GetBytes(bom+s.Remove(g.Index,g.Length).Insert(g.Index,t));}
 public Engine(string path){
 if(String.IsNullOrWhiteSpace(path))return;
 path=P.GetFullPath(path.Trim().Trim('"'));root=File.Exists(path)?P.GetDirectoryName(path):path;exe=P.Combine(root,"Project Kafei.exe");
 if(!File.Exists(exe)|| (File.Exists(path)&&!Same(path,exe)) || FileVersionInfo.GetVersionInfo(exe).ProductName!="Project Kafei")return;
 string user=P.Combine(root,"user");if(Directory.Exists(P.Combine(root,"recompdata","user")))user=P.Combine(root,"recompdata","user");
 qt=P.Combine(user,@"config\qt-config.ini");store=P.Combine(root,".MM3D-backups");ini=new[]{P.Combine(root,"ReShade.ini"),P.Combine(root,"ReShade2.ini")};
 var matches=Regex.Matches(ReadLog(P.Combine(user,@"log\azahar_log.txt")),@"(?i)Program ID:\s*(0004000000(?:125500|125600|0D6E00))");
 var tex=P.Combine(user,@"load\textures");var ids=Directory.Exists(tex)?Directory.GetDirectories(tex).Select(P.GetFileName).Where(x=>Regex.IsMatch(x,"(?i)^0004000000(125500|125600|0D6E00)$")).ToArray():new string[0];
 id=matches.Count>0?matches[matches.Count-1].Groups[1].Value.ToUpperInvariant():ids.Length==1?ids[0]:null;
 valid=true;
 preset=PresetStatus(P.Combine(root,"LightingTweaks.ini"));
 if(id!=null){dir=P.Combine(tex,id);hen=Read(P.Combine(dir,"pack.json")).IndexOf("Henriko",StringComparison.OrdinalIgnoreCase)>=0&&Directory.Exists(dir)&&Directory.EnumerateFiles(dir,"*.png",SearchOption.AllDirectories).Any();
 managed=Directory.Exists(J("textures-"+id));var dest=P.Combine(dir,"Soska_MM3D");
 var found=Directory.Exists(dir)?new HashSet<string>(Directory.GetFiles(dir,"*.png",SearchOption.AllDirectories).Select(P.GetFileName),StringComparer.OrdinalIgnoreCase):new HashSet<string>();
 var count=files.Count(found.Contains);external=!managed&&count>files.Length/2;
 installed=(managed?files.All(f=>File.Exists(P.Combine(dest,f))):count==files.Length)&&Get(qt,"Utility","custom_textures")=="true";
 partial=(managed||external)&&!installed;}
 var pd=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"ReShade");
 var layer=P.Combine(pd,"ReShade64.json");
 string module=P.Combine(pd,"ReShade64.dll");
 rs=File.Exists(layer)&&File.Exists(module)&&new[]{Registry.LocalMachine,Registry.CurrentUser}.Any(k=>{using(var v=k.OpenSubKey(@"SOFTWARE\Khronos\Vulkan\ImplicitLayers"))return v!=null&&Convert.ToString(v.GetValue(layer))=="0";})&&ReShadeEnabled(exe,P.Combine(pd,"ReShadeApps.ini"),FileVersionInfo.GetVersionInfo(module).FileMajorPart);
 selected=rs&&ini.All(f=>{string p=Get(f,"GENERAL","PresetPath");if(p.Length==0)return false;p=P.GetFullPath(P.Combine(root,p));return File.Exists(p)&&P.GetFileName(p).Equals("LightingTweaks.ini",StringComparison.OrdinalIgnoreCase)&&Read(p).Contains("Techniques=");})&&Same(P.Combine(root,Get(ini[0],"GENERAL","PresetPath")),P.Combine(root,Get(ini[1],"GENERAL","PresetPath")));
 foreach(int n in new[]{36,56})if(ini.All(f=>Get(f,"INPUT","KeyOverlay")==n+",0,0,0"))key=n;
 }
 public static bool ReShadeEnabled(string exe,string applications,int major){
 // ReShade 6 enables Vulkan per application through its local configuration file.
 return major>=6?File.Exists(P.Combine(P.GetDirectoryName(exe),"ReShade.ini")):Regex.Split(Read(applications),@"[=,\r\n;]").Any(x=>Same(x.Trim(),exe));}
 public bool Matches(string path){return valid&&(Same(root,path.Trim().Trim('"'))||Same(exe,path.Trim().Trim('"')));}
 static bool Same(string a,string b){try{return a.Length>0&&String.Equals(P.GetFullPath(a),P.GetFullPath(b),StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 public string J(string name){return P.Combine(store,name);}
 void Guard(string f){var p=P.GetFullPath(f);if(!p.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException(p);
 for(;p!=null&&!Same(p,root);p=P.GetDirectoryName(p))if((Directory.Exists(p)||File.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException(p);}
 static void Write(string p,byte[] bytes){
 if(bytes==null){File.Delete(p);return;}
 Directory.CreateDirectory(P.GetDirectoryName(p));var temp=P.Combine(P.GetDirectoryName(p),P.GetRandomFileName());
 try{File.WriteAllBytes(temp,bytes);if(File.Exists(p))File.Replace(temp,p,null);else File.Move(temp,p);}finally{if(File.Exists(temp))File.Delete(temp);}}
 public void Check(){
 if(!valid)throw new IOException("Project Kafei.exe");
 if(GameActivity.IsRunning())throw new IOException("Project Kafei.exe");
 Guard(store);}
 public void Apply(string name,Dictionary<string,byte[]> changes){
 Check();string j=J(name);Guard(j);if(Directory.Exists(j))throw new IOException(j);
 var rows=new List<string>();int n=0;
 foreach(var x in changes){Guard(x.Key);string old=Digest(x.Key),next=x.Value==null?"-":Hash(x.Value);if(old!=next)rows.Add(x.Key+"|"+old+"|"+next);progress(++n,changes.Count*2);}
 if(rows.Count==0)return;
 Directory.CreateDirectory(j);int i=0;
 try{foreach(var r in rows){var v=r.Split('|');if(v[1]!="-")File.Copy(v[0],P.Combine(j,i+".bak"));i++;}
 for(int k=0;k<rows.Count;k++){string file=rows[k].Split('|')[0];if(changes[file]!=null&&(ini.Contains(file)||file==qt))File.WriteAllBytes(P.Combine(j,k+".after"),changes[file]);}
 File.WriteAllLines(P.Combine(j,"manifest.txt"),rows);i=0;
 foreach(var r in rows){var v=r.Split('|');if(Digest(v[0])!=v[1])throw new IOException(v[0]);Write(v[0],changes[v[0]]);i++;progress(rows.Count+i,rows.Count*2);}
 File.WriteAllText(P.Combine(j,"complete"),"1");
 }catch{if(File.Exists(P.Combine(j,"manifest.txt")))Undo(name);else Directory.Move(j,j+".failed-"+Guid.NewGuid());throw;}
 }
 public void Undo(string name){
 Check();var j=J(name);Guard(j);var rows=File.ReadAllLines(P.Combine(j,"manifest.txt"));int i=0;
 var merge=new Dictionary<int,byte[]>();
 foreach(var r in rows){
 var v=r.Split('|');Guard(v[0]);string d=Digest(v[0]);string before=P.Combine(j,i+".bak"),after=P.Combine(j,i+".after");
 if(v[1]!="-"&&Digest(before)!=v[1])throw new IOException(before);
 if(d!=v[2]&&d!=v[1]){
 if((ini.Contains(v[0])||v[0]==qt)&&File.Exists(after)&&Digest(after)==v[2]&&File.Exists(v[0])){
 string original=Read(v[0]),updated=original;
 foreach(string pair in new[]{@"Utility|custom_textures\default","Utility|custom_textures","INPUT|KeyOverlay","GENERAL|PresetPath"}){
 var a=pair.Split('|');string old=Get(before,a[0],a[1]),set=Get(after,a[0],a[1]);
 if(old==set||Get(v[0],a[0],a[1])!=set)continue;
 var group=Regex.Match(updated,Section("",a[0])).Groups["body"];if(!group.Success)continue;
 string body=Regex.Replace(group.Value,@"(?im)^"+Regex.Escape(a[1])+@"[ \t]*=[^\r\n]*(\r?\n|$)",m=>old.Length==0?"":a[1]+"="+old+m.Groups[1].Value);
 updated=updated.Remove(group.Index,group.Length).Insert(group.Index,body);}
 if(updated!=original){File.Copy(v[0],P.Combine(j,i+"."+P.GetRandomFileName()));merge[i]=Encoding.UTF8.GetBytes(updated);}
 }else if(!Same(v[0],P.Combine(root,"LightingTweaks.ini")))throw new IOException(v[0]);}
 progress(++i,rows.Length*2);}
 for(i=rows.Length-1;i>=0;i--){var v=rows[i].Split('|');if(merge.ContainsKey(i))Write(v[0],merge[i]);else if(Digest(v[0])==v[2])Write(v[0],v[1]=="-"?null:File.ReadAllBytes(P.Combine(j,i+".bak")));progress(rows.Length*2-i,rows.Length*2);}
 Directory.Move(j,P.Combine(store,"restored-"+Guid.NewGuid().ToString("N").Substring(0,12)));}
 public void Textures(){
 Check();if(id==null||!File.Exists(qt))throw new IOException("Project Kafei • Play → Exit");
 string job="textures-"+id;if(managed){Undo(job);return;}
 var map=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
 var keys=new HashSet<string>(files.Select(Tex));string dst=P.Combine(dir,"Soska_MM3D");Guard(dst);
 if(Directory.Exists(dir))foreach(var f in Directory.GetFiles(dir,"*.png",SearchOption.AllDirectories))if(keys.Contains(Tex(f)))map[f]=null;
 foreach(var f in files)map[P.Combine(dst,f)]=Bytes("png/"+f);
 var cfg=P.Combine(dir,"pack.json");if(!File.Exists(cfg))map[cfg]=Encoding.UTF8.GetBytes("{\"author\":\"Soska Koyama\",\"version\":\"1.0\",\"description\":\"Brightness Tweaks\",\"options\":{\"skip_mipmap\":true,\"flip_png_files\":true,\"use_new_hash\":true}}");
 if(Get(qt,"Utility","custom_textures")!="true")map[qt]=Edit(qt,"Utility",new Dictionary<string,string>{{@"custom_textures\default","false"},{"custom_textures","true"}});
 Apply(job,map);}
 public void ResetPreset(){
 Check();Apply("preset-reset-"+DateTime.UtcNow.Ticks,new Dictionary<string,byte[]>{{P.Combine(root,"LightingTweaks.ini"),Bytes("LightingTweaks.ini")}});}
 public void RemovePreset(){
 Check();string presetPath=P.Combine(root,"LightingTweaks.ini");var changes=new Dictionary<string,byte[]>();
 if(File.Exists(presetPath))changes[presetPath]=null;
 foreach(var file in ini){string selectedPath=Get(file,"GENERAL","PresetPath");
 if(selectedPath.Length>0&&Same(P.Combine(root,selectedPath),presetPath))changes[file]=Edit(file,"GENERAL",new Dictionary<string,string>{{"PresetPath",""}});}
 Apply("preset-remove-"+DateTime.UtcNow.Ticks,changes);}
 public void Set(int code){
 Check();var changes=new Dictionary<string,byte[]>();string p=P.Combine(root,"LightingTweaks.ini");
 if(code==0){if(!File.Exists(p))changes[p]=Bytes("LightingTweaks.ini");else if(!Read(p).Contains("Techniques="))throw new IOException(p);}
 foreach(var f in ini)changes[f]=code==0?Edit(f,"GENERAL",new Dictionary<string,string>{{"PresetPath",p}}):Edit(f,"INPUT",new Dictionary<string,string>{{"KeyOverlay",code+",0,0,0"}});
 Apply("settings-"+DateTime.UtcNow.Ticks,changes);}
 public string Latest(){return Directory.Exists(store)?Directory.GetDirectories(store,"settings-*").Where(x=>!x.Contains(".restored-")&&File.Exists(P.Combine(x,"manifest.txt"))).OrderByDescending(x=>x).Select(P.GetFileName).FirstOrDefault():null;}
 public void Setup(){
 Check();string b=J("ReShade-"+DateTime.UtcNow.Ticks);Guard(b);Directory.CreateDirectory(b);
 foreach(var f in Directory.GetFiles(root,"*.ini").Concat(Directory.Exists(P.Combine(root,"reshade-shaders"))?Directory.GetFiles(P.Combine(root,"reshade-shaders"),"*",SearchOption.AllDirectories):new string[0])){Guard(f);var t=P.Combine(b,f.Substring(root.Length+1));Directory.CreateDirectory(P.GetDirectoryName(t));File.Copy(f,t);}
 var tmp=P.Combine(P.GetTempPath(),"MM3D-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);string app=P.Combine(tmp,ReShadeSetup);
 try{File.WriteAllBytes(app,Bytes(P.GetFileName(app)));using(var proc=Process.Start(new ProcessStartInfo(app,"\""+exe+"\" --api vulkan"){UseShellExecute=true,WorkingDirectory=tmp})){proc.WaitForExit();}}finally{try{File.Delete(app);Directory.Delete(tmp);}catch{}}}
}
