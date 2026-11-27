using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Wpf;
using MonsterGalaxy.Core;
using MonsterGalaxy.Infrastructure;
namespace MonsterGalaxy.Desktop;
public partial class MainWindow:Window
{
 private readonly GameHostService host;
 private readonly SettingsStore store;
 private readonly AppPaths paths;
 private readonly ShellViewModel model;
 private readonly CancellationTokenSource lifetime=new();
 private WebView2 browser=new();
 private AppSettings settings=new();
 private bool fullscreen,closing;
 private CollectionStore? collection;
 private PlaytimeService? playtime;
 private readonly System.Windows.Threading.DispatcherTimer timer=new();
 private bool lastForeground;
 private void Checkpoint(bool closed=false) { try { playtime?.Checkpoint(lastForeground,settings.PlaytimeEnabled,closed); } catch(Exception) { model.Status="Local playtime checkpoint failed; check storage."; } lastForeground=IsActive; }
 private async Task LocalToolsAsync() { collection=new CollectionStore(paths); await Task.Run(()=>collection.InitializeAsync(lifetime.Token)); playtime=new PlaytimeService(paths); lastForeground=IsActive; Activated+=(_,_)=>Checkpoint(); Deactivated+=(_,_)=>Checkpoint(); timer.Tick+=(_,_)=>Checkpoint(); ApplyMode(); timer.Start();
  if(settings.BackupIntervalDays>0) { var last=Directory.GetFiles(paths.Backups,"backup-*.zip").Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max(); if(DateTime.UtcNow-last>=TimeSpan.FromDays(settings.BackupIntervalDays)) { var b=new BackupService(paths,collection); await Task.Run(()=>b.CreateAsync(settings,lifetime.Token)); b.Retain(settings.BackupRetention); } }
 }
 private void ApplyMode()=>timer.Interval=TimeSpan.FromSeconds(settings.Mode switch{PerformanceMode.Balanced=>20,PerformanceMode.Performance=>30,PerformanceMode.PowerSaving=>60,_=>20});
 private Rect previousBounds;
 private WindowState previousState;
 public MainWindow(GameHostService host,SettingsStore store,AppPaths paths,ShellViewModel model)
 {
  InitializeComponent(); this.host=host; this.store=store; this.paths=paths; this.model=model; DataContext=model;
  host.StatusChanged+=Status; host.FullscreenRequested+=WebFullscreen; host.BrowserRecreationRequested+=Recreate;
 }
 private async void OnLoaded(object sender,RoutedEventArgs e)
 {
  settings=await store.LoadAsync(lifetime.Token); Width=settings.Width; Height=settings.Height;
  // Only restore placements intersecting the current virtual desktop; clamp to reachable bounds.
  if(settings.Left is double left && settings.Top is double top && left<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-80 && top<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-80 && left+Width>SystemParameters.VirtualScreenLeft+80 && top+Height>SystemParameters.VirtualScreenTop+80) { Left=Math.Clamp(left,SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-100); Top=Math.Clamp(top,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-100); }
  if(settings.Maximized) WindowState=WindowState.Maximized;
  if(store.Recovered) MessageBox.Show(this,"Settings could not be read. Defaults are in use; the existing file was preserved until settings are saved.","Settings recovered");
  try { await LocalToolsAsync(); } catch(Exception) { MessageBox.Show(this,"Local collection storage could not be initialized. The game remains available. Check storage access and free space."); }
  BrowserContainer.Children.Add(browser); await host.InitializeAsync(browser,lifetime.Token); ApplyBrowserSettings();
 }
 private void Status(string text,bool error) { model.Status=text; ErrorPanel.Visibility=error?Visibility.Visible:Visibility.Collapsed; browser.Visibility=error?Visibility.Hidden:Visibility.Visible; }
 private void WebFullscreen() { var requested=host.Core?.ContainsFullScreenElement==true; if(requested!=fullscreen) ToggleFullscreen(); }
 private async void Recreate() { BrowserContainer.Children.Clear(); browser=new(); BrowserContainer.Children.Add(browser); await host.InitializeAsync(browser,lifetime.Token); ApplyBrowserSettings(); }
 private void ApplyBrowserSettings() { browser.ZoomFactor=settings.Zoom; if(host.Core is {} c) c.IsMuted=settings.Mute; }
 private void ToggleFullscreen()
 {
  if(!fullscreen) { previousBounds=new Rect(Left,Top,Width,Height); previousState=WindowState; WindowState=WindowState.Normal; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; WindowState=WindowState.Maximized; Header.Visibility=Footer.Visibility=Visibility.Collapsed; fullscreen=true; }
  else { WindowState=WindowState.Normal; WindowStyle=WindowStyle.SingleBorderWindow; ResizeMode=ResizeMode.CanResize; Left=previousBounds.Left; Top=previousBounds.Top; Width=previousBounds.Width; Height=previousBounds.Height; WindowState=previousState; Header.Visibility=Footer.Visibility=Visibility.Visible; fullscreen=false; }
 }
 private void FullscreenClick(object s,RoutedEventArgs e)=>ToggleFullscreen();
 private void OnKeyDown(object sender,KeyEventArgs e)
 {
  if(!settings.ShortcutsEnabled) return;
  if(e.Key==Key.F11) { ToggleFullscreen(); e.Handled=true; return; }
  // Native shortcuts only when the native shell owns focus; browser text entry is never intercepted.
  if(browser.IsKeyboardFocusWithin) return;
  if(Keyboard.Modifiers==ModifierKeys.Control) {
   if(e.Key==Key.R) RetryClick(sender,e);
   else if(e.Key is Key.Add or Key.OemPlus) { settings=settings with{Zoom=Math.Min(2,settings.Zoom+.1)}; ApplyBrowserSettings(); }
   else if(e.Key is Key.Subtract or Key.OemMinus) { settings=settings with{Zoom=Math.Max(.5,settings.Zoom-.1)}; ApplyBrowserSettings(); }
   else if(e.Key is Key.D0 or Key.NumPad0) { settings=settings with{Zoom=1}; ApplyBrowserSettings(); }
   else return; e.Handled=true;
  } else if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)) { if(e.Key==Key.D) DiagnosticsClick(sender,e); else if(e.Key==Key.M) CollectionClick(sender,e); else if(e.Key==Key.S) SettingsClick(sender,e); else return; e.Handled=true; }
 }
 private async void RetryClick(object s,RoutedEventArgs e) { if(host.Core is null) { await host.InitializeAsync(browser,lifetime.Token); ApplyBrowserSettings(); } else if(MessageBox.Show(this,"Reload the original game? Unsaved actions may be interrupted.","Reload",MessageBoxButton.YesNo)==MessageBoxResult.Yes) host.Reload(); }
 private void RuntimeClick(object s,RoutedEventArgs e)=>GameHostService.OpenExternal("https://developer.microsoft.com/en-us/microsoft-edge/webview2/");
 private void WikiClick(object s,RoutedEventArgs e)=>GameHostService.OpenExternal("https://monstergalaxy.cc/wiki/mogas");
 private void AboutClick(object s,RoutedEventArgs e)=>MessageBox.Show(this,"Monster Galaxy Desktop 0.1.0\nUnofficial client. Not affiliated with or endorsed by the original game creators or revival operator.\nRemote gameplay and accounts remain authoritative. No telemetry. No bundled game assets.\nWebView2: "+host.RuntimeVersion,"About");
 private void CollectionClick(object s,RoutedEventArgs e) { if(collection is null) { MessageBox.Show(this,"Collection storage is unavailable."); return; } new CollectionWindow(collection){Owner=this}.ShowDialog(); }
 private async void DiagnosticsClick(object s,RoutedEventArgs e)
 {
  try { var report="Monster Galaxy Desktop 0.1.0\\nUTC: "+DateTimeOffset.UtcNow.ToString("u")+"\\nRuntime: "+host.RuntimeVersion+"\\nWPF rendering tier (native shell only): "+(System.Windows.Media.RenderCapability.Tier>>16)+"\\nWindow DPI: "+System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX+"\\n";
   report+=await new MonsterGalaxy.Graphics.GraphicsDiagnosticsService().CollectAsync(lifetime.Token);
   if(host.Environment is {} env) { foreach(var process in env.GetProcessInfos()) { try { using var p=System.Diagnostics.Process.GetProcessById(process.ProcessId); report+=$"\\nWebView2 {process.Kind}: PID {process.ProcessId}, working set {p.WorkingSet64/1048576d:F1} MiB"; } catch(ArgumentException) { } } }
   report+="\\n\\n"+(playtime?.Summary()??"Playtime unavailable");
   report=report.Replace("\\n","\n"); var text=report;
   NativeUi.Report(this,"Desktop diagnostics",report,async()=> { Directory.CreateDirectory(paths.Reports); var file=Path.Combine(paths.Reports,"diagnostics-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".txt"); await File.WriteAllTextAsync(file,text); MessageBox.Show(this,"Saved locally: "+file); }).ShowDialog();
  } catch(Exception) { MessageBox.Show(this,"Diagnostics unavailable. The game can continue normally."); }
 }
 private async void SettingsClick(object s,RoutedEventArgs e) { if(collection is null) { MessageBox.Show(this,"Local storage unavailable."); return; } Checkpoint(); var d=new SettingsWindow(settings,paths,collection,host){Owner=this}; if(d.ShowDialog()==true) { settings=d.Result; ApplyBrowserSettings(); ApplyMode(); try { await store.SaveAsync(settings); } catch(Exception) { MessageBox.Show(this,"Preferences could not be saved."); } if(Equals(d.Tag,"restored")) { closing=true; timer.Stop(); host.Detach(); Close(); } } }
 private async void CaptureClick(object s,RoutedEventArgs e)
 {
  if(host.Core is null) return;
  try { Directory.CreateDirectory(settings.ScreenshotDirectory); var file=Path.Combine(settings.ScreenshotDirectory,"MonsterGalaxy-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png"); await using(var output=File.Create(file)) await host.Core.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png,output);
   var d=new Window{Owner=this,Title="Screenshot saved",Width=570,Height=230,WindowStartupLocation=WindowStartupLocation.CenterOwner}; var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(18)}; panel.Children.Add(NativeUi.Text("PNG saved locally: "+file)); panel.Children.Add(NativeUi.Button("Copy image to clipboard",()=> { var image=new System.Windows.Media.Imaging.BitmapImage(); image.BeginInit(); image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; image.UriSource=new Uri(file); image.EndInit(); Clipboard.SetImage(image); })); panel.Children.Add(NativeUi.Button("Open screenshots folder",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(settings.ScreenshotDirectory){UseShellExecute=true}))); d.Content=panel; d.ShowDialog();
  } catch(Exception) { MessageBox.Show(this,"Screenshot could not be saved or copied. Check the screenshot folder and clipboard access."); }
 }
 private async void OnClosing(object? sender,CancelEventArgs e)
 {
  if(closing) return; e.Cancel=true;
  if(settings.ConfirmClose && MessageBox.Show(this,"Close Monster Galaxy Desktop? The online game session will end.","Close",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
  closing=true;
  try { timer.Stop(); Checkpoint(true); var r=fullscreen?previousBounds:RestoreBounds; settings=settings with { Width=r.Width,Height=r.Height,Left=r.Left,Top=r.Top,Maximized=fullscreen?previousState==WindowState.Maximized:WindowState==WindowState.Maximized }; await store.SaveAsync(settings); }
  catch(Exception) { MessageBox.Show(this,"Window settings could not be saved. Check available storage."); }
  lifetime.Cancel(); host.StatusChanged-=Status; host.FullscreenRequested-=WebFullscreen; host.BrowserRecreationRequested-=Recreate; host.Detach(); lifetime.Dispose(); collection?.Dispose(); Close();
 }
}
