using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using Microsoft.Web.WebView2.WinForms;

namespace TardisDesktop;
static class Program {
 [STAThread] static void Main() {
  ApplicationConfiguration.Initialize();
  using var mutex = new System.Threading.Mutex(true, "Local\\TardisDesktopPreview", out bool first);
  if(!first)return;
  Application.Run(new Wallpaper());
 }
}
sealed class Wallpaper : Form {
 readonly WebView2 web = new(){Dock=DockStyle.Fill};
 readonly NotifyIcon tray = new(){Icon=SystemIcons.Information,Text="TARDIS Desktop",Visible=true};
 readonly System.Windows.Forms.Timer timer = new(){Interval=50};
 bool ready, paused, busy, embedded, autoPause=true, rendering=true, locked=false; IntPtr host;
 string quality="balanced"; int ticks;
 bool desktopGestures=true;
 const string SettingsKey=@"Software\TardisDesktop";
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunName="TardisDesktop";
 void LoadSettings(){using var k=Registry.CurrentUser.CreateSubKey(SettingsKey);quality=(string?)k.GetValue("Quality")??"balanced";if(quality is not ("eco" or "balanced" or "high"))quality="balanced";autoPause=(int)(k.GetValue("AutoPause",1)??1)!=0;desktopGestures=(int)(k.GetValue("DesktopGestures",1)??1)!=0;}
 void SaveSettings(){using var k=Registry.CurrentUser.CreateSubKey(SettingsKey);k.SetValue("Quality",quality);k.SetValue("AutoPause",autoPause?1:0);k.SetValue("DesktopGestures",desktopGestures?1:0);}
 bool StartsAtLogin(){using var k=Registry.CurrentUser.OpenSubKey(RunKey);return k?.GetValue(RunName) is string;}
 void ToggleStartup(ToolStripMenuItem i){try{using var k=Registry.CurrentUser.CreateSubKey(RunKey);if(StartsAtLogin())k.DeleteValue(RunName,false);else k.SetValue(RunName,"\""+Application.ExecutablePath+"\"");i.Checked=StartsAtLogin();}catch(Exception ex){MessageBox.Show(ex.Message,"Startup setting");}}
 void SessionChanged(object sender,SessionSwitchEventArgs e){if(IsDisposed)return;try{BeginInvoke(new Action(()=>{if(e.Reason==SessionSwitchReason.SessionLock)locked=true;else if(e.Reason==SessionSwitchReason.SessionUnlock)locked=false;}));}catch{}}
 public Wallpaper(){
  Text="TARDIS Desktop · Preview"; BackColor=Color.FromArgb(3,7,17);
  FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual;
  Bounds=Screen.PrimaryScreen!.Bounds; Controls.Add(web);
  LoadSettings();
  var menu=new ContextMenuStrip();
  menu.Items.Add("Archive / Incoming signals",null,async (_,_)=>await ShowArchive());
  menu.Items.Add("Time jump",null,async (_,_)=>await Script("wallpaper.jump()"));
  menu.Items.Add("Pause / resume",null,async (_,_)=>{paused=!paused;await Script("wallpaper.setPaused("+(paused?"true":"false")+")");});
  menu.Items.Add("Toggle HUD",null,async (_,_)=>await Script("wallpaper.hud()"));
  var perf=new ToolStripMenuItem("Performance");
  foreach(var name in new[]{"eco","balanced","high"}){
   var option=new ToolStripMenuItem(name=="eco"?"Eco · 15 FPS":name=="balanced"?"Balanced · 30 FPS":"High · 60 FPS"){Checked=quality==name,Tag=name};
   option.Click+=async (_,_)=>{quality=name;SaveSettings();foreach(ToolStripMenuItem p in perf.DropDownItems)p.Checked=(string?)p.Tag==quality;await Script("wallpaper.quality('"+quality+"')");};perf.DropDownItems.Add(option);
  }
  menu.Items.Add(perf);
  var auto=new ToolStripMenuItem("Pause in fullscreen"){Checked=autoPause};
  auto.Click+=(_,_)=>{autoPause=!autoPause;auto.Checked=autoPause;SaveSettings();ticks=0;};menu.Items.Add(auto);
  var gestures=new ToolStripMenuItem("Desktop gestures"){Checked=desktopGestures};gestures.Click+=async (_,_)=>{desktopGestures=!desktopGestures;gestures.Checked=desktopGestures;SaveSettings();await Script("wallpaper.desktopGestures("+(desktopGestures?"true":"false")+")");};menu.Items.Add(gestures);
  var startup=new ToolStripMenuItem("Launch at login"){Checked=StartsAtLogin()};startup.Click+=(_,_)=>ToggleStartup(startup);menu.Items.Add(startup);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Exit",null,(_,_)=>Close());tray.ContextMenuStrip=menu;
  SystemEvents.SessionSwitch+=SessionChanged;
  Shown+=async (_,_)=>await Initialize();
  timer.Tick+=async (_,_)=>await Tick();
  FormClosed+=(_,_)=>{SystemEvents.SessionSwitch-=SessionChanged;timer.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();web.Dispose();};
 }
 protected override bool ShowWithoutActivation=>true;
 async Task Initialize(){
  try{
   embedded=Attach();
   if(!embedded){FormBorderStyle=FormBorderStyle.Sizable;ShowInTaskbar=true;Size=new Size(1100,650);CenterToScreen();tray.ShowBalloonTip(3500,"TARDIS Desktop","Desktop host unavailable; running in a normal preview window.",ToolTipIcon.Info);}
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TardisDesktop","WebView"));
   await web.EnsureCoreWebView2Async(env);
   var core=web.CoreWebView2;
   core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreBrowserAcceleratorKeysEnabled=false;core.Settings.IsStatusBarEnabled=false;
   core.SetVirtualHostNameToFolderMapping("tardis.local",Path.Combine(AppContext.BaseDirectory,"scene"),CoreWebView2HostResourceAccessKind.DenyCors);
   core.NavigationStarting+=(_,e)=>{if(!e.Uri.StartsWith("https://tardis.local/",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
   core.NewWindowRequested+=(_,e)=>e.Handled=true;
   core.WebResourceRequested+=(_,e)=>{if(!e.Request.Uri.StartsWith("https://tardis.local/",StringComparison.OrdinalIgnoreCase))e.Response=core.Environment.CreateWebResourceResponse(null,403,"Blocked","");};
   core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   core.NavigationCompleted+=async (_,e)=>{if(!e.IsSuccess)return;ready=true;if(embedded)await Script("wallpaper.native();wallpaper.desktopGestures("+(desktopGestures?"true":"false")+")");await Script("wallpaper.quality(\'"+quality+"\')");timer.Start();};
   core.Navigate("https://tardis.local/index.html");
  }catch(Exception ex){MessageBox.Show("TARDIS Desktop could not start. Check the Microsoft WebView2 Runtime.\n"+ex.Message);Close();}
 }
 Form? archiveWindow;
 async Task ShowArchive(){
  if(!ready||IsDisposed)return;
  if(archiveWindow is {IsDisposed:false}){archiveWindow.Activate();return;}
  try{
   string snapshot=await web.ExecuteScriptAsync("wallpaper.archiveSnapshot()");
   var dialog=new Form(){Text="TARDIS · Archive",Size=new Size(560,700),MinimumSize=new Size(360,440),StartPosition=FormStartPosition.CenterScreen,BackColor=Color.FromArgb(3,7,17),ShowInTaskbar=true};
   archiveWindow=dialog;
   var view=new WebView2(){Dock=DockStyle.Fill};dialog.Controls.Add(view);
   dialog.FormClosed+=(_,_)=>{archiveWindow=null;view.Dispose();dialog.Dispose();};
   dialog.Show();
   await view.EnsureCoreWebView2Async(web.CoreWebView2.Environment);
   if(dialog.IsDisposed)return;
   var core=view.CoreWebView2;
   core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;core.Settings.AreBrowserAcceleratorKeysEnabled=false;
   core.SetVirtualHostNameToFolderMapping("tardis.local",Path.Combine(AppContext.BaseDirectory,"scene"),CoreWebView2HostResourceAccessKind.DenyCors);
   core.NavigationStarting+=(_,e)=>{if(e.Uri!="https://tardis.local/index.html")e.Cancel=true;};
   core.NewWindowRequested+=(_,e)=>e.Handled=true;
   core.WebMessageReceived+=async (_,e)=>{
    if(dialog.IsDisposed||e.Source!="https://tardis.local/index.html")return;
    var message=e.TryGetWebMessageAsString();
    if(message=="archive-close"){dialog.Close();return;}
    if(message.StartsWith("companion:",StringComparison.Ordinal)){
     try{var value=System.Text.Json.JsonSerializer.Serialize(message.Substring(10));var result=await web.ExecuteScriptAsync("wallpaper.acceptCompanion("+value+")");if(!dialog.IsDisposed)await core.ExecuteScriptAsync("wallpaper.resolveCompanion("+result+")");}
     catch{if(!dialog.IsDisposed)await core.ExecuteScriptAsync("wallpaper.resolveCompanion({ok:false})");}
     return;
    }
    if(message.StartsWith("wish:",StringComparison.Ordinal)){
     try{var value=System.Text.Json.JsonSerializer.Serialize(message.Substring(5));var result=await web.ExecuteScriptAsync("wallpaper.acceptWish("+value+")");if(!dialog.IsDisposed)await core.ExecuteScriptAsync("wallpaper.resolveWish("+result+")");}
     catch{if(!dialog.IsDisposed)await core.ExecuteScriptAsync("wallpaper.resolveWish({ok:false})");}
    }
   };
   await core.AddScriptToExecuteOnDocumentCreatedAsync("window.__TARDIS_ARCHIVE_ONLY=true");
   core.NavigationCompleted+=async (_,e)=>{if(e.IsSuccess&&!dialog.IsDisposed)await core.ExecuteScriptAsync("wallpaper.loadArchiveSnapshot("+snapshot+")");};
   core.Navigate("https://tardis.local/index.html");
  }catch(Exception ex){archiveWindow?.Close();MessageBox.Show(ex.Message,"TARDIS Archive");}
 }
 async Task Script(string code){if(!ready||IsDisposed)return;try{await web.ExecuteScriptAsync(code);}catch{}}
 async Task Tick(){
  if(busy||!ready||IsDisposed)return;busy=true;
  try{
   if(embedded && !Native.IsWindow(host)){timer.Stop();Close();return;}
   if(ticks++%10==0){bool next=!locked&&(!autoPause||!embedded||!FullscreenOnPrimary());if(next!=rendering){rendering=next;await Script("wallpaper.setActive("+(rendering?"true":"false")+")");}}
   if(!rendering||paused)return;
   var pt=PointToClient(Cursor.Position);bool inside=ClientRectangle.Contains(pt);
   if(embedded){var fg=Native.GetForegroundWindow();var cls=Native.ClassName(fg);inside&=cls is "Progman" or "WorkerW" or "Shell_TrayWnd";}
   string x=((double)pt.X/Math.Max(1,ClientSize.Width)).ToString("F4",CultureInfo.InvariantCulture);
   string y=((double)pt.Y/Math.Max(1,ClientSize.Height)).ToString("F4",CultureInfo.InvariantCulture);
   if(embedded){
    // Poll only the left button; never install a global hook or consume a click.
    bool down=(Native.GetAsyncKeyState(1)&0x8000)!=0;
    var screen=Cursor.Position;var hit=Native.WindowFromPoint(new Native.POINT{X=screen.X,Y=screen.Y});var hitClass=Native.ClassName(hit);
    bool desktopHit=inside&&(hitClass is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "SysListView32");
    await Script("wallpaper.pointer("+x+","+y+","+(inside?"true":"false")+");wallpaper.gestureInput("+(down?"true":"false")+","+x+","+y+","+(desktopGestures&&desktopHit?"true":"false")+")");
   }
  }finally{busy=false;}
 }
 bool FullscreenOnPrimary(){
  var fg=Native.GetForegroundWindow();if(fg==IntPtr.Zero||fg==Handle||Native.ClassName(fg) is "Progman" or "WorkerW" or "Shell_TrayWnd"||Native.IsIconic(fg))return false;
  if(!Native.GetWindowRect(fg,out var r))return false;
  var b=Screen.PrimaryScreen!.Bounds;return r.Left<=b.Left+3&&r.Top<=b.Top+3&&r.Right>=b.Right-3&&r.Bottom>=b.Bottom-3;
 }
 bool Attach(){
  var prog=Native.FindWindow("Progman",null);if(prog==IntPtr.Zero)return false;
  Native.SendMessageTimeout(prog,0x052C,(IntPtr)0xD,(IntPtr)1,0,1000,out _);
  Native.SendMessageTimeout(prog,0x052C,IntPtr.Zero,IntPtr.Zero,0,1000,out _);
  // Raised desktop on recent Windows 11; classic top-level WorkerW on older shells.
  var shell=Native.FindWindowEx(prog,IntPtr.Zero,"SHELLDLL_DefView",null);
  if(shell!=IntPtr.Zero)host=Native.FindWindowEx(prog,IntPtr.Zero,"WorkerW",null);
  if(host==IntPtr.Zero)Native.EnumWindows((top,_)=>{
    if(Native.FindWindowEx(top,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero)return true;
    host=Native.FindWindowEx(IntPtr.Zero,top,"WorkerW",null);return host==IntPtr.Zero;
  },IntPtr.Zero);
  if(host==IntPtr.Zero||Native.FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return false;
  if(!Native.GetClientRect(host,out var rect)||rect.Right<=0||rect.Bottom<=0)return false;
  var hwnd=Handle;long old=Native.GetWindowLongPtr(hwnd,-16).ToInt64();
  Native.SetWindowLongPtr(hwnd,-16,new IntPtr((old&~0x80000000L)|0x40000000L));
  Native.SetParent(hwnd,host);
  if(Native.GetParent(hwnd)!=host){Native.SetWindowLongPtr(hwnd,-16,new IntPtr(old));return false;}
  var bounds=Screen.PrimaryScreen!.Bounds;
  var origin=new Native.POINT{X=bounds.Left,Y=bounds.Top};Native.ScreenToClient(host,ref origin);
  Native.SetWindowPos(hwnd,IntPtr.Zero,origin.X,origin.Y,bounds.Width,bounds.Height,0x0010|0x0040|0x0020);
  return true;
 }
}
static class Native {
 [StructLayout(LayoutKind.Sequential)] internal struct RECT{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)] internal struct POINT{public int X,Y;}
 internal delegate bool EnumProc(IntPtr hwnd,IntPtr param);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls,string? title);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string? title);
 [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc cb,IntPtr l);
 [DllImport("user32.dll")] internal static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll",SetLastError=true)] internal static extern IntPtr SetParent(IntPtr child,IntPtr parent);
 [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr child);
 [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
 [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr hwnd,out RECT r);
 [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr hwnd,ref POINT p);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] internal static extern IntPtr SetWindowLongPtr(IntPtr hwnd,int index,IntPtr value);
 [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(POINT p);
 [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd,out RECT r);
 [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int max);
 internal static string ClassName(IntPtr hwnd){var b=new System.Text.StringBuilder(128);GetClassName(hwnd,b,b.Capacity);return b.ToString();}
}