using System;
using System.IO;
using System.Linq;
using System.Text;
class Tests{
 public static void ScanLocks(string game){
 string user=Path.Combine(game,"user"),id="0004000000125500";
 string textures=Path.Combine(user,"load","textures",id),config=Path.Combine(user,"config","qt-config.ini"),log=Path.Combine(user,"log","azahar_log.txt");
 Directory.CreateDirectory(textures);Directory.CreateDirectory(Path.GetDirectoryName(config));Directory.CreateDirectory(Path.GetDirectoryName(log));
 File.WriteAllText(config,"[Utility]\r\ncustom_textures=true\r\n");File.WriteAllText(Path.Combine(textures,"pack.json"),"{\"author\":\"Henriko\"}");
 File.WriteAllBytes(Path.Combine(textures,Engine.files[0]),Engine.Bytes("png/"+Engine.files[0]));
 File.WriteAllText(log,"Program ID: "+id+"\r\n");
 using(var writer=new FileStream(log,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete)){
 bool reproduced=false;try{File.ReadAllText(log);}catch(IOException error){reproduced=(error.HResult&0xFFFF)==32;}
 if(!reproduced)throw new Exception("Expected legacy log sharing regression");
 var detected=new Engine(game);if(!detected.valid||detected.id!=id||!detected.hen)throw new Exception("Shared emulator log must not invalidate installation");
 File.Move(log,log+".old");File.WriteAllText(log,"Program ID: "+id+"\r\n");
 if(new Engine(game).id!=id)throw new Exception("Log rotation");}
 using(var writer=new FileStream(log,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
 var detected=new Engine(game);if(!detected.valid||detected.id!=id||!detected.hen)throw new Exception("Exclusive optional log must use texture folder fallback");}
 using(var writer=new FileStream(config,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete)){
 if(Engine.Get(config,"Utility","custom_textures")!="true")throw new Exception("Shared configuration read");}
 }
 public static void Resources(){
 var folder=Path.Combine(Path.GetTempPath(),"MM3D-resource-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 try{
 byte[] installer=Engine.Bytes(Engine.ReShadeSetup);
 if(Engine.Hash(installer)!="BBC176D567B1C4F68B91F1362FB24F3F607104A494F431D99427C2D819551F5A")throw new Exception("ReShade installer integrity");
 if(Engine.data.Entries.Count(x=>x.Name.StartsWith("ReShade_Setup_"))!=1||Engine.files.Length!=710)throw new Exception("Resource bundle");
 string setup=Path.Combine(folder,Engine.ReShadeSetup);File.WriteAllBytes(setup,installer);
 if(System.Diagnostics.FileVersionInfo.GetVersionInfo(setup).ProductVersion!="6.9.1")throw new Exception("ReShade version");
 string target=Path.Combine(folder,"Project Kafei.exe"),applications=Path.Combine(folder,"ReShadeApps.ini"),config=Path.Combine(folder,"ReShade.ini");
 if(Engine.ReShadeEnabled(target,applications,5)||Engine.ReShadeEnabled(target,applications,6))throw new Exception("Absent ReShade configuration");
 File.WriteAllText(applications,target+"=1");
 if(!Engine.ReShadeEnabled(target,applications,5)||Engine.ReShadeEnabled(target,applications,6))throw new Exception("Legacy ReShade registration");
 File.WriteAllText(config,"[INPUT]\r\nKeyOverlay=36,0,0,0\r\n");File.Delete(applications);
 if(!Engine.ReShadeEnabled(target,applications,6)||Engine.ReShadeEnabled(target,applications,5))throw new Exception("Modern ReShade registration");
 File.Delete(config);if(Engine.ReShadeEnabled(target,applications,6))throw new Exception("Removed ReShade configuration");
 File.WriteAllText("resource-test.txt","ReShade 6.9.1 Addon version and SHA256: OK\r\nResource bundle (710 textures, one installer): OK\r\nLegacy and modern Vulkan configuration detection: OK\r\n");
 }finally{Directory.Delete(folder,true);}}
 public static void Run(StringBuilder report){
 var game=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Project Kafei");
 var test=Path.Combine(Path.GetTempPath(),"MM3D-test-"+Guid.NewGuid().ToString("N").Substring(0,12));Directory.CreateDirectory(test);
 try{
 File.Copy(Path.Combine(game,"Project Kafei.exe"),Path.Combine(test,"Project Kafei.exe"));
 string q=Path.Combine(test,@"user\config\qt-config.ini");Directory.CreateDirectory(Path.GetDirectoryName(q));File.WriteAllText(q,"[Utility]\r\ncustom_textures=false\r\n[Other]\r\nvalue=1");
 var d=Path.Combine(test,@"user\load\textures\0004000000125500");Directory.CreateDirectory(d);
 Func<Engine> scan=()=>new Engine(test);var x=scan();if(!x.valid)throw new Exception("validation");
 x.Textures();if(!scan().installed)throw new Exception("install");File.AppendAllText(q,"\r\nnew_setting=yes");scan().Textures();if(!File.ReadAllText(q).Contains("new_setting=yes"))throw new Exception("merge");if(File.Exists(Path.Combine(d,"pack.json"))||Engine.Get(q,"Utility","custom_textures")!="false")throw new Exception("restore");report.AppendLine("Standalone OK");
 var source=Path.Combine(game,@"user\load\textures\0004000000125500");File.Copy(Path.Combine(source,"pack.json"),Path.Combine(d,"pack.json"));
 var targets=Directory.GetFiles(source,"*.png",SearchOption.AllDirectories).Where(f=>Engine.files.Contains(Path.GetFileName(f))).ToArray();
 foreach(var f in targets)File.Copy(f,Path.Combine(d,Path.GetFileName(f)));
 scan().Textures();if(Directory.GetFiles(d,"*.png",SearchOption.AllDirectories).Length!=710)throw new Exception("collision");
 scan().Textures();foreach(var f in targets)if(!File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(Path.Combine(d,Path.GetFileName(f)))))throw new Exception("restore");
 report.AppendLine("Combined restored "+targets.Length);
 foreach(var f in x.ini)File.WriteAllText(f,"[GENERAL]\r\nPresetPath=old.ini\r\n[INPUT]\r\nKeyOverlay=36,0,0,0\r\n");
 x.Set(0);scan().Set(56);if(scan().key!=56||x.ini.Any(f=>!Engine.Get(f,"GENERAL","PresetPath").EndsWith("LightingTweaks.ini")))throw new Exception("set");
 File.AppendAllText(x.ini[1],"[STYLE]\r\nTheme=3\r\n");x.Undo(x.Latest());x.Undo(x.Latest());if(!File.ReadAllText(x.ini[1]).Contains("Theme=3"))throw new Exception("style");if(scan().key!=36||x.ini.Any(f=>Engine.Get(f,"GENERAL","PresetPath")!="old.ini"))throw new Exception("undo");
 report.AppendLine("INI x2 OK");}finally{if(test.StartsWith(Path.GetTempPath())&&Path.GetFileName(test).StartsWith("MM3D-test-"))Directory.Delete(test,true);}
 }
}
