using System.Diagnostics;
namespace MonsterGalaxy.Infrastructure;
public sealed class PlaytimeService(AppPaths paths)
{
 private readonly Guid id=Guid.NewGuid();
 private readonly Stopwatch clock=Stopwatch.StartNew();
 private double last,open,foreground;
 private readonly DateTimeOffset started=DateTimeOffset.UtcNow;
 public void Checkpoint(bool isForeground,bool enabled,bool closed=false)
 {
  var now=clock.Elapsed.TotalSeconds; var delta=Math.Max(0,now-last); last=now;
  if(!enabled) return;
  open+=delta; if(isForeground) foreground+=Math.Min(delta,30); // Delayed ticks/sleep never count as active foreground time.
  using var c=CollectionStore.Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="INSERT INTO PlaySession VALUES($id,$start,$seen,$open,$foreground,$closed) ON CONFLICT(Id) DO UPDATE SET LastSeenUtc=$seen,OpenSeconds=$open,ForegroundSeconds=$foreground,Closed=$closed";
  q.Parameters.AddWithValue("$id",id.ToString()); q.Parameters.AddWithValue("$start",started.ToString("O")); q.Parameters.AddWithValue("$seen",DateTimeOffset.UtcNow.ToString("O")); q.Parameters.AddWithValue("$open",open); q.Parameters.AddWithValue("$foreground",foreground); q.Parameters.AddWithValue("$closed",closed?1:0); q.ExecuteNonQuery();
 }
 public string Summary()
 {
  using var c=CollectionStore.Open(paths.Database); using var q=c.CreateCommand(); q.CommandText="SELECT StartedUtc,OpenSeconds,ForegroundSeconds,Closed FROM PlaySession"; using var r=q.ExecuteReader(); double total=0,fg=0,day=0,week=0,month=0; int interrupted=0; var now=DateTimeOffset.UtcNow; var weekStart=now.UtcDateTime.Date.AddDays(-(((int)now.DayOfWeek+6)%7));
  while(r.Read()) { var start=DateTimeOffset.Parse(r.GetString(0),System.Globalization.CultureInfo.InvariantCulture); var seconds=r.GetDouble(1); total+=seconds; fg+=r.GetDouble(2); if(start.UtcDateTime.Date==now.UtcDateTime.Date) day+=seconds; if(start.UtcDateTime>=weekStart) week+=seconds; if(start.Year==now.Year&&start.Month==now.Month) month+=seconds; if(r.GetInt32(3)==0) interrupted++; }
  return $"Application-open time: {TimeSpan.FromSeconds(total):g}\nEstimated foreground time: {TimeSpan.FromSeconds(fg):g}\nUTC day / week / month: {TimeSpan.FromSeconds(day):g} / {TimeSpan.FromSeconds(week):g} / {TimeSpan.FromSeconds(month):g}\nSessions without clean close (includes current): {interrupted}\nPeriods are attributed to session start in UTC. Foreground estimates do not measure gameplay or individual input.";
 }
}
