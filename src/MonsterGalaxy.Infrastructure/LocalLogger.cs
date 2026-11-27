using Microsoft.Extensions.Logging;
using System.Text.Json;
namespace MonsterGalaxy.Infrastructure;
public sealed class LocalLoggerProvider(AppPaths paths) : ILoggerProvider
{
 private readonly object gate = new();
 public ILogger CreateLogger(string categoryName) => new LocalLogger(this, categoryName);
 public void Dispose() { }
 private void Write(string category, LogLevel level, string code)
 {
  try { lock (gate) { var dir = Path.Combine(paths.Root,"Logs"); foreach(var old in Directory.EnumerateFiles(dir,"*.log").Where(f=>File.GetLastWriteTimeUtc(f)<DateTime.UtcNow.AddDays(-14))) File.Delete(old); var file = Path.Combine(dir,DateTime.UtcNow.ToString("yyyy-MM-dd")+".log"); if (File.Exists(file) && new FileInfo(file).Length>2_000_000) return; File.AppendAllText(file,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,level=level.ToString(),category,code})+Environment.NewLine); } } catch(IOException) { } catch(UnauthorizedAccessException) { }
 }
 private sealed class LocalLogger(LocalLoggerProvider owner,string category):ILogger
 {
  public IDisposable? BeginScope<TState>(TState state) where TState:notnull => null;
  public bool IsEnabled(LogLevel level)=>level>=LogLevel.Information;
  // Only fixed numeric event identifiers are logged: never format exceptions, URLs or arbitrary payloads.
  public void Log<TState>(LogLevel level,EventId id,TState state,Exception? exception,Func<TState,Exception?,string> formatter) { if(IsEnabled(level)) owner.Write(category,level,"Event"+id.Id); }
 }
}
