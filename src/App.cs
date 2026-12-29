using System;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
[assembly: AssemblyTitle("光标岛")]
[assembly: AssemblyProduct("光标岛 Cursor Island")]
[assembly: AssemblyDescription("Sweezy 光标浏览与 Windows 指针管理")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

static class Boot {
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
 public static byte[] Resource(string name){
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var ms=new MemoryStream()){input.CopyTo(ms);return ms.ToArray();}
 }
 [STAThread]static void Main(){
  try{
   AppDomain.CurrentDomain.AssemblyResolve+=(s,a)=>{
    string name=new AssemblyName(a.Name).Name;
    if(name=="Microsoft.Web.WebView2.Core"||name=="Microsoft.Web.WebView2.WinForms")return Assembly.Load(Resource(name+".dll"));
    return null;
   };
#if QA
   Engine.Home=Path.GetFullPath("sandbox");
#endif
   bool first;
   using(var mutex=new System.Threading.Mutex(true,"Local\\CursorIsland."+Engine.Key(Engine.Home),out first)){
    if(!first){Window.BringBack();return;}
    Engine.Init();
    try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    var dir=Path.Combine(Engine.Home,"WebView2-4402");
    Directory.CreateDirectory(dir);
    var loader=Path.Combine(dir,"WebView2Loader.dll");
    var bytes=Resource("loader");
    if(!File.Exists(loader)||!bytes.SequenceEqual(File.ReadAllBytes(loader)))File.WriteAllBytes(loader,bytes);
    Run(dir);
   }
  }catch(Exception ex){Error(ex);}
 }
 static void Run(string dir){CoreWebView2Environment.SetLoaderDllFolderPath(dir);Application.Run(new Window());}
 public static void Error(Exception e){
#if QA
  File.AppendAllText("qa.log",e.ToString()+"\n");
#else
  MessageBox.Show("请检查 Microsoft Edge WebView2 运行时和本地目录权限。\n"+e.GetBaseException().Message,"光标岛");
#endif
 }
}
class Msg{public string action,id,mode,filter="",cat="",q="";public int page=1,seq,size;public bool refresh;}
class Window:Form{
 const string Title="光标岛 · Cursor Island";
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string text);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int key,ref int value,int length);
 [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr h,int[] m);
 public static void BringBack(){var h=FindWindow(null,Title);if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);}
 WebView2 view=new WebView2();
 CoreWebView2 core;
 Dictionary<string,Item> known=new Dictionary<string,Item>();
 List<Item> library,stars=new List<Item>();
 string favPath=Path.Combine(Engine.Home,"favorites.json");
 bool working;
 public Window(){
  Text=Title;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
  StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(248,248,249);
  var area=Screen.PrimaryScreen.WorkingArea;
  float scale;using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
  Size=new Size(Math.Min(area.Width-38,(int)(1240*scale)),Math.Min(area.Height-38,(int)(806*scale)));
  MinimumSize=new Size(Math.Min(Width,(int)(910*scale)),Math.Min(Height,(int)(600*scale)));
  view.Dock=DockStyle.Fill;view.DefaultBackgroundColor=Color.Transparent;
  Controls.Add(view);Shown+=async delegate{await Start();};
  Resize+=delegate{
   if(core!=null&&!Disposing&&!IsDisposed&&WindowState!=FormWindowState.Minimized)
    Send(new{type="window",max=WindowState==FormWindowState.Maximized});
  };
 }
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.Style|=0x20000|0x10000|0x80000;return cp;}}
 void Maximize(){
  var area=Screen.FromControl(this).WorkingArea;
  if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
  else{MaximizedBounds=new Rectangle(0,0,area.Width,area.Height);WindowState=FormWindowState.Maximized;}
 }
 async Task Start(){
  try{
   int corners=2,backdrop=3;
   DwmSetWindowAttribute(Handle,33,ref corners,4);
   DwmExtendFrameIntoClientArea(Handle,new int[]{-1,-1,-1,-1});
   DwmSetWindowAttribute(Handle,38,ref backdrop,4);
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Engine.Home,"Browser"));
   await view.EnsureCoreWebView2Async(env);
   core=view.CoreWebView2;
   core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
   core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;
   core.Settings.AreBrowserAcceleratorKeysEnabled=false;core.Settings.AreHostObjectsAllowed=false;
   core.SetVirtualHostNameToFolderMapping("cache.island.local",Engine.Cache,CoreWebView2HostResourceAccessKind.DenyCors);
   core.NewWindowRequested+=(s,e)=>e.Handled=true;
   core.NavigationStarting+=(s,e)=>{if(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html"))e.Cancel=true;};
   core.WebMessageReceived+=async(s,e)=>{
    Msg m=null;
    try{
     if(e.Source!="about:blank")return;
     m=Engine.Json().Deserialize<Msg>(e.WebMessageAsJson);await Dispatch(m);
    }catch(Exception ex){
#if QA
     Boot.Error(ex);
#endif
     string message=ex.GetBaseException().Message;
     if(ex is System.Net.Http.HttpRequestException||ex is TaskCanceledException||ex is System.Net.WebException)message="网络连接中断，请刷新重试。";
     Send(new{type="error",seq=m==null?0:m.seq,action=m==null?"":m.action,text=message});
    }
   };
   library=Engine.Library();if(File.Exists(favPath)){try{stars=Engine.Json().Deserialize<List<Item>>(File.ReadAllText(favPath));}catch{}}
   foreach(var x in library.Concat(stars))known[x.id]=x;
   core.NavigateToString(System.Text.Encoding.UTF8.GetString(Boot.Resource("ui")));
#if QA
   await Verify();
#endif
  }catch(Exception ex){Boot.Error(ex);Close();}
 }
 void Send(object data){if(!IsDisposed&&core!=null)core.PostWebMessageAsJson(Engine.Json().Serialize(data));}
 static Item Light(Item x){
  return new Item{id=x.id,name=x.name,cat=x.cat,img=x.img,slug=x.slug,anim=x.anim,arrow=x.arrow,hand=x.hand,pointer=x.pointer,frames=x.frames==null?null:x.frames.Take(1).ToArray()};
 }
 void State(string focus="",string tip=""){
  Send(new{type="state",lib=library.Select(Light).ToArray(),stars=stars.Select(Light).ToArray(),active=SystemSkin.Current(),restore=SystemSkin.CanRestore,size=SystemSkin.Size(),focus,tip});
 }
 void Page(Engine.Page p,int seq){
  foreach(var x in p.list)known[x.id]=x;
  Send(new{type="page",seq,list=p.list,last=p.last,cached=p.cached});
 }
 async Task Dispatch(Msg m){
  Item x=null;if(m.id!=null)known.TryGetValue(m.id,out x);
  switch(m.action){
   case "init":State();Send(new{type="window",max=WindowState==FormWindowState.Maximized});return;
   case "min":WindowState=FormWindowState.Minimized;return;
   case "max":Maximize();return;
   case "close":BeginInvoke(new Action(Close));return;
   case "drag":if(WindowState!=FormWindowState.Maximized){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}return;
   case "resize":if(WindowState==FormWindowState.Normal){ReleaseCapture();SendMessage(Handle,0x112,(IntPtr)0xf008,IntPtr.Zero);}return;
   case "site":Process.Start(new ProcessStartInfo(Engine.Site+(x!=null&&!string.IsNullOrEmpty(x.slug)&&System.Text.RegularExpressions.Regex.IsMatch(x.slug,"^[a-z0-9_-]+$")?"/cursor/"+x.slug+"/":"/top-cursors/?page=2")){UseShellExecute=true});return;
   case "page":{
    var url=Engine.Url(m.mode,m.filter,m.cat,m.q,m.page);
    var cache=Engine.Cached(url);
    if(cache!=null&&!m.refresh&&File.GetLastWriteTimeUtc(Engine.PageFile(url)).AddMinutes(30)>DateTime.UtcNow){cache.cached=false;Page(cache,m.seq);return;}
    if(cache!=null&&!m.refresh)Page(cache,m.seq);
    try{var page=await Task.Run(()=>Engine.Load(url));Page(page,m.seq);}
    catch{if(cache==null)throw;Page(cache,m.seq);Send(new{type="tip",text="暂时连不上网站，已显示上次的榜单。",seq=m.seq});}
    return;
   }
   case "poster":
    if(x!=null&&!string.IsNullOrEmpty(x.img)){
     string link;try{link=await Task.Run(()=>Engine.ImageFile(x));}catch{link=x.img;}
     Send(new{type="poster",id=x.id,link});
    }return;
   case "star":
    if(x==null)return;
    if(stars.RemoveAll(z=>z.id==x.id)==0)stars.Insert(0,Light(x));
    Engine.Save(favPath,Engine.Json().Serialize(stars));State();return;
   case "select":
    var local=library.FirstOrDefault(z=>z.id==m.id);if(local!=null)Send(new{type="local",item=local});return;
   case "import":case "save":case "apply":case "restore":case "size":break;
   default:return;
  }
  if(working){Send(new{type="tip",text="请等待上一次操作完成。"});return;}
  working=true;
  try{
   if(m.action=="restore"){SystemSkin.Change(null);State("","已还原原有指针和大小");return;}
   if(m.action=="size"){
    SystemSkin.Change(null,m.size,true);
    State("","已将系统指针调至 "+SystemSkin.Size()+" px，皮肤保持不变");return;
   }
   if(m.action=="import"){
    using(var pick=new OpenFileDialog{Multiselect=true,Title="导入 Sweezy 压缩包或光标文件",Filter="光标文件和压缩包|*.zip;*.ani;*.cur"}){
     if(pick.ShowDialog(this)!=DialogResult.OK){State();return;}
     var files=pick.FileNames;x=await Task.Run(()=>Engine.Import(files));
    }
   }else{
    if(x==null)throw new Exception("请先选择一款皮肤。");
    var found=library.FirstOrDefault(z=>z.id==x.id);
    x=found??await Task.Run(()=>Engine.Download(x));
   }
   known[x.id]=x;library.RemoveAll(z=>z.id==x.id);library.Insert(0,x);
  if(m.action=="apply"){
   try{SystemSkin.Change(x,m.size);}
   catch{State();throw;}
  }
   State(m.action=="import"?x.id:"",m.action=="apply"?"已应用到 Windows，关闭应用后仍然生效":m.action=="import"?"导入成功，选择「应用到系统」即可启用":"已保存到本地，可离线使用");
  }finally{working=false;Send(new{type="done"});}
 }
