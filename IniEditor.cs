using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

// Copies untouched byte ranges verbatim, including arbitrarily long Qt state lines.
// Only section/key prefixes and replacement values are held in memory.
static class IniEditor {
 sealed class Line {
  public long Start,ContentEnd,End;public string Prefix;public bool CrLf;
 }
 static IEnumerable<Line> Lines(Stream input){
  var buffer=new byte[65536];var prefix=new byte[4096];int used=0,count,last=-1;long start=0,position=0;
  while((count=input.Read(buffer,0,buffer.Length))!=0){
   for(int i=0;i<count;i++){
    byte value=buffer[i];position++;
    if(value==10){
     yield return new Line{Start=start,ContentEnd=position-(last==13?2:1),End=position,Prefix=Encoding.UTF8.GetString(prefix,0,used),CrLf=last==13};
     start=position;used=0;last=-1;
    }else{if(used<prefix.Length)prefix[used++]=value;last=value;}
   }
  }
  if(position>start)yield return new Line{Start=start,ContentEnd=position,End=position,Prefix=Encoding.UTF8.GetString(prefix,0,used)};
 }
 sealed class Output {
  readonly Stream target;readonly byte[] buffer=new byte[65536];int last=-1;
  public string Newline="\n";
  public Output(Stream target){this.target=target;}
  public void Text(string value){byte[] bytes=Encoding.UTF8.GetBytes(value);target.Write(bytes,0,bytes.Length);if(bytes.Length>0)last=bytes[bytes.Length-1];}
  public void Break(){if(last!=-1&&last!=10)Text(Newline);}
  public void Copy(Stream source,long start,long end){
   source.Position=start;long remaining=end-start;
   while(remaining>0){int count=source.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));if(count==0)throw new EndOfStreamException();target.Write(buffer,0,count);last=buffer[count-1];remaining-=count;}
  }
 }
 public static void Edit(string file,Stream target,Dictionary<string,Dictionary<string,string>> edits){
  var groups=new Dictionary<string,Dictionary<string,string>>(StringComparer.OrdinalIgnoreCase);
  foreach(var group in edits)groups[group.Key]=new Dictionary<string,string>(group.Value,StringComparer.OrdinalIgnoreCase);
  var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  Dictionary<string,string> active=null;var output=new Output(target);bool newlineKnown=false;
  Action finish=()=>{if(active!=null)foreach(var pair in active)if(pair.Value!=null&&!seen.Contains(pair.Key)){output.Break();output.Text(pair.Key+"="+pair.Value+output.Newline);}active=null;seen.Clear();};
  if(File.Exists(file))using(var scanner=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
  using(var source=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
   int first=scanner.ReadByte(),second=scanner.ReadByte();
   if(first==255&&second==254||first==254&&second==255||first==0&&second==0)throw new InvalidDataException("INI configuration must use UTF-8.");
   scanner.Position=0;
   foreach(var line in Lines(scanner)){
    if(!newlineKnown&&line.End>line.ContentEnd){output.Newline=line.CrLf?"\r\n":"\n";newlineKnown=true;}
    string prefix=line.Prefix;
    if(line.Start==0&&prefix.StartsWith("\uFEFF",StringComparison.Ordinal))prefix=prefix.Substring(1);
    if(prefix.StartsWith("[",StringComparison.Ordinal)){
     finish();int close=prefix.IndexOf(']');
     if(close>0){string group=prefix.Substring(1,close-1);Dictionary<string,string> values;if(groups.TryGetValue(group,out values)&&visited.Add(group))active=values;}
    }
    int equals=prefix.IndexOf('=');string replacement;
    string key=equals<0?null:prefix.Substring(0,equals).TrimEnd(' ','\t');
    if(active!=null&&key!=null&&active.TryGetValue(key,out replacement)){
     seen.Add(key);
     if(replacement!=null){output.Text(key+"="+replacement);output.Copy(source,line.ContentEnd,line.End);}
    }else output.Copy(source,line.Start,line.End);
   }
  }
  finish();
  foreach(var group in groups)if(!visited.Contains(group.Key)){
   bool hasValues=false;foreach(var pair in group.Value)if(pair.Value!=null)hasValues=true;
   if(!hasValues)continue;output.Break();output.Text("["+group.Key+"]"+output.Newline);
   foreach(var pair in group.Value)if(pair.Value!=null)output.Text(pair.Key+"="+pair.Value+output.Newline);
  }
 }
 public static Action<Stream> Change(string file,string group,Dictionary<string,string> values){
  return output=>Edit(file,output,new Dictionary<string,Dictionary<string,string>>{{group,values}});
 }
}
