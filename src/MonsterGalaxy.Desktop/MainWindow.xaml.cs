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
 private void CollectionClick(object s,RoutedEventArgs e) => MessageBox.Show(this,"Collection tools are being implemented.");
 private void DiagnosticsClick(object s,RoutedEventArgs e) => MessageBox.Show(this,"Runtime: "+host.RuntimeVersion+"\nRendering adapter: Unverified\nGPU utilization: Unavailable","Diagnostics");
 private void SettingsClick(object s,RoutedEventArgs e) => MessageBox.Show(this,"Settings interface is being implemented.");
 private void CaptureClick(object s,RoutedEventArgs e) => MessageBox.Show(this,"Screenshot interface is being implemented.");
 private async void OnClosing(object? sender,CancelEventArgs e)
 {
  if(closing) return; e.Cancel=true;
  if(settings.ConfirmClose && MessageBox.Show(this,"Close Monster Galaxy Desktop? The online game session will end.","Close",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
  closing=true;
  try { var r=fullscreen?previousBounds:RestoreBounds; settings=settings with { Width=r.Width,Height=r.Height,Left=r.Left,Top=r.Top,Maximized=fullscreen?previousState==WindowState.Maximized:WindowState==WindowState.Maximized }; await store.SaveAsync(settings); }
  catch(Exception) { MessageBox.Show(this,"Window settings could not be saved. Check available storage."); }
  lifetime.Cancel(); host.StatusChanged-=Status; host.FullscreenRequested-=WebFullscreen; host.BrowserRecreationRequested-=Recreate; host.Detach(); lifetime.Dispose(); Close();
 }
}
