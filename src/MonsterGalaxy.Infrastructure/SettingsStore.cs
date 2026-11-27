using System.Text.Json;
using MonsterGalaxy.Core;
namespace MonsterGalaxy.Infrastructure;
public sealed class SettingsStore(AppPaths paths)
{
 public bool Recovered { get; private set; }
 public async Task<AppSettings> LoadAsync(CancellationToken ct = default)
 {
  if (!File.Exists(paths.Settings)) return new();
  try { await using var s = File.OpenRead(paths.Settings); var value = await JsonSerializer.DeserializeAsync<AppSettings>(s, cancellationToken: ct); if (value is null || value.Version > 1 || value.Version < 0) throw new JsonException(); return value.Validate(); }
  catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { Recovered = true; return new(); }
 }
 public async Task SaveAsync(AppSettings settings, CancellationToken ct = default)
 {
  var tmp = paths.Settings + ".tmp";
  await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(settings.Validate(),new JsonSerializerOptions{WriteIndented=true}), ct);
  File.Move(tmp, paths.Settings, true);
 }
}
