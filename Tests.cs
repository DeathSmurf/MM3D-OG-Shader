using System;
using System.IO;
using System.Linq;
using System.Text;
class Tests{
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
