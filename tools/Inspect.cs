using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
class Inspect {
 static int Main(string[] args) {
  var bin=@"bin\Win64_Shipping_Client";
  var game=args[0]; var dll="MixMashChineseFantasyArmorPack";
  var dirs=new[]{Path.Combine(game,bin),Path.Combine(game,"Modules","Bannerlord.Harmony",bin),Path.Combine(game,"Modules","Native",bin),Path.Combine(game,"Modules","SandBox",bin),Path.Combine(game,"Modules",dll,bin)};
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var path=dirs.Select(d=>Path.Combine(d,new AssemblyName(e.Name).Name+".dll")).FirstOrDefault(File.Exists);return path==null?null:Assembly.LoadFrom(path);};
  try {
   var asm=Assembly.LoadFrom(Path.Combine(dirs.Last(),dll+".dll"));
   RuntimeHelpers.RunModuleConstructor(asm.ManifestModule.ModuleHandle);
   var type=asm.GetType(dll+".SubModule",true);
   if(args[1]=="targets"){
    var instance=Activator.CreateInstance(type);
    foreach(var n in new[]{"ApplyScalingPatch","ApplyTableauOnTickPatch"}){
      try{type.GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(instance,null);}catch(Exception e){Console.WriteLine(n+" "+e.GetBaseException().GetType().Name);}
    }
    var h=AppDomain.CurrentDomain.GetAssemblies().First(a=>a.GetName().Name=="0Harmony").GetType("HarmonyLib.Harmony");
    foreach(var target in (System.Collections.IEnumerable)h.GetMethod("GetAllPatchedMethods").Invoke(null,null))Console.WriteLine(((MethodBase)target).DeclaringType+"."+target);
    return 0;
   }
   var ops=typeof(OpCodes).GetFields().Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)).ToDictionary(o=>o.Value);
   foreach(var name in args.Skip(1)){
    var method=type.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static);
    Console.WriteLine(name); var bytes=method.GetMethodBody().GetILAsByteArray();
    int lastInt=0; using(var r=new BinaryReader(new MemoryStream(bytes))) while(r.BaseStream.Position<bytes.Length){
      var pos=r.BaseStream.Position;short key=r.ReadByte();if(key==254)key=(short)(0xfe00|r.ReadByte());
      var op=ops[key];string value="";
      switch(op.OperandType){
       case OperandType.InlineNone:break;
       case OperandType.InlineSwitch:var n=r.ReadInt32();if(n<0||n>bytes.Length/4)throw new FormatException();r.ReadBytes(4*n);break;
       case OperandType.ShortInlineVar:case OperandType.ShortInlineI:case OperandType.ShortInlineBrTarget:value=r.ReadByte().ToString();break;
       case OperandType.InlineVar:value=r.ReadUInt16().ToString();break;
       case OperandType.InlineI8:case OperandType.InlineR:value=r.ReadInt64().ToString();break;
       case OperandType.InlineMethod:case OperandType.InlineTok:case OperandType.InlineType:case OperandType.InlineField:
        var member=asm.ManifestModule.ResolveMember(r.ReadInt32()); value=member.DeclaringType+"."+member.Name;
        var getter=member as MethodInfo;
        if(getter!=null && getter.IsStatic && (getter.DeclaringType==null || getter.DeclaringType.Name=="<Module>") && getter.IsGenericMethod && getter.ReturnType==typeof(string) && getter.GetParameters().Length==1) {
          value+=" STRING="+(string)getter.Invoke(null,new object[]{Convert.ChangeType((getter.GetParameters()[0].ParameterType==typeof(uint))?(object)unchecked((uint)lastInt):lastInt,getter.GetParameters()[0].ParameterType)});
        }
        break;
       case OperandType.InlineString:value=asm.ManifestModule.ResolveString(r.ReadInt32());break;
       default:lastInt=r.ReadInt32();value=lastInt.ToString();break;
      }
      Console.WriteLine(pos.ToString("X4")+" "+op.Name+" "+value);
    }
   } return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex.GetType()+" "+ex.Message);return 1;}
 }
}


