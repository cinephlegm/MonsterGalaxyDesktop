using Xunit;
using MonsterGalaxy.Core;
using MonsterGalaxy.Infrastructure;
using Microsoft.Extensions.Logging;
namespace MonsterGalaxy.Security.Tests;
public sealed class ImportAndLoggingTests:IDisposable
{
 private readonly string root=Path.Combine(Path.GetTempPath(),"MonsterGalaxyTests",Guid.NewGuid().ToString("N"));
 [Theory] [InlineData("null")] [InlineData("{\"Version\":2,\"Entries\":[],\"Goals\":[]}")] [InlineData("{\"Version\":1,\"Entries\":[null],\"Goals\":[]}")]
 public async Task RejectsInvalidImport(string json) { Directory.CreateDirectory(root); var file=Path.Combine(root,"import.json"); await File.WriteAllTextAsync(file,json); await Assert.ThrowsAsync<InvalidDataException>(()=>CollectionStore.ValidateImportAsync(file)); }
 [Fact] public void LoggerNeverFormatsSensitivePayload() { var p=new AppPaths(root); using var provider=new LocalLoggerProvider(p); var logger=provider.CreateLogger("Test"); logger.LogError(new EventId(123),new Exception("password=SENSITIVE-MARKER"),"https://example.com/?token=SENSITIVE-MARKER"); var log=File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(root,"Logs")))); Assert.DoesNotContain("SENSITIVE-MARKER",log); Assert.Contains("Event123",log); }
 [Fact] public async Task FutureSettingsRecoverWithoutRemovingFile() { var p=new AppPaths(root); await File.WriteAllTextAsync(p.Settings,"{\"Version\":99}"); var store=new SettingsStore(p); Assert.Equal(1,(await store.LoadAsync()).Version); Assert.True(store.Recovered); Assert.Contains("99",await File.ReadAllTextAsync(p.Settings)); }
 public void Dispose() { if(Directory.Exists(root)) Directory.Delete(root,true); }
}
