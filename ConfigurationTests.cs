using System;
using System.IO;
using System.Text;
using System.Diagnostics;

partial class App {
 static void TestConfiguration(){
 string folder=Path.Combine(Path.GetTempPath(),"MM3D-config-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
 string file=Path.Combine(folder,"qt-config.ini");
 try{
 // A giant unrelated Qt value must not become one giant managed string.
 using(var writer=new StreamWriter(file,false,new UTF8Encoding(true))){
 writer.Write("[UI]\r\nstate=");string chunk=new string('x',8192);
 for(int i=0;i<8192;i++)writer.Write(chunk);
 writer.Write("\r\n[Utility]\r\ncustom_textures = true\r\ncustom_textures\\default=false\r\n[Other]\r\ncustom_textures=wrong\r\n");}
 GC.Collect();long before=GC.GetTotalMemory(true);
 if(Engine.Get(file,"utility","CUSTOM_TEXTURES")!="true"||Engine.Get(file,"Utility",@"custom_textures\default")!="false"||Engine.Get(file,"Utility","missing")!="")throw new Exception("Large configuration lookup");
 if(GC.GetTotalMemory(false)-before>8*1024*1024)throw new Exception("Configuration lookup allocated an oversized string");
 File.WriteAllText(file,"[Other]\nvalue=wrong\n[Utility]\nkey = \"value\"\nkey=second\n",new UTF8Encoding(false));
 if(Engine.Get(file,"Utility","key")!="value"||Engine.Get(file,"Missing","key")!=""||Engine.Get(file+".missing","Utility","key")!="")throw new Exception("INI lookup compatibility");
 File.WriteAllText(file,"[Utility]\r\nkey=last",new UTF8Encoding(true));
 if(Engine.Get(file,"Utility","key")!="last")throw new Exception("BOM and unterminated final line");
 File.WriteAllText(file,new string('x',65534)+"\n[Utility]\nkey=boundary\n",new UTF8Encoding(false));
 if(Engine.Get(file,"Utility","key")!="boundary")throw new Exception("Header spanning a byte-block boundary");
 File.WriteAllText(file,"[Utility]\nkey=Unicode\n",Encoding.Unicode);
 if(Engine.Get(file,"Utility","key")!="Unicode")throw new Exception("UTF-16 query compatibility");
 using(var writer=new StreamWriter(file,false,new UTF8Encoding(true))){
 writer.Write("[Controls]\r\n");string block="";for(int i=0;i<1024;i++)block+="profiles\\123456\\name=Default\r\n";
 for(int i=0;i<2048;i++)writer.Write(block);
 writer.Write("[Utility]\r\ncustom_textures=true\r\n");}
 var clock=Stopwatch.StartNew();
 if(Engine.Get(file,"Utility","custom_textures")!="true")throw new Exception("Millions of unrelated profile lines");
 long cold=clock.ElapsedMilliseconds;clock.Restart();
 for(int i=0;i<100;i++)if(Engine.Get(file,"Utility","custom_textures")!="true")throw new Exception("Repeated indexed query");
 long repeated=clock.ElapsedMilliseconds;
 File.WriteAllText(file,"[Utility]\ncustom_textures=false\n",new UTF8Encoding(false));
 if(Engine.Get(file,"Utility","custom_textures")!="false")throw new Exception("Stale section offset after replacing configuration");
 File.WriteAllText("configuration-test.txt","64 MiB unrelated INI line: bounded allocation OK\r\nCase, section boundaries, duplicate keys, quotes, BOM, LF/CRLF and missing files: OK\r\nByte-block boundary and UTF-16 queries: OK\r\n2,097,152 short profile lines: cold lookup "+cold+" ms; 100 cached-offset lookups "+repeated+" ms\r\nChanged file invalidates cached section offset: OK\r\n");
 }finally{Directory.Delete(folder,true);}
 }
}
