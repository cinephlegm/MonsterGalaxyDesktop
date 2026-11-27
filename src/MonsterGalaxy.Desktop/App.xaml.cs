using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MonsterGalaxy.Infrastructure;
namespace MonsterGalaxy.Desktop;
public partial class App : Application
{
 private ServiceProvider? services;
 private System.Threading.Mutex? instance;
 protected override void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e);
  instance = new System.Threading.Mutex(true,@"Local\MonsterGalaxyDesktop",out var first);
  if(!first) { MessageBox.Show("Monster Galaxy Desktop is already running."); Shutdown(); return; }
  try {
   var collection=new ServiceCollection(); collection.AddSingleton(new AppPaths()); collection.AddSingleton<SettingsStore>();
   collection.AddLogging(b=>b.AddProvider(new LocalLoggerProvider(new AppPaths())));
   collection.AddSingleton<GameHostService>(); collection.AddSingleton<ShellViewModel>(); collection.AddSingleton<MainWindow>();
   services=collection.BuildServiceProvider();
   DispatcherUnhandledException += (_,args)=> { services.GetRequiredService<ILogger<App>>().LogError(new EventId(999),"Unhandled error"); MessageBox.Show("An unexpected application error occurred. Local data is preserved. Restart the application; inspect the local diagnostic event log if it repeats.","Monster Galaxy Desktop"); args.Handled=true; Shutdown(1); };
   services.GetRequiredService<MainWindow>().Show();
  } catch(Exception) { MessageBox.Show("Application storage could not be initialized. Check free disk space and access to your LocalAppData folder."); Shutdown(1); }
 }
 protected override void OnExit(ExitEventArgs e) { services?.Dispose(); instance?.Dispose(); base.OnExit(e); }
}
