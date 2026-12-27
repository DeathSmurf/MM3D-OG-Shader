using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

// Find section headers in byte blocks without constructing strings for unrelated keys.
// Cache offsets, not values: settings are always read from the current file.
static class IniLookup {
 sealed class Location {public long Length,Start;public DateTime Modified;}
 static readonly object gate=new object();
 static readonly Dictionary<string,Location> locations=new Dictionary<string,Location>(StringComparer.OrdinalIgnoreCase);
 static long FindStart(FileStream input,string group){
  var buffer=new byte[65536];var header=new byte[512];int count,previous=-1;long position=0;
  string expected="["+group+"]";
  while((count=input.Read(buffer,0,buffer.Length))>0){
   long resume=input.Position;int offset=0;
   while(offset<count){
    int index=Array.IndexOf(buffer,(byte)'[',offset,count-offset);if(index<0)break;offset=index+1;
    bool bom=position==0&&index==3&&buffer[0]==239&&buffer[1]==187&&buffer[2]==191;
    if(position+index!=0&&!bom&&(index>0?buffer[index-1]:previous)!=10)continue;
    input.Position=position+index;int size=input.Read(header,0,header.Length);
    string prefix=Encoding.UTF8.GetString(header,0,size);
    if(prefix.StartsWith(expected,StringComparison.OrdinalIgnoreCase)){
     int newline=Array.IndexOf(header,(byte)10,0,size);
     if(newline>=0)return position+index+newline+1;
     // A section header can have a very long trailing comment.
     int read;while((read=input.Read(header,0,header.Length))>0){newline=Array.IndexOf(header,(byte)10,0,read);if(newline>=0)return input.Position-read+newline+1;}
     return input.Length;
    }
    input.Position=resume;
   }
   previous=buffer[count-1];position+=count;
  }
  return -1;
 }
 static IEnumerable<string> Lines(Stream input){
  using(var reader=new StreamReader(input,Encoding.UTF8,true)){
   var buffer=new char[8192];var line=new StringBuilder();bool oversized=false;int count;
   while((count=reader.Read(buffer,0,buffer.Length))>0)for(int i=0;i<count;i++){
    char value=buffer[i];
    if(value=='\n'){if(!oversized)yield return line.ToString().TrimEnd('\r');line.Clear();oversized=false;}
    else if(!oversized){if(line.Length<16384)line.Append(value);else{line.Clear();oversized=true;}}
   }
   if(!oversized&&line.Length>0)yield return line.ToString().TrimEnd('\r');
  }
 }
 public static string Get(string file,string group,string name){
  if(!File.Exists(file))return "";
  var info=new FileInfo(file);DateTime modified=info.LastWriteTimeUtc;long length=info.Length;
  string key=Path.GetFullPath(file)+"|"+group;Location location;
  using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   int first=input.ReadByte(),second=input.ReadByte();input.Position=0;
   bool unicode=first==255&&second==254||first==254&&second==255||first==0&&second==0;
   if(!unicode){
    lock(gate){if(!locations.TryGetValue(key,out location)||location.Length!=length||location.Modified!=modified)location=null;}
    if(location==null){
     location=new Location{Length=length,Modified=modified,Start=FindStart(input,group)};
     if(input.Length==length&&File.GetLastWriteTimeUtc(file)==modified)lock(gate){if(locations.Count>=64)locations.Clear();locations[key]=location;}
    }
    if(location.Start<0)return "";input.Position=location.Start;
   }
   bool inside=!unicode;
   foreach(string line in Lines(input)){
    if(line.StartsWith("[",StringComparison.Ordinal)){
     if(inside)return "";inside=line.StartsWith("["+group+"]",StringComparison.OrdinalIgnoreCase);continue;
    }
    if(!inside)continue;int equals=line.IndexOf('=');
    if(equals>=0&&String.Equals(line.Substring(0,equals).TrimEnd(' ','\t'),name,StringComparison.OrdinalIgnoreCase))return line.Substring(equals+1).Trim().Trim('"');
   }
  }
  return "";
 }
}
