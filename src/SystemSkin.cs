using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

class SystemSkin {
 [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool SystemParametersInfo(uint action,uint param,IntPtr ptr,uint update);
 public class Value {public string path; public RegistryValueKind kind;}
 public class Pair {public Value arrow,hand; public int? size; public bool sizeSaved,onlySize;}
 public static int Size(){return Read().size??32;}
 static string backup{get{return Path.Combine(Engine.Home,"original.json");}}
 public static bool CanRestore{get{return File.Exists(backup);}}
#if QA
 public static Pair fake=new Pair{arrow=new Value{path=@"%SystemRoot%\Cursors\aero_arrow.cur",kind=RegistryValueKind.ExpandString},hand=new Value{path=null},size=32,sizeSaved=true};
 static Pair Read(){return fake;}
 static void Write(Pair p){fake=p;}
#else
 static Value ReadOne(RegistryKey k,string key){
  object o=k.GetValue(key,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
  if(o!=null&&!(o is string))throw new Exception("当前光标配置异常，已保留原设置。");
  return new Value{path=(string)o,kind=o==null?RegistryValueKind.String:k.GetValueKind(key)};
 }
 static Pair Read(){
  using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
   object raw=k.GetValue("CursorBaseSize");
   if(raw!=null&&!(raw is int))throw new Exception("无法读取系统指针大小，未修改设置。");
   return new Pair{arrow=ReadOne(k,"Arrow"),hand=ReadOne(k,"Hand"),size=(int?)raw,sizeSaved=true};
  }
 }
 static void Put(RegistryKey k,string name,Value value){
  if(value.path==null)k.DeleteValue(name,false);else k.SetValue(name,value.path,value.kind);
 }
 static void Write(Pair p){
  var before=Read();
  if(p.size!=before.size){
   if(!SystemParametersInfo(0x2029,0,new IntPtr(p.size??32),1))
    throw new Exception("Windows 未能调整指针大小，请尝试其他尺寸。");
  }
  using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors",true)){
   if(!p.size.HasValue&&before.size.HasValue)k.DeleteValue("CursorBaseSize",false);
   if(before.arrow.path!=p.arrow.path||before.arrow.kind!=p.arrow.kind)Put(k,"Arrow",p.arrow);
   if(before.hand.path!=p.hand.path||before.hand.kind!=p.hand.kind)Put(k,"Hand",p.hand);
   k.Flush();
  }
  if(!SystemParametersInfo(0x57,0,IntPtr.Zero,2))throw new Exception("Windows 未能刷新光标。");
 }
#endif
 public static string Current(){
  var p=Read();
  foreach(string path in new[]{p.arrow.path,p.hand.path}){
   if(path!=null&&path.StartsWith(Engine.Data+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
    return Path.GetFileName(Path.GetDirectoryName(path));
  }
  return "";
 }
 static Value Target(Item x,string role,string file,Value original){
  if(file==null)return original;
  if(file!=role+".ani"&&file!=role+".cur")throw new Exception("光标类型异常。");
  string path=Path.Combine(Engine.Dir(x.id),file);
  if(!File.Exists(path))throw new Exception("本地光标已丢失，请重新下载。");
  return new Value{path=path,kind=RegistryValueKind.String};
 }
 public static void Change(Item x,int requested=0,bool onlySize=false){
  var prev=Read();
  bool restore=x==null&&!onlySize;
  if(!restore&&requested!=0&&(requested<16||requested>256))throw new Exception("指针大小超出范围。");
  string prior=CanRestore?File.ReadAllText(backup):null;
  if(restore&&prior==null)throw new Exception("还没有可还原的记录。");
  var orig=Engine.Json().Deserialize<Pair>(prior??Engine.Json().Serialize(prev));
  if(!orig.sizeSaved){orig.size=prev.size;orig.sizeSaved=true;}
  if(prior==null)orig.onlySize=onlySize;
  if(orig.onlySize){
   orig.arrow=prev.arrow;orig.hand=prev.hand;
   if(x!=null)orig.onlySize=false;
  }
  var next=restore?orig:new Pair{
   arrow=onlySize?prev.arrow:Target(x,"arrow",x.arrow,orig.arrow),
   hand=onlySize?prev.hand:Target(x,"hand",x.hand,orig.hand),
   size=requested==0||requested==(prev.size??32)?prev.size:(int?)requested,sizeSaved=true};
  if(!restore)Engine.Save(backup,Engine.Json().Serialize(orig));
  try{
   Write(next);
   var now=Read();
   if(next.arrow.path!=now.arrow.path||next.hand.path!=now.hand.path||next.size!=now.size)throw new Exception("Windows 未保存这次更改，请尝试其他尺寸。");
  }catch{
   Write(prev);
   if(prior==null)File.Delete(backup);else if(!restore)Engine.Save(backup,prior);
   throw;
  }
  if(restore)File.Delete(backup);
 }
}
