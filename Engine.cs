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
 static string Digest(string f){if(!File.Exists(f))return "-";using(var stream=File.OpenRead(f))using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");}
 static string Tex(string f){return Regex.Match(P.GetFileName(f),@"(?i)^tex1_\d+x\d+_([a-f0-9]{16})_").Groups[1].Value.ToUpperInvariant();}
 public static string Read(string f){
 if(!File.Exists(f))return "";
 using(var stream=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var reader=new StreamReader(stream,Encoding.UTF8,true))return reader.ReadToEnd();}
 static string ReadLog(string f){try{return Read(f);}catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}}
 public static PresetKind PresetStatus(string file){
 if(!File.Exists(file))return PresetKind.Missing;
 try{byte[] expected=Bytes("LightingTweaks.ini");
 using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(input.Length!=expected.Length)return PresetKind.Modified;
 for(int i=0;i<expected.Length;i++)if(input.ReadByte()!=expected[i])return PresetKind.Modified;
 return PresetKind.Original;}}
 catch(FileNotFoundException){return PresetKind.Missing;}}
 static bool ContainsText(string file,string text){
 using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var reader=new StreamReader(input,Encoding.UTF8,true)){
 var buffer=new char[8192];string tail="";int count;
 while((count=reader.Read(buffer,0,buffer.Length))!=0){string block=tail+new string(buffer,0,count);if(block.IndexOf(text,StringComparison.Ordinal)>=0)return true;tail=block.Substring(Math.Max(0,block.Length-text.Length+1));}
 return false;}}
 // Configuration files can contain hundreds of MB of Qt UI state on a single line.
 // Bound line storage as well as the read buffer; unrelated values are never materialized.
 static IEnumerable<string> ConfigLines(string file){
 using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
 using(var reader=new StreamReader(stream,Encoding.UTF8,true)){
 var buffer=new char[8192];var line=new StringBuilder();bool oversized=false;int count;
 while((count=reader.Read(buffer,0,buffer.Length))>0){
 for(int i=0;i<count;i++){char c=buffer[i];
 if(c=='\n'){if(!oversized)yield return line.ToString().TrimEnd('\r');line.Clear();oversized=false;}
 else if(!oversized){if(line.Length<16384)line.Append(c);else{line.Clear();oversized=true;}}
 }}
 if(!oversized&&line.Length>0)yield return line.ToString().TrimEnd('\r');}}
 public static string Get(string f,string group,string name){
 if(!File.Exists(f))return "";bool inside=false;
 foreach(string line in ConfigLines(f)){
 if(line.StartsWith("[",StringComparison.Ordinal)){
 if(inside)return "";inside=line.StartsWith("["+group+"]",StringComparison.OrdinalIgnoreCase);continue;}
 if(!inside)continue;int equals=line.IndexOf('=');
 if(equals>=0&&String.Equals(line.Substring(0,equals).TrimEnd(' ','\t'),name,StringComparison.OrdinalIgnoreCase))return line.Substring(equals+1).Trim().Trim('"');
 }return "";}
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
 selected=rs&&ini.All(f=>{string p=Get(f,"GENERAL","PresetPath");if(p.Length==0)return false;p=P.GetFullPath(P.Combine(root,p));return File.Exists(p)&&P.GetFileName(p).Equals("LightingTweaks.ini",StringComparison.OrdinalIgnoreCase)&&ContainsText(p,"Techniques=");})&&Same(P.Combine(root,Get(ini[0],"GENERAL","PresetPath")),P.Combine(root,Get(ini[1],"GENERAL","PresetPath")));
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
 static void WriteFile(string destination,string source){
 if(source==null){File.Delete(destination);return;}
 Directory.CreateDirectory(P.GetDirectoryName(destination));string temp=P.Combine(P.GetDirectoryName(destination),P.GetRandomFileName());
 try{File.Copy(source,temp);if(File.Exists(destination))File.Replace(temp,destination,null);else File.Move(temp,destination);}finally{if(File.Exists(temp))File.Delete(temp);}}
 static Action<Stream> Resource(string name){return output=>{using(var input=data.GetEntry(name).Open())input.CopyTo(output);};}
 static Action<Stream> Content(byte[] bytes){return bytes==null?null:(Action<Stream>)(output=>output.Write(bytes,0,bytes.Length));}
 public void Check(){
 if(!valid)throw new IOException("Project Kafei.exe");
 if(GameActivity.IsRunning())throw new IOException("Project Kafei.exe");
 Guard(store);}
 public void Apply(string name,Dictionary<string,byte[]> changes){ApplyFiles(name,changes.ToDictionary(x=>x.Key,x=>Content(x.Value)));}
 internal void ApplyFiles(string name,Dictionary<string,Action<Stream>> changes){
 Check();string job=J(name);Guard(job);if(Directory.Exists(job))throw new IOException(job);
 Directory.CreateDirectory(job);var rows=new List<string>();var written=new List<int>();int n=0;
 try{
 foreach(var change in changes){
 Guard(change.Key);string old=Digest(change.Key),stage=P.Combine(job,rows.Count+".after");
 if(change.Value!=null)using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){change.Value(output);output.Flush(true);}
 string next=change.Value==null?"-":Digest(stage);
 if(old==next){if(File.Exists(stage))File.Delete(stage);}else{
 int index=rows.Count;string backup=P.Combine(job,index+".bak");
 if(old!="-"){File.Copy(change.Key,backup);if(Digest(backup)!=old)throw new IOException(change.Key);}
 if(Digest(change.Key)!=old)throw new IOException(change.Key);
 rows.Add(change.Key+"|"+old+"|"+next);}
 progress(++n,Math.Max(1,changes.Count*2));}
 if(rows.Count==0){Directory.Delete(job);return;}
 File.WriteAllLines(P.Combine(job,"manifest.txt"),rows);
 for(int i=0;i<rows.Count;i++){
 var values=rows[i].Split('|');if(Digest(values[0])!=values[1])throw new IOException(values[0]);
 WriteFile(values[0],values[2]=="-"?null:P.Combine(job,i+".after"));written.Add(i);progress(rows.Count+i+1,rows.Count*2);}
 File.WriteAllText(P.Combine(job,"complete"),"1");
 // Only INI snapshots are needed later to merge user changes during undo.
 for(int i=0;i<rows.Count;i++){string file=rows[i].Split('|')[0],stage=P.Combine(job,i+".after");if(!ini.Contains(file)&&file!=qt&&File.Exists(stage))File.Delete(stage);}
 }catch{
 // Roll back only files actually committed, preserving concurrent external edits.
 for(int k=written.Count-1;k>=0;k--){int i=written[k];var values=rows[i].Split('|');if(Digest(values[0])==values[2])WriteFile(values[0],values[1]=="-"?null:P.Combine(job,i+".bak"));}
 if(Directory.Exists(job))Directory.Move(job,job+".failed-"+Guid.NewGuid().ToString("N"));throw;}
 }
 public void Undo(string name){
 Check();string job=J(name);Guard(job);var rows=File.ReadAllLines(P.Combine(job,"manifest.txt"));
 var merges=new Dictionary<int,string>();var mergeDigests=new Dictionary<int,string>();
 try{
 for(int i=0;i<rows.Length;i++){
 var values=rows[i].Split('|');Guard(values[0]);string digest=Digest(values[0]),before=P.Combine(job,i+".bak"),after=P.Combine(job,i+".after");
 if(values[1]!="-"&&Digest(before)!=values[1])throw new IOException(before);
 if(digest!=values[2]&&digest!=values[1]){
 if((ini.Contains(values[0])||values[0]==qt)&&File.Exists(after)&&Digest(after)==values[2]&&File.Exists(values[0])){
 var edits=new Dictionary<string,Dictionary<string,string>>();
 foreach(string pair in new[]{@"Utility|custom_textures\default","Utility|custom_textures","INPUT|KeyOverlay","GENERAL|PresetPath"}){
 var parts=pair.Split('|');string old=Get(before,parts[0],parts[1]),set=Get(after,parts[0],parts[1]);
 if(old==set||Get(values[0],parts[0],parts[1])!=set)continue;
 if(!edits.ContainsKey(parts[0]))edits[parts[0]]=new Dictionary<string,string>();edits[parts[0]][parts[1]]=old.Length==0?null:old;}
 if(edits.Count>0){string merged=P.Combine(job,i+".merge-"+Guid.NewGuid().ToString("N"));merges[i]=merged;
 using(var output=File.Create(merged))IniEditor.Edit(values[0],output,edits);
 if(Digest(merged)==digest){File.Delete(merged);merges.Remove(i);}else{string snapshot=P.Combine(job,i+"."+P.GetRandomFileName());File.Copy(values[0],snapshot);if(Digest(snapshot)!=digest)throw new IOException(values[0]);mergeDigests[i]=digest;}}
 }else if(!Same(values[0],P.Combine(root,"LightingTweaks.ini")))throw new IOException(values[0]);}
 progress(i+1,rows.Length*2);}
 for(int i=rows.Length-1;i>=0;i--){var values=rows[i].Split('|');
 if(merges.ContainsKey(i)){
 // The retained snapshot must still match the file that was merged.
 // A caller cannot replace a newer user edit with a stale staged merge.
 if(Digest(values[0])!=mergeDigests[i])throw new IOException(values[0]);WriteFile(values[0],merges[i]);
 }else if(Digest(values[0])==values[2])WriteFile(values[0],values[1]=="-"?null:P.Combine(job,i+".bak"));
 progress(rows.Length*2-i,rows.Length*2);}
 foreach(string merged in merges.Values)if(File.Exists(merged))File.Delete(merged);merges.Clear();
 Directory.Move(job,P.Combine(store,"restored-"+Guid.NewGuid().ToString("N").Substring(0,12)));
 }finally{foreach(string merged in merges.Values)if(File.Exists(merged))File.Delete(merged);}}
 public void Textures(){
 Check();if(id==null||!File.Exists(qt))throw new IOException("Project Kafei • Play → Exit");
 string job="textures-"+id;if(managed){Undo(job);return;}
 var map=new Dictionary<string,Action<Stream>>(StringComparer.OrdinalIgnoreCase);
 var keys=new HashSet<string>(files.Select(Tex));string dst=P.Combine(dir,"Soska_MM3D");Guard(dst);
 if(Directory.Exists(dir))foreach(var f in Directory.GetFiles(dir,"*.png",SearchOption.AllDirectories))if(keys.Contains(Tex(f)))map[f]=null;
 foreach(var f in files)map[P.Combine(dst,f)]=Resource("png/"+f);
 var cfg=P.Combine(dir,"pack.json");if(!File.Exists(cfg))map[cfg]=Content(Encoding.UTF8.GetBytes("{\"author\":\"Soska Koyama\",\"version\":\"1.0\",\"description\":\"Brightness Tweaks\",\"options\":{\"skip_mipmap\":true,\"flip_png_files\":true,\"use_new_hash\":true}}"));
 if(Get(qt,"Utility","custom_textures")!="true")map[qt]=IniEditor.Change(qt,"Utility",new Dictionary<string,string>{{@"custom_textures\default","false"},{"custom_textures","true"}});
 ApplyFiles(job,map);}
 public void ResetPreset(){
 Check();Apply("preset-reset-"+DateTime.UtcNow.Ticks,new Dictionary<string,byte[]>{{P.Combine(root,"LightingTweaks.ini"),Bytes("LightingTweaks.ini")}});}
 public void RemovePreset(){
 Check();string presetPath=P.Combine(root,"LightingTweaks.ini");var changes=new Dictionary<string,Action<Stream>>();
 if(File.Exists(presetPath))changes[presetPath]=null;
 foreach(var file in ini){string selectedPath=Get(file,"GENERAL","PresetPath");
 if(selectedPath.Length>0&&Same(P.Combine(root,selectedPath),presetPath))changes[file]=IniEditor.Change(file,"GENERAL",new Dictionary<string,string>{{"PresetPath",""}});}
 ApplyFiles("preset-remove-"+DateTime.UtcNow.Ticks,changes);}
 public void Set(int code){
 Check();var changes=new Dictionary<string,Action<Stream>>();string p=P.Combine(root,"LightingTweaks.ini");
 if(code==0){if(!File.Exists(p))changes[p]=Resource("LightingTweaks.ini");else if(!ContainsText(p,"Techniques="))throw new IOException(p);}
 foreach(var f in ini)changes[f]=code==0?IniEditor.Change(f,"GENERAL",new Dictionary<string,string>{{"PresetPath",p}}):IniEditor.Change(f,"INPUT",new Dictionary<string,string>{{"KeyOverlay",code+",0,0,0"}});
 ApplyFiles("settings-"+DateTime.UtcNow.Ticks,changes);}
 public string Latest(){return Directory.Exists(store)?Directory.GetDirectories(store,"settings-*").Where(x=>!x.Contains(".restored-")&&!x.Contains(".failed-")&&File.Exists(P.Combine(x,"complete"))&&File.Exists(P.Combine(x,"manifest.txt"))).OrderByDescending(x=>x).Select(P.GetFileName).FirstOrDefault():null;}
 public void Setup(){
 Check();string b=J("ReShade-"+DateTime.UtcNow.Ticks);Guard(b);Directory.CreateDirectory(b);
 foreach(var f in Directory.GetFiles(root,"*.ini").Concat(Directory.Exists(P.Combine(root,"reshade-shaders"))?Directory.GetFiles(P.Combine(root,"reshade-shaders"),"*",SearchOption.AllDirectories):new string[0])){Guard(f);var t=P.Combine(b,f.Substring(root.Length+1));Directory.CreateDirectory(P.GetDirectoryName(t));File.Copy(f,t);}
 var tmp=P.Combine(P.GetTempPath(),"MM3D-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);string app=P.Combine(tmp,ReShadeSetup);
 try{File.WriteAllBytes(app,Bytes(P.GetFileName(app)));using(var proc=Process.Start(new ProcessStartInfo(app,"\""+exe+"\" --api vulkan"){UseShellExecute=true,WorkingDirectory=tmp})){proc.WaitForExit();}}finally{try{File.Delete(app);Directory.Delete(tmp);}catch{}}}
}
