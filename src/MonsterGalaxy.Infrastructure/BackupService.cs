using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using MonsterGalaxy.Core;
namespace MonsterGalaxy.Infrastructure;
public sealed class BackupService(AppPaths paths,CollectionStore store)
{
 private static readonly HashSet<string> Allowed=["database.db","settings.json","manifest.json"];
 private static string Hash(string file)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
 public async Task<string> CreateAsync(AppSettings settings,CancellationToken ct=default)
 {
  var staging=Path.Combine(paths.Backups,"stage-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(staging);
  var output=Path.Combine(paths.Backups,"backup-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffff")+".zip");
  try { await store.SnapshotAsync(Path.Combine(staging,"database.db"),ct); await File.WriteAllTextAsync(Path.Combine(staging,"settings.json"),JsonSerializer.Serialize(settings.Validate()),ct); var manifest=new BackupManifest(1,DateTimeOffset.UtcNow,Hash(Path.Combine(staging,"database.db")),Hash(Path.Combine(staging,"settings.json"))); await File.WriteAllTextAsync(Path.Combine(staging,"manifest.json"),JsonSerializer.Serialize(manifest),ct); ZipFile.CreateFromDirectory(staging,output+".tmp"); File.Move(output+".tmp",output); return output; } finally { Directory.Delete(staging,true); }
 }
 public async Task<ValidatedBackup> ValidateAsync(string file,CancellationToken ct=default)
 {
  if(new FileInfo(file).Length>100_000_000) throw new InvalidDataException("Backup is too large.");
  var staging=Path.Combine(paths.Backups,"validate-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(staging);
  try {
   using(var zip=ZipFile.OpenRead(file)) { if(zip.Entries.Count!=3 || zip.Entries.Select(e=>e.FullName).Distinct().Count()!=3) throw new InvalidDataException("Invalid backup entries.");
    foreach(var e in zip.Entries) { ct.ThrowIfCancellationRequested(); if(!Allowed.Contains(e.FullName) || e.Length>100_000_000 || (e.FullName!="database.db" && e.Length>1_000_000)) throw new InvalidDataException("Invalid backup path or size."); e.ExtractToFile(Path.Combine(staging,e.FullName)); }
   }
   var manifest=JsonSerializer.Deserialize<BackupManifest>(await File.ReadAllTextAsync(Path.Combine(staging,"manifest.json"),ct))??throw new InvalidDataException();
   if(manifest.Version!=1 || manifest.DatabaseHash!=Hash(Path.Combine(staging,"database.db")) || manifest.SettingsHash!=Hash(Path.Combine(staging,"settings.json"))) throw new InvalidDataException("Backup hashes do not match.");
   CollectionStore.ValidateDatabase(Path.Combine(staging,"database.db"));
   var s=JsonSerializer.Deserialize<AppSettings>(await File.ReadAllTextAsync(Path.Combine(staging,"settings.json"),ct))??throw new InvalidDataException(); if(s.Version!=1) throw new InvalidDataException("Unsupported settings version.");
   return new ValidatedBackup(staging,manifest,s.Validate());
  } catch { Directory.Delete(staging,true); throw; }
 }
 public async Task RestoreAsync(ValidatedBackup backup,CancellationToken ct=default)
 {
  // Create a rollback archive before any replacement. Browser credentials are never included.
  var previous=await new SettingsStore(paths).LoadAsync(ct); await CreateAsync(previous,ct);
  await store.RestoreDatabaseAsync(Path.Combine(backup.Directory,"database.db"),ct);
  try { await new SettingsStore(paths).SaveAsync(backup.Settings,ct); }
  catch { var rollback=paths.Database+".rollback"; if(File.Exists(rollback)) await store.RestoreDatabaseAsync(rollback,CancellationToken.None); throw; }
 }
 public void Retain(int count) { foreach(var f in new DirectoryInfo(paths.Backups).GetFiles("backup-*.zip").OrderByDescending(f=>f.LastWriteTimeUtc).Skip(Math.Clamp(count,1,100))) f.Delete(); }
}
public sealed record BackupManifest(int Version,DateTimeOffset CreatedUtc,string DatabaseHash,string SettingsHash);
public sealed class ValidatedBackup(string directory,BackupManifest manifest,AppSettings settings):IDisposable
{
 public string Directory { get; }=directory;
 public BackupManifest Manifest { get; }=manifest;
 public AppSettings Settings { get; }=settings;
 public void Dispose()=>System.IO.Directory.Delete(Directory,true);
}
