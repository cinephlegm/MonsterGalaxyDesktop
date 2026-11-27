using MonsterGalaxy.Core;
using Xunit;
namespace MonsterGalaxy.Core.Tests;
public class SettingsTests
{
 [Fact] public void RepairsInvalidValues() { var s = new AppSettings { Width = double.NaN, Height = -1, Zoom = 99, Mode = (PerformanceMode)99 }.Validate(); Assert.Equal(1280, s.Width); Assert.Equal(600, s.Height); Assert.Equal(2, s.Zoom); Assert.Equal(PerformanceMode.Balanced, s.Mode); }
}
