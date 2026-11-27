namespace MonsterGalaxy.Core;
public enum PerformanceMode { Balanced, Performance, PowerSaving }
public sealed record AppSettings
{
    public int Version { get; init; } = 1;
    public double Width { get; init; } = 1280;
    public double Height { get; init; } = 820;
    public double? Left { get; init; }
    public double? Top { get; init; }
    public bool Maximized { get; init; }
    public bool ConfirmClose { get; init; } = true;
    public bool PlaytimeEnabled { get; init; } = true;
    public bool Mute { get; init; }
    public bool ShortcutsEnabled { get; init; } = true;
    public double Zoom { get; init; } = 1;
    public PerformanceMode Mode { get; init; }
    public string ScreenshotDirectory { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Monster Galaxy Desktop");
    public int BackupIntervalDays { get; init; } = 7;
    public int BackupRetention { get; init; } = 10;
    public AppSettings Validate() => this with {
        Version = 1, Width = double.IsFinite(Width) ? Math.Clamp(Width, 900, 7680) : 1280,
        Height = double.IsFinite(Height) ? Math.Clamp(Height, 600, 4320) : 820,
        Left = Left is double l && double.IsFinite(l) ? l : null,
        Top = Top is double t && double.IsFinite(t) ? t : null,
        Zoom = double.IsFinite(Zoom) ? Math.Clamp(Zoom, .5, 2) : 1,
        Mode = Enum.IsDefined(Mode) ? Mode : PerformanceMode.Balanced,
        BackupIntervalDays = Math.Clamp(BackupIntervalDays, 0, 365), BackupRetention = Math.Clamp(BackupRetention, 1, 100),
        ScreenshotDirectory = Path.IsPathFullyQualified(ScreenshotDirectory ?? "") ? ScreenshotDirectory! : new AppSettings().ScreenshotDirectory
    };
}
