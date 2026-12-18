using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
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
 readonly System.Windows.Forms.Timer timer = new(){Interval=25};
 bool ready, paused, busy, embedded, autoPause=true, rendering=true, locked=false; IntPtr host;
 string quality="balanced"; int ticks;
 bool desktopGestures=true, gestureDown, gestureEligible;
 string lastDesktopInput="";
 bool guideAutoAttempted,guideOnLoad,archiveLoaded,archiveGuideShown;
 WebView2? archiveView;
 const string GuideSeenKey="FlightGuide08Seen";
 const string SettingsKey=@"Software\TardisDesktop";
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunName="TardisDesktop";
 void LoadSettings(){using var k=Registry.CurrentUser.CreateSubKey(SettingsKey);quality=(string?)k.GetValue("Quality")??"balanced";if(quality is not ("eco" or "balanced" or "high"))quality="balanced";autoPause=(int)(k.GetValue("AutoPause",1)??1)!=0;desktopGestures=(int)(k.GetValue("DesktopGestures",1)??1)!=0;}
 void SaveSettings(){using var k=Registry.CurrentUser.CreateSubKey(SettingsKey);k.SetValue("Quality",quality);k.SetValue("AutoPause",autoPause?1:0);k.SetValue("DesktopGestures",desktopGestures?1:0);}
 bool GuideSeen(){try{using var k=Registry.CurrentUser.OpenSubKey(SettingsKey);return k?.GetValue(GuideSeenKey) is int n&&n==1;}catch{return false;}}
 void MarkGuideSeen(){try{using var k=Registry.CurrentUser.CreateSubKey(SettingsKey);k.SetValue(GuideSeenKey,1);}catch{}}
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
  menu.Items.Add("Flight guide",null,async (_,_)=>await ShowArchive(true));
  menu.Items.Add("Time jump",null,async (_,_)=>await Script("wallpaper.jump()"));
  menu.Items.Add("Pause / resume",null,async (_,_)=>{paused=!paused;await Script("wallpaper.setPaused("+(paused?"true":"false")+")");});
  menu.Items.Add("Toggle HUD",null,async (_,_)=>await Script("wallpaper.hud()"));
  var perf=new ToolStripMenuItem("Performance");
  foreach(var name in new[]{"eco","balanced","high"}){
   var option=new ToolStripMenuItem(name=="eco"?"Eco · up to 14 FPS":name=="balanced"?"Balanced · up to 24 FPS":"High · up to 40 FPS"){Checked=quality==name,Tag=name};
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
   core.NavigationStarting+=(_,e)=>{if(!e.Uri.StartsWith("https://tardis.local/",StringComparison.OrdinalIgnoreCase))e.Cancel=true;else{ready=false;timer.Stop();}};
   core.NewWindowRequested+=(_,e)=>e.Handled=true;
   core.WebResourceRequested+=(_,e)=>{if(!e.Request.Uri.StartsWith("https://tardis.local/",StringComparison.OrdinalIgnoreCase))e.Response=core.Environment.CreateWebResourceResponse(null,403,"Blocked","");};
   core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   core.NavigationCompleted+=async (_,e)=>{if(!e.IsSuccess)return;ready=true;if(embedded)await Script("wallpaper.native();wallpaper.desktopGestures("+(desktopGestures?"true":"false")+")");await Script("wallpaper.quality(\'"+quality+"\')");await Script("wallpaper.setPaused("+(paused?"true":"false")+");wallpaper.setActive("+(rendering?"true":"false")+")");timer.Start();if(!guideAutoAttempted){guideAutoAttempted=true;if(!GuideSeen())await ShowArchive(true);}};
   await core.AddScriptToExecuteOnDocumentCreatedAsync("window.__TARDIS_NATIVE_HOST=true;");
   core.Navigate("https://tardis.local/index.html");
  }catch(Exception ex){MessageBox.Show("TARDIS Desktop could not start. Check the Microsoft WebView2 Runtime.\n"+ex.Message);Close();}
 }
 Form? archiveWindow;
 bool archiveOpening;
 async Task OpenArchiveGuide(CoreWebView2 core){
  try{var opened=await core.ExecuteScriptAsync("typeof wallpaper.guide === 'function' && (wallpaper.guide(),true)");archiveGuideShown=opened=="true";}catch{}
 }
 async Task ShowArchive(bool guide=false){
  if(!ready||IsDisposed)return;
  if(archiveWindow is {IsDisposed:false}){archiveWindow.Activate();if(guide){if(archiveLoaded&&archiveView?.CoreWebView2 is { } existing)await OpenArchiveGuide(existing);else guideOnLoad=true;}return;}
  if(archiveOpening){guideOnLoad|=guide;return;}
  archiveOpening=true;guideOnLoad=guide;archiveLoaded=archiveGuideShown=false;
  try{
   string snapshot=await web.ExecuteScriptAsync("wallpaper.archiveSnapshot()");
   var dialog=new Form(){Text="TARDIS · Archive",Size=new Size(560,700),MinimumSize=new Size(360,440),StartPosition=FormStartPosition.CenterScreen,BackColor=Color.FromArgb(3,7,17),ShowInTaskbar=true};
   archiveWindow=dialog;
   var view=new WebView2(){Dock=DockStyle.Fill};archiveView=view;dialog.Controls.Add(view);
   dialog.FormClosed+=(_,_)=>{if(archiveGuideShown)MarkGuideSeen();archiveWindow=null;archiveView=null;archiveLoaded=archiveGuideShown=guideOnLoad=false;view.Dispose();dialog.Dispose();};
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
    if(message=="guide-seen"){MarkGuideSeen();return;}
    if(message.StartsWith("backup:",StringComparison.Ordinal)){await HandleBackup(dialog,core,message);return;}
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
   await core.AddScriptToExecuteOnDocumentCreatedAsync("window.__TARDIS_NATIVE_HOST=true;window.__TARDIS_ARCHIVE_ONLY=true;");
   core.NavigationCompleted+=async (_,e)=>{if(!e.IsSuccess||dialog.IsDisposed)return;await core.ExecuteScriptAsync("wallpaper.loadArchiveSnapshot("+snapshot+")");if(dialog.IsDisposed)return;archiveLoaded=true;if(guideOnLoad){guideOnLoad=false;await OpenArchiveGuide(core);}};
   core.Navigate("https://tardis.local/index.html");
  }catch(Exception ex){archiveWindow?.Close();MessageBox.Show(ex.Message,"TARDIS Archive");}
  finally{archiveOpening=false;}
 }
 const int MaxBackup=2*1024*1024, MaxBackupMessage=5*1024*1024;
 static readonly UTF8Encoding BackupUtf8=new(false,true);
 bool backupBusy;
 static bool BackupTrue(JsonElement obj,string key)=>obj.ValueKind==JsonValueKind.Object&&obj.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
 static string BackupPath(string selected){
  var path=Path.GetFullPath(selected);
  if(path.StartsWith(@"\\",StringComparison.Ordinal)||path.Length<4||path[1]!=':'||path.IndexOf(':',2)>=0||
     !string.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase))
   throw new IOException("Select a local .json archive.");
  return path;
 }
 static string BackupName(JsonElement obj){
  if(obj.TryGetProperty("name",out var n)&&n.ValueKind==JsonValueKind.String){
   var s=n.GetString()??"";
   if(s.Length is >5 and <=96&&System.Text.RegularExpressions.Regex.IsMatch(s,@"^[A-Za-z0-9][A-Za-z0-9._-]*\.json$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return s;
  }
  return "TARDIS-archive.json";
 }
 static async Task<string> ReadBackup(string path){
  await using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,8192,true);
  if(f.Length==0||f.Length>MaxBackup)throw new IOException("Invalid archive size.");
  var bytes=new byte[(int)f.Length];await f.ReadExactlyAsync(bytes);
  if(f.ReadByte()!=-1)throw new IOException("Archive changed while reading.");
  var start=bytes.Length>=3&&bytes[0]==0xef&&bytes[1]==0xbb&&bytes[2]==0xbf?3:0;
  return BackupUtf8.GetString(bytes,start,bytes.Length-start);
 }
 async Task HandleBackup(Form dialog,CoreWebView2 core,string message){
  async Task Reply(object result){
   if(dialog.IsDisposed)return;
   try{await core.ExecuteScriptAsync("wallpaper.resolveBackup("+JsonSerializer.Serialize(result)+")");}catch{}
  }
  if(backupBusy){await Reply(new{ok=false,error="An archive file operation is already open."});return;}
  backupBusy=true;
  try{
   if(message.Length>MaxBackupMessage+7||Encoding.UTF8.GetByteCount(message)>MaxBackupMessage+7){
    await Reply(new{ok=false,error="Archive request is too large."});return;
   }
   var raw=message.Substring(7);
   using var request=JsonDocument.Parse(raw);
   var command=request.RootElement;
   if(command.ValueKind!=JsonValueKind.Object||!command.TryGetProperty("op",out var opValue)||opValue.ValueKind!=JsonValueKind.String){
    await Reply(new{ok=false,error="Invalid archive request."});return;
   }
   var op=opValue.GetString();
   if(op=="pick"){
    using var picker=new OpenFileDialog{Title="Open a TARDIS backup",Filter="TARDIS archives (*.json)|*.json",CheckPathExists=true,CheckFileExists=true,Multiselect=false,RestoreDirectory=true};
    if(picker.ShowDialog(dialog)!=DialogResult.OK){await Reply(new{ok=false,cancelled=true});return;}
    await Reply(new{ok=true,fileText=await ReadBackup(BackupPath(picker.FileName))});return;
   }
   if(op is not ("status" or "save" or "switch" or "export")){await Reply(new{ok=false,error="Unknown archive request."});return;}
   if(!ready||web.IsDisposed){await Reply(new{ok=false,error="The wallpaper is not ready."});return;}
   var resultText=await web.ExecuteScriptAsync("wallpaper.backupCommand("+JsonSerializer.Serialize(raw)+")");
   if(dialog.IsDisposed)return;
   if(resultText.Length>MaxBackupMessage){await Reply(new{ok=false,error="Archive response is too large."});return;}
   using var resultDoc=JsonDocument.Parse(resultText);
   var result=resultDoc.RootElement;
   if(result.ValueKind!=JsonValueKind.Object){await Reply(new{ok=false,error="The wallpaper could not handle this archive request."});return;}
   if(op=="export"&&BackupTrue(result,"ok")){
    if(!result.TryGetProperty("text",out var v)||v.ValueKind!=JsonValueKind.String){await Reply(new{ok=false,error="No archive file was returned."});return;}
    var text=v.GetString()??"";
    if(text.Length==0||BackupUtf8.GetByteCount(text)>MaxBackup){await Reply(new{ok=false,error="Archive backup exceeds 2 MiB."});return;}
    using var picker=new SaveFileDialog{Title="Save a TARDIS backup",Filter="TARDIS archives (*.json)|*.json",DefaultExt="json",FileName=BackupName(result),AddExtension=true,OverwritePrompt=false,CheckPathExists=true,RestoreDirectory=true};
    if(picker.ShowDialog(dialog)!=DialogResult.OK){await Reply(new{ok=false,cancelled=true});return;}
    var path=BackupPath(picker.FileName);
    var temp=Path.Combine(Path.GetDirectoryName(path)!,".tardis-"+Guid.NewGuid().ToString("N")+".tmp");
    try{await File.WriteAllTextAsync(temp,text,BackupUtf8);File.Move(temp,path,false);}
    finally{if(File.Exists(temp))try{File.Delete(temp);}catch{}}
    await Reply(new{ok=true,message="Backup saved."});return;
   }
   if(op=="switch"&&BackupTrue(result,"ok")&&BackupTrue(result,"switching")){
    dialog.Close();
    if(!web.IsDisposed&&ready)await web.ExecuteScriptAsync("wallpaper.reloadBackupSlot()");
    return;
   }
   await Reply(result);
  }catch(JsonException){await Reply(new{ok=false,error="Invalid archive request JSON."});}
  catch(DecoderFallbackException){await Reply(new{ok=false,error="Select a UTF-8 JSON backup no larger than 2 MiB."});}
  catch(Exception){await Reply(new{ok=false,error="The archive file operation did not complete."});}
  finally{backupBusy=false;}
 }
 async Task Script(string code){if(!ready||IsDisposed)return;try{await web.ExecuteScriptAsync(code);}catch{lastDesktopInput="";}}
 async Task Tick(){
  if(busy||!ready||IsDisposed)return;busy=true;
  try{
   if(embedded && !Native.IsWindow(host)){timer.Stop();Close();return;}
   if(ticks++%20==0){bool next=!locked&&(!autoPause||!embedded||!FullscreenOnPrimary());if(next!=rendering){rendering=next;await Script("wallpaper.setActive("+(rendering?"true":"false")+")");}}
   if(!rendering||paused)return;
   var pt=PointToClient(Cursor.Position);bool inside=ClientRectangle.Contains(pt);
   if(embedded){var fg=Native.GetForegroundWindow();var cls=Native.ClassName(fg);inside&=cls is "Progman" or "WorkerW" or "Shell_TrayWnd";}
   string x=((double)pt.X/Math.Max(1,ClientSize.Width)).ToString("F4",CultureInfo.InvariantCulture);
   string y=((double)pt.Y/Math.Max(1,ClientSize.Height)).ToString("F4",CultureInfo.InvariantCulture);
   if(embedded){
    // Observe ordinary desktop input without a mouse hook or consuming the click.
    bool down=(Native.GetAsyncKeyState(1)&0x8000)!=0;
    bool enabled=desktopGestures&&inside;
    if(!enabled)gestureEligible=false;
    if(enabled&&down!=gestureDown){
     var screen=Cursor.Position;var point=new Native.POINT{X=screen.X,Y=screen.Y};
     if(down)gestureEligible=Native.IsEmptyDesktopPoint(point);
     else if(gestureEligible)gestureEligible=Native.IsEmptyDesktopPoint(point);
    }
    bool clear=enabled&&(!(down||gestureDown)||gestureEligible);
    gestureDown=down;
    if(!down)gestureEligible=false;
    string script="wallpaper.pointer("+x+","+y+","+(inside?"true":"false")+");wallpaper.gestureInput("+(down?"true":"false")+","+x+","+y+","+(clear?"true":"false")+")";
    if(script!=lastDesktopInput){lastDesktopInput=script;await Script(script);}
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
 [DllImport("oleacc.dll")] static extern int AccessibleObjectFromPoint(POINT pt,[MarshalAs(UnmanagedType.Interface)]out Accessibility.IAccessible? item,[MarshalAs(UnmanagedType.Struct)]out object child);
 internal static bool IsEmptyDesktopPoint(POINT point){
  var cls=ClassName(WindowFromPoint(point));
  if(cls is "Progman" or "WorkerW")return true;
  if(cls is not ("SysListView32" or "SHELLDLL_DefView"))return false;
  // In Explorer the same ListView window contains both icons and background.
  // Accept only the root list (CHILDID_SELF, ROLE_SYSTEM_LIST), not icon children.
  try{return AccessibleObjectFromPoint(point,out var item,out var child)==0
      &&item!=null&&child is int id&&id==0&&item.get_accRole(id) is int role&&role==0x21;}
  catch(COMException){return false;}
  catch(InvalidCastException){return false;}
 }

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