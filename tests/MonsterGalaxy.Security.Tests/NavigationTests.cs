using MonsterGalaxy.Core;
using Xunit;
namespace MonsterGalaxy.Security.Tests;
public class NavigationTests
{
    [Theory]
    [InlineData("https://monstergalaxy.cc/", NavigationDecision.Game)]
    [InlineData("https://MONSTERGALAXY.cc/wiki", NavigationDecision.Game)]
    [InlineData("https://monstergalaxy.cc.evil.example/", NavigationDecision.External)]
    [InlineData("https://evilmonstergalaxy.cc/", NavigationDecision.External)]
    [InlineData("https://monstergalaxy.cc@evil.example", NavigationDecision.Block)]
    [InlineData("http://monstergalaxy.cc", NavigationDecision.Block)]
    [InlineData("file:///C:/Windows", NavigationDecision.Block)]
    [InlineData("javascript:alert(1)", NavigationDecision.Block)]
    [InlineData("https://monstergalaxy.cc:444/", NavigationDecision.Block)]
    [InlineData("https://monstergalaxy.cc\\@evil.example", NavigationDecision.Block)]
    public void ValidatesOrigins(string url, NavigationDecision expected) => Assert.Equal(expected, NavigationPolicy.Decide(url));
}
