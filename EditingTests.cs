using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;

partial class App {
 static string FileDigest(string file){using(var input=File.OpenRead(file))using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(input));}
 static Dictionary<string,string> Values(string key,string value){return new Dictionary<string,string>{{key,value}};}
 static void TestEditing(int size){
 string folder=Path.Combine(Path.GetTempPath(),"MM3D-edit-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 string file=Path.Combine(folder,"qt-config.ini"),other=Path.Combine(folder,"other.ini"),edited=Path.Combine(folder,"edited.ini");
 var engine=new Engine(""){root=folder,store=Path.Combine(folder,"backups"),valid=true,qt=file,ini=new[]{other}};
 var report=new StringBuilder();
 try{
 string[] inputs={"","[Utility]","\uFEFF[Utility]\r\nkey=old\r\nkeep=á漢字\r\n", "[Utility]\nkey=one\nkey=two\n[Other]\r\nkey=untouched\r\n", "[Other]\nkey=untouched"};
 foreach(string input in inputs){
 File.WriteAllBytes(file,Encoding.UTF8.GetBytes(input));string original=FileDigest(file);
 string job="small-"+Guid.NewGuid().ToString("N");engine.ApplyFiles(job,new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","new"))}});
 if(Engine.Get(file,"Utility","key")!="new"||input.Contains("untouched")&&Engine.Get(file,"Other","key")!="untouched")throw new Exception("INI edit compatibility");
 engine.Undo(job);if(FileDigest(file)!=original)throw new Exception("Byte-exact undo");}
 File.WriteAllText(file,"[Utility]\r\nkey=old\nkey=two\r\n[Other]\nkey=stay",new UTF8Encoding(true));
 using(var output=File.Create(edited))IniEditor.Change(file,"Utility",Values("key","new"))(output);
 if(File.ReadAllText(edited)!="[Utility]\r\nkey=new\nkey=new\r\n[Other]\nkey=stay"||File.ReadAllBytes(edited)[0]!=0xEF)throw new Exception("Mixed line endings or duplicate keys");
 File.Delete(file);engine.ApplyFiles("missing",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","new"))}});engine.Undo("missing");if(File.Exists(file))throw new Exception("Missing file restoration");
 File.WriteAllText(file,"[Utility]\r\nkey=old\r\n",Encoding.Unicode);string utf16Digest=FileDigest(file);
 try{engine.ApplyFiles("unsupported-encoding",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","new"))}});throw new Exception("Expected encoding rejection");}catch(InvalidDataException){}
 if(FileDigest(file)!=utf16Digest)throw new Exception("Unsupported encoding was modified");
 report.AppendLine("Empty/missing INI, BOM, Unicode, mixed line endings, duplicate keys and byte-exact undo: OK");

 // Fail after the first commit, and verify both files retain their original bytes.
 File.WriteAllText(file,"[Utility]\nkey=old\n");File.WriteAllText(other,"[INPUT]\nKeyOverlay=36,0,0,0\n");
 string initial=FileDigest(file),initialOther=FileDigest(other);bool injected=false;
 engine.progress=(done,total)=>{if(done==3){injected=true;throw new IOException("Injected commit failure");}};
 try{engine.ApplyFiles("rollback",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","new"))},{other,IniEditor.Change(other,"INPUT",Values("KeyOverlay","56,0,0,0"))}});throw new Exception("Expected failure");}catch(IOException){if(!injected)throw;}
 engine.progress=delegate{};if(FileDigest(file)!=initial||FileDigest(other)!=initialOther)throw new Exception("Rollback failed");
 // A failure while staging must leave the destination untouched.
 try{engine.ApplyFiles("staging-failure",new Dictionary<string,Action<Stream>>{{file,output=>{output.WriteByte(1);throw new IOException("Injected staging failure");}}});throw new Exception("Expected failure");}catch(IOException){}
 if(FileDigest(file)!=initial)throw new Exception("Staging failure modified destination");
 report.AppendLine("Staging failure and partial commit rollback: OK");

 engine.ApplyFiles("unchanged",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","old"))}});
 if(Directory.Exists(engine.J("unchanged")))throw new Exception("No-op created a backup job");
 engine.progress=(done,total)=>{if(done==1)File.WriteAllText(file,"[Utility]\nkey=user-edit\n");};
 try{engine.ApplyFiles("settings-conflict",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("key","new"))}});throw new Exception("Expected conflict");}catch(IOException){}
 engine.progress=delegate{};
 if(Engine.Get(file,"Utility","key")!="user-edit"||engine.Latest()!=null)throw new Exception("Concurrent change or failed-job filtering");
 File.WriteAllText(file,"[Utility]\ncustom_textures=false\n");
 engine.ApplyFiles("user-changes",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("custom_textures","true"))}});
 File.WriteAllText(file,"[Utility]\ncustom_textures=manual\n[Other]\nvalue=keep\n");
 engine.Undo("user-changes");
 if(Engine.Get(file,"Utility","custom_textures")!="manual"||Engine.Get(file,"Other","value")!="keep")throw new Exception("Manual key change overwritten");
 engine.ApplyFiles("corrupt-backup",new Dictionary<string,Action<Stream>>{{file,IniEditor.Change(file,"Utility",Values("custom_textures","true"))}});
 string protectedDigest=FileDigest(file);File.AppendAllText(Path.Combine(engine.J("corrupt-backup"),"0.bak"),"corruption");
 try{engine.Undo("corrupt-backup");throw new Exception("Expected backup validation failure");}catch(IOException){}
 if(FileDigest(file)!=protectedDigest)throw new Exception("Invalid backup modified destination");
 report.AppendLine("No-op, concurrent modification, manual key preservation and corrupt-backup protection: OK");

 using(var writer=new StreamWriter(file,false,new UTF8Encoding(true))){
 writer.Write("[UI]\r\nstate=");string block=new string('x',65536);for(int i=0;i<size*16;i++)writer.Write(block);
 writer.Write("\r\n[Utility]\r\ncustom_textures=false\r\ncustom_textures\\default=true");}
 string largeOriginal=FileDigest(file);long originalLength=new FileInfo(file).Length;
 using(var process=Process.GetCurrentProcess()){
 process.Refresh();long startPrivate=process.PrivateMemorySize64;
 // Sample while the operation runs, not only after garbage collection.
 long peakPrivate=startPrivate,peakManaged=GC.GetTotalMemory(false);
 object sync=new object();
 var sampler=new System.Threading.Timer(state=>{lock(sync){process.Refresh();peakPrivate=Math.Max(peakPrivate,process.PrivateMemorySize64);peakManaged=Math.Max(peakManaged,GC.GetTotalMemory(false));}},null,0,10);
 try{
 if(Engine.PresetStatus(file)!=PresetKind.Modified)throw new Exception("Oversized preset check");
 var change=IniEditor.Change(file,"Utility",new Dictionary<string,string>{{"custom_textures","true"},{@"custom_textures\default","false"}});
 engine.ApplyFiles("large-direct",new Dictionary<string,Action<Stream>>{{file,change}});
 if(Engine.Get(file,"Utility","custom_textures")!="true")throw new Exception("Large edit");
 engine.Undo("large-direct");if(FileDigest(file)!=largeOriginal)throw new Exception("Large byte-exact restore");
 engine.ApplyFiles("large-merge",new Dictionary<string,Action<Stream>>{{file,change}});
 File.AppendAllText(file,"\r\n[Other]\r\nvalue=keep-me\r\n",new UTF8Encoding(false));
 engine.Undo("large-merge");
 if(Engine.Get(file,"Other","value")!="keep-me"||Engine.Get(file,"Utility","custom_textures")!="false"||Engine.Get(file,"Utility",@"custom_textures\default")!="true")throw new Exception("Large merge");
 // Compare every original byte, allowing only the unrelated appended section.
 string backup=Directory.GetFiles(engine.store,"0.bak",SearchOption.AllDirectories).First(f=>new FileInfo(f).Length==originalLength&&FileDigest(f)==largeOriginal);
 using(var expected=File.OpenRead(backup))using(var actual=File.OpenRead(file)){var a=new byte[65536];var b=new byte[65536];int count;while((count=expected.Read(a,0,a.Length))!=0){int offset=0;while(offset<count){int got=actual.Read(b,offset,count-offset);if(got==0)throw new Exception("Truncated merge");offset+=got;}for(int i=0;i<count;i++)if(a[i]!=b[i])throw new Exception("Unrelated bytes changed");}}
 }finally{using(var stopped=new System.Threading.ManualResetEvent(false)){sampler.Dispose(stopped);stopped.WaitOne();}}
 lock(sync){process.Refresh();peakPrivate=Math.Max(peakPrivate,process.PrivateMemorySize64);peakManaged=Math.Max(peakManaged,GC.GetTotalMemory(false));
 report.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"INI size: {0:F2} MiB\r\nPeak private memory sampled: {1:F2} MiB (growth {2:F2} MiB)\r\nPeak managed memory sampled: {3:F2} MiB\r\n",originalLength/1048576.0,peakPrivate/1048576.0,(peakPrivate-startPrivate)/1048576.0,peakManaged/1048576.0);
 if(peakPrivate-startPrivate>64L*1024*1024||peakManaged>64L*1024*1024)throw new Exception("Large editing memory regression");}
 }
 report.AppendLine("Large edit, staged snapshots, direct undo and merge preserving unrelated bytes: OK");
 File.WriteAllText(size>=512?"large-editing-test.txt":"editing-test.txt",report.ToString());
 }finally{Directory.Delete(folder,true);}
 }
}
