namespace MonsterGalaxy.Infrastructure;
public sealed class AppPaths
{
 public string Root { get; }
 public string Profile => Path.Combine(Root, "BrowserProfile");
 public string Database => Path.Combine(Root, "Database", "collection.db");
 public string Settings => Path.Combine(Root, "Settings", "settings.json");
 public string Backups => Path.Combine(Root, "Backups");
 public string Reports => Path.Combine(Root, "Reports");
 public AppPaths(string? root = null) { Root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonsterGalaxyDesktop"); foreach (var d in new[]{"BrowserProfile","Database","Settings","Logs","Cache","Backups","Reports"}) Directory.CreateDirectory(Path.Combine(Root,d)); }
}
