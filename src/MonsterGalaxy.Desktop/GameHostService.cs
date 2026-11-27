using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Extensions.Logging;
using MonsterGalaxy.Core;
using MonsterGalaxy.Infrastructure;
namespace MonsterGalaxy.Desktop;
public sealed class GameHostService(AppPaths paths,ILogger<GameHostService> logger):IDisposable
{
 private CoreWebView2Environment? environment;
 private WebView2? view;
 private readonly CancellationTokenSource lifetime=new();
 private int recoveryCount;
 private bool initializing;
 public event Action<string,bool>? StatusChanged;
 public event Action? FullscreenRequested;
 public event Action? BrowserRecreationRequested;
 public string RuntimeVersion => environment?.BrowserVersionString ?? "Unavailable";
 public CoreWebView2Environment? Environment => environment;
 public CoreWebView2? Core => view?.CoreWebView2;
 public async Task InitializeAsync(WebView2 control,CancellationToken ct)
 {
  if(initializing || lifetime.IsCancellationRequested) return;
  initializing=true;
  try {
   StatusChanged?.Invoke("Checking WebView2 Runtime",false);
   _=CoreWebView2Environment.GetAvailableBrowserVersionString();
   environment ??= await CoreWebView2Environment.CreateAsync(userDataFolder:paths.Profile);
   ct.ThrowIfCancellationRequested(); lifetime.Token.ThrowIfCancellationRequested();
   view=control; await control.EnsureCoreWebView2Async(environment);
   ct.ThrowIfCancellationRequested(); lifetime.Token.ThrowIfCancellationRequested();
   var core=control.CoreWebView2;
   core.Settings.AreHostObjectsAllowed=false; core.Settings.IsWebMessageEnabled=false;
   core.Settings.AreDevToolsEnabled=false; core.Settings.AreBrowserAcceleratorKeysEnabled=false;
   core.Settings.AreDefaultContextMenusEnabled=false; core.Settings.IsStatusBarEnabled=false;
   core.NavigationStarting+=NavigationStarting; core.NavigationCompleted+=NavigationCompleted;
   core.NewWindowRequested+=NewWindow; core.PermissionRequested+=Permission;
   core.DownloadStarting+=Download; core.ProcessFailed+=ProcessFailed;
   core.ContainsFullScreenElementChanged+=Fullscreen;
   core.Navigate(NavigationPolicy.GameUrl);
  } catch(WebView2RuntimeNotFoundException) { StatusChanged?.Invoke("WebView2 Runtime missing. Install Microsoft Evergreen Runtime, then restart.",true); }
  catch(OperationCanceledException) { }
  catch(Exception ex) { logger.LogError(new EventId(101),ex,"Browser initialization failed"); StatusChanged?.Invoke("Browser initialization failed. Retry or restart the application.",true); }
  finally { initializing=false; }
 }
 private void NavigationStarting(object? s,CoreWebView2NavigationStartingEventArgs e)
 {
  var decision=NavigationPolicy.Decide(e.Uri);
  if(decision!=NavigationDecision.Game) { e.Cancel=true; if(decision==NavigationDecision.External && e.IsUserInitiated) OpenExternal(e.Uri); return; }
  StatusChanged?.Invoke("Loading game",false);
 }
 private void NavigationCompleted(object? s,CoreWebView2NavigationCompletedEventArgs e) => StatusChanged?.Invoke(e.IsSuccess?"Connected · remote game":"Connection unavailable · "+e.WebErrorStatus,!e.IsSuccess);
 private void NewWindow(object? s,CoreWebView2NewWindowRequestedEventArgs e) { e.Handled=true; if(e.IsUserInitiated) OpenExternal(e.Uri); }
 public static void OpenExternal(string url)
 {
  if(NavigationPolicy.Decide(url)==NavigationDecision.Block) return;
  if(MessageBox.Show("Open this HTTPS website in your default browser?\n\n"+new Uri(url).GetLeftPart(UriPartial.Authority),"External website",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)
   try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true}); } catch(System.ComponentModel.Win32Exception) { MessageBox.Show("The default browser could not be opened."); }
 }
 private static void Permission(object? s,CoreWebView2PermissionRequestedEventArgs e) { e.State=CoreWebView2PermissionState.Deny; e.SavesInProfile=false; }
 private static void Download(object? s,CoreWebView2DownloadStartingEventArgs e) { e.Cancel=true; e.Handled=true; }
 private void Fullscreen(object? s,object e) => FullscreenRequested?.Invoke();
 private async void ProcessFailed(object? s,CoreWebView2ProcessFailedEventArgs e)
 {
  logger.LogWarning(new EventId(102),"WebView2 process failed");
  if(++recoveryCount>3) { StatusChanged?.Invoke("Browser recovery limit reached. Restart the application.",true); return; }
  StatusChanged?.Invoke("Recovering browser",true);
  try { await Task.Delay(TimeSpan.FromSeconds(2*recoveryCount),lifetime.Token); if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited) { Detach(); BrowserRecreationRequested?.Invoke(); } else Core?.Reload(); }
  catch(OperationCanceledException) { }
  catch(Exception ex) { logger.LogWarning(new EventId(103),ex,"Recovery failed"); StatusChanged?.Invoke("Recovery failed. Restart the application.",true); }
 }
 public void Reload() { if(Core is null) return; Core.Navigate(NavigationPolicy.GameUrl); }
 public void Detach()
 {
  if(Core is { } c) { c.NavigationStarting-=NavigationStarting; c.NavigationCompleted-=NavigationCompleted; c.NewWindowRequested-=NewWindow; c.PermissionRequested-=Permission; c.DownloadStarting-=Download; c.ProcessFailed-=ProcessFailed; c.ContainsFullScreenElementChanged-=Fullscreen; }
  view?.Dispose(); view=null;
 }
 public void Dispose() { lifetime.Cancel(); Detach(); lifetime.Dispose(); }
}