#if QA
 async Task Verify(){
  await Task.Delay(1700);
  Func<string,Task<string>> js=s=>core.ExecuteScriptAsync(s);
  Action<string> log=s=>File.AppendAllText("qa.log",s+"\n");
  var real=library;library=new List<Item>();State();await Task.Delay(480);
  using(var f=File.Create("clean.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  library=real;State();await Task.Delay(300);
  log(await js("JSON.stringify([document.title,innerWidth,innerHeight,document.images.length,[...document.images].filter(i=>i.naturalWidth>0).length,document.body.innerText.slice(0,400)])"));
  using(var f=File.Create("shot.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  log(await js("document.querySelector('.card')?.click();document.querySelector('.star')?.click();'star'"));
  await Task.Delay(350);log("favorites "+stars.Count);
  await js("document.querySelector('.star')?.click()");
  await Task.Delay(180);
  log(await js("let r=document.querySelector('#pointerSize');r.value=64;r.dispatchEvent(new Event('input',{bubbles:true}));[document.querySelector('#sizeValue').innerText,document.querySelector('.stage img').offsetWidth]"));
  using(var f=File.Create("size.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  await js("document.querySelector('[data-do=size]').click()");
  await Task.Delay(230);log("size only "+SystemSkin.Size()+" skin "+SystemSkin.fake.arrow.path);
  await js("document.querySelector('[data-do=larger]').click();document.querySelector('#apply')?.click()");
  await Task.Delay(800);log("applied "+SystemSkin.Current()+" backup "+SystemSkin.CanRestore);
  log("combined "+SystemSkin.Size()+" "+SystemSkin.fake.arrow.path);
  log(await js("document.querySelector('[data-do=smaller]').click();document.querySelector('#apply').innerText"));
  await js("document.querySelector('#apply').click()");
  await Task.Delay(250);log("same skin "+SystemSkin.Size()+" "+SystemSkin.Current());
  using(var f=File.Create("shot2.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  await js("document.querySelector('#reset').click()");
  await Task.Delay(230);log("restored size "+SystemSkin.Size());
  log("restored "+SystemSkin.fake.arrow.path+" hand absent "+(SystemSkin.fake.hand.path==null)+" backup "+SystemSkin.CanRestore);
  await js(@"let svg=document.querySelector('#logo').cloneNode(true);svg.setAttribute('width',256);svg.setAttribute('height',256);let a=new Image;a.onload=()=>{let c=document.createElement('canvas');c.width=c.height=256;c.getContext('2d').drawImage(a,0,0);window.logoURL=c.toDataURL()};a.src='data:image/svg+xml,'+encodeURIComponent(new XMLSerializer().serializeToString(svg));");
  await Task.Delay(300);
  var picture=Engine.Json().Deserialize<string>(await js("window.logoURL"));
  if(picture!=null){
   var png=Convert.FromBase64String(picture.Split(',')[1]);
   using(var ico=new BinaryWriter(File.Create("icon.ico"))){
    ico.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});ico.Write(png.Length);ico.Write(22);ico.Write(png);
   }
  }
  await js("document.querySelector('.contrast').click();document.querySelector('#toast').hidden=true");await Task.Delay(430);
  log(await js("document.querySelector('.stage').className"));
  using(var f=File.Create("dark.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  await js("document.querySelector('.contrast').click()");
  Size=MinimumSize;
  await js("document.querySelectorAll('.card')[3].click();document.querySelector('[data-do=trial]').click()");
  await Task.Delay(460);log(await js("JSON.stringify([innerWidth,innerHeight,document.querySelector('.stage').className,document.getElementById('mouse').naturalWidth,document.querySelector('.inspector').scrollHeight-document.querySelector('.inspector').clientHeight])"));
  using(var f=File.Create("small.png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
  var dt=Engine.ReadPage(File.ReadAllText("details.html"),Engine.Site+"/cursor/pixel-whale-animated-cursor/");
  log("deeplink "+dt.list.First().name+" "+dt.list.First().img);
  var pair=library.First(x=>x.id=="79383");log("static "+pair.arrow+" + "+pair.hand);
  SystemSkin.Change(pair);SystemSkin.Change(library.First());SystemSkin.Change(null);
  log("after two changes "+SystemSkin.fake.arrow.path+" hand absent "+(SystemSkin.fake.hand.path==null));
  Engine.Save(Path.Combine(Engine.Home,"original.json"),Engine.Json().Serialize(new{arrow=SystemSkin.fake.arrow,hand=SystemSkin.fake.hand}));
  SystemSkin.fake.size=48;SystemSkin.Change(pair,128);SystemSkin.Change(null);
  log("legacy restore "+SystemSkin.Size());
  SystemSkin.fake.size=null;SystemSkin.Change(null,16,true);SystemSkin.Change(null);log("absent key restored "+(SystemSkin.fake.size==null));
  try{Engine.Store(new Item{id="12345"},new byte[14],null);log("bad file accepted");}catch(Exception){log("bad file rejected");}
  log(await js("Array.from(document.querySelectorAll('.windowButtons button')).map(b=>[b.title,b.offsetWidth,b.offsetHeight,document.elementFromPoint(b.getBoundingClientRect().x+12,b.getBoundingClientRect().y+12).closest('button')===b])"));
  await js("document.querySelector('[data-do=min]').click()");
  await Task.Delay(330);log("minimized "+IsIconic(Handle)+" "+WindowState);
  ShowWindow(Handle,9);await Task.Delay(320);
  log("taskbar restore "+WindowState);
  await js("document.querySelector('[data-do=max]').click()");
  await Task.Delay(350);log("maximized "+WindowState+" "+await js("document.querySelector('[data-do=max]').title"));
  await js("document.querySelector('[data-do=max]').click()");
  await Task.Delay(350);log("restore "+WindowState+" "+await js("document.querySelector('[data-do=max]').title"));
  FormClosed+=delegate{log("closed");};
  await js("document.querySelector('[data-do=close]').click()");
  await Task.Delay(1200);log("close timeout");Close();
 }
#endif
}
