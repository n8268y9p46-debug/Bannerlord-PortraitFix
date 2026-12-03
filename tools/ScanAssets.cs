using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
class ScanAssets{
 static void Main(string[] args){
 var stock=new Dictionary<Guid,string>();
 var owners=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(var d in Directory.GetDirectories(args[0]).OrderBy(p=>Path.GetFileName(p)=="Native"?0:1)){
 string module=Path.GetFileName(d);var dir=Path.Combine(d,"AssetPackages");if(!Directory.Exists(dir))continue;
 foreach(var file in Directory.GetFiles(dir,"*.tpac")){
 try { using(var r=new BinaryReader(File.OpenRead(file))){
 if(r.ReadUInt32()!=0x43415054) throw new InvalidDataException(file);
 var v=r.ReadUInt32();r.ReadBytes(16);var count=r.ReadInt32();var end=r.ReadUInt32();r.ReadUInt32();
 for(int i=0;i<count;i++){
 var type=new Guid(r.ReadBytes(16));var id=new Guid(r.ReadBytes(16));
 if(v>1)r.ReadUInt32();var len=r.ReadInt32();if(len<0||len>65535)throw new InvalidDataException(file);
 var name=Encoding.UTF8.GetString(r.ReadBytes(len));
 var meta=r.ReadInt64();r.BaseStream.Seek(meta+8,SeekOrigin.Current);int seg=r.ReadInt32();r.BaseStream.Seek(seg*69L,SeekOrigin.Current);int deps=r.ReadInt32();r.BaseStream.Seek(deps*48L,SeekOrigin.Current);
 if(module=="Native"){stock[id]=name;owners[type+" "+name]=name;}
 else if(module!="NavalDLC"&&module!="SandBox"){
 string native; if(stock.TryGetValue(id,out native)||owners.TryGetValue(type+" "+name,out native))Console.WriteLine(module+"\t"+name+"\t"+native+"\t"+type);
 }
 }
 if(r.BaseStream.Position!=36L+end)Console.Error.WriteLine("header boundary "+Path.GetFileName(file)+" "+r.BaseStream.Position+" "+end);
 }}catch(Exception ex){Console.Error.WriteLine(file+" "+ex.GetType()+" "+ex.Message);} }}
 }
}

