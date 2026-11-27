namespace MonsterGalaxy.Core;
public sealed record MogaEntry
{
 public Guid Id { get; init; } = Guid.NewGuid();
 public string Name { get; init; } = "";
 public bool Owned { get; init; }
 public bool Wishlist { get; init; }
 public bool Favourite { get; init; }
 public int Level { get; init; }
 public int TargetLevel { get; init; } = 80;
 public string Ascension { get; init; } = "";
 public string TargetAscension { get; init; } = "";
 public string Zodiac { get; init; } = "";
 public string Rarity { get; init; } = "";
 public string Class { get; init; } = "";
 public string Region { get; init; } = "";
 public string Season { get; init; } = "";
 public string Groups { get; init; } = "";
 public string EvolutionPlan { get; init; } = "";
 public string Notes { get; init; } = "";
 public string Source { get; init; } = "Manual user entry";
 public void Validate()
 {
  if(Id==Guid.Empty || string.IsNullOrWhiteSpace(Name) || Name.Length>120 || Level is <0 or >80 || TargetLevel is <0 or >80) throw new InvalidDataException("A name (1–120 characters) and levels from 0 to 80 are required.");
  foreach(var s in new[]{Ascension,TargetAscension,Zodiac,Rarity,Class,Region,Season,Groups,EvolutionPlan,Notes,Source}) if(s is null || s.Length>8000) throw new InvalidDataException("Entry text exceeds limits.");
 }
}
public sealed record PersonalGoal(Guid Id,string Title,string Cadence,bool Completed,DateTimeOffset UpdatedUtc)
{
 public void Validate() { if(Id==Guid.Empty || string.IsNullOrWhiteSpace(Title) || Title.Length>500 || Cadence is not ("Daily" or "Weekly" or "Milestone")) throw new InvalidDataException("Invalid personal goal."); }
 public bool IsCurrent(DateTimeOffset now) => Completed && (Cadence=="Milestone" || (Cadence=="Daily" ? UpdatedUtc.UtcDateTime.Date==now.UtcDateTime.Date : Week(UpdatedUtc)==Week(now)));
 private static DateTime Week(DateTimeOffset d) => d.UtcDateTime.Date.AddDays(-(((int)d.DayOfWeek+6)%7));
}
public sealed record CollectionArchive(int Version,List<MogaEntry> Entries,List<PersonalGoal> Goals);
public sealed record CollectionProgress(int Total,int Owned,int Missing,int Level80,int Cosmos,int Wanted,int WantedOwned,int EvolutionGoals)
{
 public double Percent=>Total==0?0:100d*Owned/Total;
 public static CollectionProgress Calculate(IEnumerable<MogaEntry> entries)
 {
  var a=entries.ToArray(); return new(a.Length,a.Count(x=>x.Owned),a.Count(x=>!x.Owned),a.Count(x=>x.Owned&&x.Level>=80),a.Count(x=>x.Owned&&x.Ascension.Equals("Cosmos",StringComparison.OrdinalIgnoreCase)),a.Count(x=>x.Wishlist),a.Count(x=>x.Wishlist&&x.Owned),a.Count(x=>!string.IsNullOrWhiteSpace(x.EvolutionPlan)));
 }
}
public static class CsvValue
{
 public static string Escape(string? value) { var s=value??""; if(s.TrimStart().StartsWith('=') || s.TrimStart().StartsWith('+') || s.TrimStart().StartsWith('-') || s.TrimStart().StartsWith('@') || s.StartsWith('\t') || s.StartsWith('\r')) s="'"+s; return "\""+s.Replace("\"","\"\"")+"\""; }
}
