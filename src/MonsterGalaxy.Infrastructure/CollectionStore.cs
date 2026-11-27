using Microsoft.Data.Sqlite;
using MonsterGalaxy.Core;
using System.Text.Json;
using System.Text;
namespace MonsterGalaxy.Infrastructure;
public sealed class CollectionStore(AppPaths paths):IDisposable
{
 private readonly SemaphoreSlim gate=new(1,1);
 public static SqliteConnection Open(string file) { var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=file,Pooling=false}.ToString()); c.Open(); return c; }
 public async Task InitializeAsync(CancellationToken ct=default)
 {
  await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="PRAGMA user_version"; var v=Convert.ToInt32(q.ExecuteScalar()); if(v>1) throw new InvalidDataException("This database requires a newer application.");
   using var tx=c.BeginTransaction(); q.Transaction=tx; q.CommandText="""
   CREATE TABLE IF NOT EXISTS MogaEntry(Id TEXT PRIMARY KEY,Name TEXT NOT NULL COLLATE NOCASE UNIQUE,Owned INTEGER NOT NULL CHECK(Owned IN(0,1)),Data TEXT NOT NULL);
   CREATE INDEX IF NOT EXISTS IX_MogaEntry_Owned ON MogaEntry(Owned);
   CREATE TABLE IF NOT EXISTS PersonalGoal(Id TEXT PRIMARY KEY,Data TEXT NOT NULL);
   CREATE TABLE IF NOT EXISTS PlaySession(Id TEXT PRIMARY KEY,StartedUtc TEXT NOT NULL,LastSeenUtc TEXT NOT NULL,OpenSeconds REAL NOT NULL CHECK(OpenSeconds>=0),ForegroundSeconds REAL NOT NULL CHECK(ForegroundSeconds>=0),Closed INTEGER NOT NULL CHECK(Closed IN(0,1)));
   PRAGMA user_version=1;
   """; q.ExecuteNonQuery(); tx.Commit();
  } finally { gate.Release(); }
 }
 public async Task<List<MogaEntry>> ReadAsync(CancellationToken ct=default)
 {
  await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="SELECT Data FROM MogaEntry ORDER BY Name"; using var r=q.ExecuteReader(); var result=new List<MogaEntry>(); while(r.Read()) { ct.ThrowIfCancellationRequested(); var e=JsonSerializer.Deserialize<MogaEntry>(r.GetString(0))??throw new InvalidDataException("Invalid collection entry."); e.Validate(); result.Add(e); } return result; } finally { gate.Release(); }
 }
 public async Task SaveAsync(MogaEntry entry,CancellationToken ct=default)
 {
  entry.Validate(); await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="INSERT INTO MogaEntry(Id,Name,Owned,Data) VALUES($id,$name,$owned,$data) ON CONFLICT(Id) DO UPDATE SET Name=$name,Owned=$owned,Data=$data"; q.Parameters.AddWithValue("$id",entry.Id.ToString()); q.Parameters.AddWithValue("$name",entry.Name.Trim()); q.Parameters.AddWithValue("$owned",entry.Owned?1:0); q.Parameters.AddWithValue("$data",JsonSerializer.Serialize(entry with{Name=entry.Name.Trim()})); q.ExecuteNonQuery(); } finally { gate.Release(); }
 }
 public async Task DeleteAsync(Guid id,CancellationToken ct=default) { await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="DELETE FROM MogaEntry WHERE Id=$id"; q.Parameters.AddWithValue("$id",id.ToString()); q.ExecuteNonQuery(); } finally { gate.Release(); } }
 public async Task<List<PersonalGoal>> GoalsAsync(CancellationToken ct=default)
 {
  await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="SELECT Data FROM PersonalGoal"; using var r=q.ExecuteReader(); var list=new List<PersonalGoal>(); while(r.Read()) list.Add(JsonSerializer.Deserialize<PersonalGoal>(r.GetString(0))??throw new InvalidDataException()); return list; } finally { gate.Release(); }
 }
 public async Task SaveGoalAsync(PersonalGoal goal,CancellationToken ct=default) { goal.Validate(); await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="INSERT INTO PersonalGoal VALUES($id,$data) ON CONFLICT(Id) DO UPDATE SET Data=$data"; q.Parameters.AddWithValue("$id",goal.Id.ToString()); q.Parameters.AddWithValue("$data",JsonSerializer.Serialize(goal)); q.ExecuteNonQuery(); } finally { gate.Release(); } }
 public async Task DeleteGoalAsync(Guid id) { await gate.WaitAsync(); try { using var c=Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="DELETE FROM PersonalGoal WHERE Id=$id"; q.Parameters.AddWithValue("$id",id.ToString()); q.ExecuteNonQuery(); } finally { gate.Release(); } }
 public async Task ExportJsonAsync(string file,CancellationToken ct=default) { var archive=new CollectionArchive(1,await ReadAsync(ct),await GoalsAsync(ct)); await File.WriteAllTextAsync(file,JsonSerializer.Serialize(archive,new JsonSerializerOptions{WriteIndented=true}),ct); }
 public static async Task<CollectionArchive> ValidateImportAsync(string file,CancellationToken ct=default)
 {
  if(new FileInfo(file).Length>5_000_000) throw new InvalidDataException("Import limit is 5 MB.");
  await using var s=File.OpenRead(file); var a=await JsonSerializer.DeserializeAsync<CollectionArchive>(s,new JsonSerializerOptions{MaxDepth=32},ct)??throw new InvalidDataException("Empty import.");
  if(a.Version!=1 || a.Entries is null || a.Goals is null || a.Entries.Count>10000 || a.Goals.Count>10000) throw new InvalidDataException("Unsupported or oversized archive.");
  foreach(var e in a.Entries) { if(e is null) throw new InvalidDataException(); e.Validate(); } foreach(var g in a.Goals) { if(g is null) throw new InvalidDataException(); g.Validate(); }
  if(a.Entries.Select(x=>x.Id).Distinct().Count()!=a.Entries.Count || a.Entries.Select(x=>x.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=a.Entries.Count || a.Goals.Select(x=>x.Id).Distinct().Count()!=a.Goals.Count) throw new InvalidDataException("Duplicate entries in import."); return a;
 }
 public async Task ImportAsync(CollectionArchive a,CancellationToken ct=default)
 {
  // Revalidate even when invoked independently of file validation.
  if(a.Version!=1 || a.Entries is null || a.Goals is null) throw new InvalidDataException(); foreach(var e in a.Entries) e.Validate(); foreach(var g in a.Goals) g.Validate();
  await gate.WaitAsync(ct); try { using var c=Open(paths.Database); using var tx=c.BeginTransaction(); using var q=c.CreateCommand(); q.Transaction=tx; q.CommandText="DELETE FROM MogaEntry; DELETE FROM PersonalGoal"; q.ExecuteNonQuery();
   foreach(var e in a.Entries) { ct.ThrowIfCancellationRequested(); q.Parameters.Clear(); q.CommandText="INSERT INTO MogaEntry VALUES($id,$name,$owned,$data)"; q.Parameters.AddWithValue("$id",e.Id.ToString()); q.Parameters.AddWithValue("$name",e.Name.Trim()); q.Parameters.AddWithValue("$owned",e.Owned?1:0); q.Parameters.AddWithValue("$data",JsonSerializer.Serialize(e)); q.ExecuteNonQuery(); }
   foreach(var g in a.Goals) { ct.ThrowIfCancellationRequested(); q.Parameters.Clear(); q.CommandText="INSERT INTO PersonalGoal VALUES($id,$data)"; q.Parameters.AddWithValue("$id",g.Id.ToString()); q.Parameters.AddWithValue("$data",JsonSerializer.Serialize(g)); q.ExecuteNonQuery(); } tx.Commit();
  } finally { gate.Release(); }
 }
 public async Task ExportCsvAsync(string file,CancellationToken ct=default)
 {
  var rows=await ReadAsync(ct); var props=typeof(MogaEntry).GetProperties(); var sb=new StringBuilder(string.Join(",",props.Select(x=>CsvValue.Escape(x.Name)))+"\r\n");
  foreach(var e in rows) sb.AppendLine(string.Join(",",props.Select(x=>CsvValue.Escape(Convert.ToString(x.GetValue(e),System.Globalization.CultureInfo.InvariantCulture))))); await File.WriteAllTextAsync(file,sb.ToString(),new UTF8Encoding(true),ct);
 }
 public async Task SnapshotAsync(string destination,CancellationToken ct=default) { await gate.WaitAsync(ct); try { using var source=Open(paths.Database); using var target=Open(destination); source.BackupDatabase(target); } finally { gate.Release(); } }
 public static void ValidateDatabase(string file) { using var c=Open(file); using var q=c.CreateCommand(); q.CommandText="PRAGMA quick_check"; if(!Equals(q.ExecuteScalar(),"ok")) throw new InvalidDataException("Database integrity check failed."); q.CommandText="PRAGMA user_version"; if(Convert.ToInt32(q.ExecuteScalar())!=1) throw new InvalidDataException("Unsupported database schema."); q.CommandText="SELECT Id,Name,Owned,Data FROM MogaEntry LIMIT 0; SELECT Id,Data FROM PersonalGoal LIMIT 0; SELECT Id,StartedUtc,LastSeenUtc,OpenSeconds,ForegroundSeconds,Closed FROM PlaySession LIMIT 0"; q.ExecuteNonQuery(); }
 public async Task RestoreDatabaseAsync(string source,CancellationToken ct=default)
 {
  ValidateDatabase(source); await gate.WaitAsync(ct); try { ct.ThrowIfCancellationRequested(); var staged=paths.Database+".restore"; File.Copy(source,staged,true); if(File.Exists(paths.Database)) File.Replace(staged,paths.Database,paths.Database+".rollback",true); else File.Move(staged,paths.Database); } finally { gate.Release(); }
 }
 public void Dispose()=>gate.Dispose();
}
