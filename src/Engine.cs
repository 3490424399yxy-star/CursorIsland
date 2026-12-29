using System;
using System.Net;
using System.Net.Http;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32;

class Item {
 public string id,name,cat,img,slug,arrow,hand;
 public bool anim;
 public int ax,ay,hx,hy;
 public string[] frames;
 public int[] rates;
 public string pointer;
}
class Raw {
 public class Group { public string slug; }
 public class Point { public int offsetX, offsetY; }
 public class Config { public string name; public bool isAnimated; public int id; public Point cursor,pointer; }
 public Group collection;
 public Config cursorConfig;
}
class Engine {
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CursorIsland");
 public static string Data {get{return Path.Combine(Home,"Library");}}
 public static string Cache {get{return Path.Combine(Home,"Cache");}}
 public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=32000000};}
 public static void Init(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  ServicePointManager.DefaultConnectionLimit=8;
  Directory.CreateDirectory(Data);Directory.CreateDirectory(Cache);
 }
 public static void Save(string path,string s){
  string t=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllText(t,s);
  if(File.Exists(path)) File.Replace(t,path,null); else File.Move(t,path);
 }
 public static string Key(string url){
  using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(url))).Replace("-","").Substring(0,32);
 }
 public const string Site="https://sweezy-cursors.com";
 static HttpClient Client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(30)};
 public static async Task<byte[]> Get(string url,int max){
  try{return await Fetch(url,max).ConfigureAwait(false);}
  catch(HttpRequestException){}
  catch(IOException){}
  await Task.Delay(450).ConfigureAwait(false);
  return await Fetch(url,max).ConfigureAwait(false);
 }
 static async Task<byte[]> Fetch(string url,int max){
  var uri=new Uri(url);
  for(int n=0;n<5;n++){
   if(uri.Scheme!="https"||!uri.IsDefaultPort||!(uri.Host=="sweezy-cursors.com"||uri.Host=="cdn.sweezy-cursors.com"||Regex.IsMatch(uri.Host,@"^sweezy-cursors\.[0-9a-f]+\.r2\.cloudflarestorage\.com$")))throw new Exception("下载地址不在 Sweezy 的资源域名中。");
   using(var msg=new HttpRequestMessage(HttpMethod.Get,uri)){
    msg.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) CursorIsland/1.0");
    using(var res=await Client.SendAsync(msg,HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false)){
     if((int)res.StatusCode>=300&&(int)res.StatusCode<400&&res.Headers.Location!=null){uri=new Uri(uri,res.Headers.Location);continue;}
     if(!res.IsSuccessStatusCode)throw new Exception("Sweezy 返回 "+(int)res.StatusCode+"，请稍后重试。");
     if(res.Content.Headers.ContentLength>max)throw new Exception("文件太大，已停止下载。");
     using(var input=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
     using(var mem=new MemoryStream()){
      byte[] b=new byte[16384];int k;
      using(var timer=new System.Threading.CancellationTokenSource(30000))
      using(timer.Token.Register(()=>input.Dispose())){
       while((k=await input.ReadAsync(b,0,b.Length).ConfigureAwait(false))!=0){if(mem.Length+k>max)throw new Exception("下载超出大小限制。");mem.Write(b,0,k);}
      }
      return mem.ToArray();
     }
    }
   }
  }
  throw new Exception("下载跳转次数过多。");
 }
 public static string Url(string mode,string filter,string cat,string query,int page){
  var parts=new List<string>();
  string path="/top-cursors/";
  if(mode=="new")path="/new-cursors/";
  if(mode=="search"){
   if(query.Length>250)throw new Exception("搜索内容太长。");
   var m=Regex.Match(query,@"^https://(?:www\.)?sweezy-cursors\.com/cursor/([a-z0-9_-]+)/?(?:[?#].*)?$");
   if(m.Success)return Site+"/cursor/"+m.Groups[1].Value+"/";
   if(query.StartsWith("https://"))throw new Exception("请粘贴 Sweezy 单款皮肤的网址。");
   parts.Add("s="+Uri.EscapeDataString(query));
  }
  if(mode=="search")path="/search/";
  if(mode=="top"&&new[]{"top","liked","trending"}.Contains(filter))parts.Add("filter="+filter);
  if(mode!="search"&&Regex.IsMatch(cat,"^[a-z0-9-]+$"))parts.Add("category="+cat);
  if(page>1)parts.Add("page="+Math.Min(page,9999));
  return Site+path+(parts.Count>0?"?"+string.Join("&",parts):"");
 }
 public static List<Item> Parse(string html){
  var items=new List<Item>();
  foreach(Match m in Regex.Matches(html,@"data-cursor-pack-payload=""([^""]+)""([\s\S]*?)(?=data-cursor-pack-payload=|$)")){
   try{
    var r=Json().Deserialize<Raw>(WebUtility.HtmlDecode(m.Groups[1].Value));
    var c=r.cursorConfig;string tail=m.Groups[2].Value;
    var slug=Regex.Match(tail,@"/cursor/([a-z0-9_-]+)/").Groups[1].Value;
    var img=Regex.Match(tail,@"https://cdn\.sweezy-cursors\.com/cursor_packs/[^""\s<>]*?--poster[^""\s<>]*?\.(?:gif|webp|png|jpg)").Value;
    if(slug==""||c.id<=0||items.Any(a=>a.id==""+c.id))continue;
    items.Add(new Item{id=c.id.ToString(),name=c.name,cat=r.collection==null?"mix":r.collection.slug,anim=c.isAnimated,img=img,slug=slug,
     ax=c.cursor.offsetX,ay=c.cursor.offsetY,hx=c.pointer.offsetX,hy=c.pointer.offsetY});
   }catch{}
  }
  return items;
 }
 public class Page {public List<Item> list; public int last;public bool cached;}
 public static Page ReadPage(string html,string url){
  var list=Parse(html);
  if(url.Contains("/cursor/"))list=list.Where(x=>url.EndsWith("/cursor/"+x.slug+"/")).ToList();
  if(list.Count==0&&(!url.Contains("/search/")||html.Contains("data-cursor-pack-payload=")||!html.Contains("<html")))throw new Exception("没有读到皮肤，请检查链接或稍后刷新。");
  int last=1;
  foreach(Match m in Regex.Matches(html,@"href=""[^""]*?[?&;]page=(\d+)"""))last=Math.Max(last,int.Parse(m.Groups[1].Value));
  return new Page{list=list,last=last};
 }
 public static string Poster(Item x){return Key(x.img)+Path.GetExtension(x.img);}
 public static string PageFile(string url){return Path.Combine(Cache,Key(url)+".json");}
 public static Page Cached(string url){
  string file=PageFile(url);if(!File.Exists(file))return null;
  var p=Json().Deserialize<Page>(File.ReadAllText(file));p.cached=true;return p;
 }
 public static async Task<Page> Load(string url){
  string s=Encoding.UTF8.GetString(await Get(url,7000000));
  var p=ReadPage(s,url);Save(PageFile(url),Json().Serialize(p));return p;
 }
 static System.Threading.SemaphoreSlim slots=new System.Threading.SemaphoreSlim(4);
 public static async Task<string> ImageFile(Item x){
  if(string.IsNullOrEmpty(x.img))return "";
  var name=Poster(x);var file=Path.Combine(Cache,name);
  await slots.WaitAsync();
  try{
   if(!File.Exists(file)){
    var bytes=await Get(x.img,6000000);
    if(bytes.Length<10||!(bytes[0]==71||bytes[0]==137||bytes[0]==82||bytes[0]==255))return "";
    string t=file+Guid.NewGuid().ToString("N");
    File.WriteAllBytes(t,bytes);if(!File.Exists(file))File.Move(t,file);else File.Delete(t);
   }
   return "https://cache.island.local/"+name;
  }finally{slots.Release();}
 }
 public static string Dir(string id){if(!Regex.IsMatch(id,"^(?:[0-9]{1,12}|L[A-F0-9]{32})$"))throw new Exception("无效的皮肤编号。");return Path.Combine(Data,id);}
 public static List<Item> Library(){
  var list=new List<Item>();
  foreach(string d in Directory.GetDirectories(Data).OrderByDescending(s=>Directory.GetLastWriteTimeUtc(s))){
   try{
    var x=Json().Deserialize<Item>(File.ReadAllText(Path.Combine(d,"info.json")));
    if(Dir(x.id)!=d||!Valid(x.arrow,"arrow")||!Valid(x.hand,"hand")||(x.arrow==null&&x.hand==null))continue;
    if((x.arrow==null||File.Exists(Path.Combine(d,x.arrow)))&&(x.hand==null||File.Exists(Path.Combine(d,x.hand))))list.Add(x);
   }catch{}
  }
  return list;
 }
 static bool Valid(string file,string role){return file==null||file==role+".cur"||file==role+".ani";}
 const int limit=16777216;
 public static async Task<Item> Download(Item src){
  if(!Regex.IsMatch(src.slug,"^[a-z0-9_-]+$"))throw new Exception("地址无效。");
  var url=Site+"/cursor/"+src.slug+"/downloads/windows-";
  var a=Get(url+"cursor/",limit);var b=Get(url+"pointer/",limit);
  await Task.WhenAll(a,b);
  var x=Json().Deserialize<Item>(Json().Serialize(src));
  return Store(x,a.Result,b.Result);
 }
 public static Item Import(string[] files){
  byte[] a=null,b=null;
  string title="";
  Action<string,byte[]> add=(name,bytes)=>{
   bool hand=Regex.IsMatch(name,@"(--pointer--|^hand\b|^link\b|^pointer\b|链接|手形|手型)",RegexOptions.IgnoreCase);
   if(hand?b!=null:a!=null)throw new Exception("检测到同一用途的多个文件，请分开导入。");
   if(hand)b=bytes;else a=bytes;
   if(title==""||!hand)title=Regex.Split(Path.GetFileNameWithoutExtension(name),@"--(cursor|pointer)--",RegexOptions.IgnoreCase)[0];
  };
  if(files.Length==1&&Path.GetExtension(files[0]).ToLower()==".zip"){
   if(new FileInfo(files[0]).Length>64000000)throw new Exception("ZIP 文件过大。");
   using(var zip=ZipFile.OpenRead(files[0])){
    foreach(var entry in zip.Entries.Where(e=>Regex.IsMatch(e.Name,@"\.(cur|ani)$",RegexOptions.IgnoreCase)&&!e.Name.StartsWith("._"))){
     if(entry.Length<=0||entry.Length>limit)throw new Exception("光标文件大小异常。");
     using(var s=entry.Open())using(var reader=new BinaryReader(s))add(entry.Name,reader.ReadBytes((int)entry.Length));
    }
   }
  }else foreach(string f in files){
   if(!Regex.IsMatch(f,@"\.(ani|cur)$",RegexOptions.IgnoreCase)||new FileInfo(f).Length>limit)throw new Exception("请选择一份 ZIP 或一组 CUR / ANI。");
   add(Path.GetFileName(f),File.ReadAllBytes(f));
  }
  if(a==null&&b==null)throw new Exception("压缩包里没有找到 .cur 或 .ani 光标。");
  return Store(new Item{name=title,cat="local",id="L"+Key((a==null?"":Key(Convert.ToBase64String(a)))+"|"+(b==null?"":Key(Convert.ToBase64String(b))))},a,b);
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr h,string name,uint kind,int w,int hgt,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr h);
 [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int w,int h,int step,IntPtr brush,uint flags);
 [StructLayout(LayoutKind.Sequential)]struct Info{public int isIcon,x,y;public IntPtr mask,color;}
 [DllImport("user32.dll")]static extern bool GetIconInfo(IntPtr h,out Info i);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
 static int U(byte[] b,int offset){return BitConverter.ToInt32(b,offset);}
 static string Tag(byte[] b,int i){return Encoding.ASCII.GetString(b,i,4);}
 static int[] Check(byte[] b,out string ext){
  if(b.Length>=22&&U(b,0)==131072){
   int n=BitConverter.ToUInt16(b,4);
   if(n<1||n>128||6+16*n>b.Length)throw new Exception("CUR 目录异常。");
   for(int i=6;i<6+16*n;i+=16)if(U(b,i+12)<6+n*16||U(b,i+8)<16||(long)U(b,i+12)+U(b,i+8)>b.Length)throw new Exception("CUR 数据不完整。");
   ext=".cur";return new[]{100};
  }
  if(b.Length>=56&&Tag(b,0)=="RIFF"&&Tag(b,8)=="ACON"&&U(b,4)==b.Length-8){
   int steps=0,delay=6,rate=0,rateN=0;
   for(int i=12;i+8<=b.Length;){
    int size=U(b,i+4);
    if(size<0||size>b.Length-i-8)throw new Exception("ANI 文件损坏。");
    if(Tag(b,i)=="anih"&&size>=36){steps=U(b,i+16);delay=U(b,i+36);}
    if(Tag(b,i)=="rate"){rate=i+8;rateN=size/4;}
    i+=8+size+(size%2);
   }
   if(steps>0&&steps<=2048){
    ext=".ani";return Enumerable.Range(0,Math.Min(steps,90)).Select(j=>(int)(Math.Min(600,Math.Max(1,rateN>j?U(b,rate+4*j):delay))*1000.0/60)).ToArray();
   }
  }
  throw new Exception("文件不是可用的 Windows 光标。");
 }
 static string Prepare(Item x,byte[] b,string dir,bool hand){
  if(b==null)return null;
  string ext;var times=Check(b,out ext);
  string name=(hand?"hand":"arrow")+ext;
  string file=Path.Combine(dir,name);
  File.WriteAllBytes(file,b);
  IntPtr h=LoadImage(IntPtr.Zero,file,2,96,96,16);
  if(h==IntPtr.Zero)throw new Exception("Windows 无法加载这份光标。");
  try{
   Info info;if(GetIconInfo(h,out info)){
    if(hand){x.hx=info.x;x.hy=info.y;}else{x.ax=info.x;x.ay=info.y;}
    if(info.color!=IntPtr.Zero)DeleteObject(info.color);if(info.mask!=IntPtr.Zero)DeleteObject(info.mask);
   }
   var frames=new List<string>();
   for(int i=0;i<(hand?1:times.Length);i++){
    using(var bmp=new Bitmap(96,96,PixelFormat.Format32bppPArgb)){
     using(var g=Graphics.FromImage(bmp)){
      var dc=g.GetHdc();bool ok=DrawIconEx(dc,0,0,h,96,96,i,IntPtr.Zero,3);g.ReleaseHdc(dc);
      if(!ok&&i>0)break;
     }
     using(var ms=new MemoryStream()){bmp.Save(ms,ImageFormat.Png);frames.Add("data:image/png;base64,"+Convert.ToBase64String(ms.ToArray()));}
    }
   }
   if(hand)x.pointer=frames[0];else{x.frames=frames.ToArray();x.rates=times;}
   x.anim=x.anim||ext==".ani";return name;
  }finally{DestroyCursor(h);}
 }
 public static Item Store(Item x,byte[] a,byte[] b){
  string dst=Dir(x.id);string tmp=Path.Combine(Data,"tmp-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
  try{
   x.arrow=Prepare(x,a,tmp,false);x.hand=Prepare(x,b,tmp,true);
   Save(Path.Combine(tmp,"info.json"),Json().Serialize(x));
   if(!Directory.Exists(dst))Directory.Move(tmp,dst);
   else{
    foreach(string f in Directory.GetFiles(tmp)){var target=Path.Combine(dst,Path.GetFileName(f));if(File.Exists(target))File.Replace(f,target,null);else File.Move(f,target);}
   }
   return x;
  }finally{
   if(Directory.Exists(tmp)){foreach(string f in Directory.GetFiles(tmp))File.Delete(f);Directory.Delete(tmp);}
  }
 }
}
