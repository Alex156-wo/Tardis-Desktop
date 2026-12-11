using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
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
 bool ready, paused, busy, embedded; IntPtr host;
 public Wallpaper(){
  Text="TARDIS Desktop · Preview"; BackColor=Color.FromArgb(3,7,17);
  FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual;
  Bounds=Screen.PrimaryScreen!.Bounds; Controls.Add(web);
  var menu=new ContextMenuStrip();
  menu.Items.Add("Time jump / 跃迁",null,async (_,_)=>await Script("wallpaper.jump()"));
  menu.Items.Add("Pause / resume",null,async (_,_)=>{paused=!paused;await Script("wallpaper.setPaused("+(paused?"true":"false")+")");});
  menu.Items.Add("Toggle HUD",null,async (_,_)=>await Script("wallpaper.hud()"));
  menu.Items.Add("Exit / 退出",null,(_,_)=>Close());tray.ContextMenuStrip=menu;
  Shown+=async (_,_)=>await Initialize();
  timer.Tick+=async (_,_)=>await Tick();
  FormClosed+=(_,_)=>{timer.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();web.Dispose();};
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
   core.NavigationCompleted+=async (_,e)=>{if(!e.IsSuccess)return;ready=true;if(embedded)await Script("wallpaper.native()");timer.Start();};
   core.Navigate("https://tardis.local/index.html");
  }catch(Exception ex){MessageBox.Show("TARDIS Desktop could not start. Check the Microsoft WebView2 Runtime.\n"+ex.Message);Close();}
 }
 async Task Script(string code){if(!ready||IsDisposed)return;try{await web.ExecuteScriptAsync(code);}catch{}}
 async Task Tick(){
  if(busy||!ready||IsDisposed)return;busy=true;
  try{
   if(embedded && !Native.IsWindow(host)){timer.Stop();Close();return;}
   var pt=PointToClient(Cursor.Position);bool inside=ClientRectangle.Contains(pt);
   if(embedded){var fg=Native.GetForegroundWindow();var cls=Native.ClassName(fg);inside&=cls is "Progman" or "WorkerW" or "Shell_TrayWnd";}
   string x=((double)pt.X/Math.Max(1,ClientSize.Width)).ToString("F4",CultureInfo.InvariantCulture);
   string y=((double)pt.Y/Math.Max(1,ClientSize.Height)).ToString("F4",CultureInfo.InvariantCulture);
   if(embedded)await Script("wallpaper.pointer("+x+","+y+","+(inside?"true":"false")+")");
  }finally{busy=false;}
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
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int max);
 internal static string ClassName(IntPtr hwnd){var b=new System.Text.StringBuilder(128);GetClassName(hwnd,b,b.Capacity);return b.ToString();}
}