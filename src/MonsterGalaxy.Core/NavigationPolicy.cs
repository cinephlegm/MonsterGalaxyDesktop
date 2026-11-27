namespace MonsterGalaxy.Core;
public enum NavigationDecision { Game, External, Block }
public static class NavigationPolicy
{
    public const string GameUrl = "https://monstergalaxy.cc/";
    public static NavigationDecision Decide(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) || uri.Port != 443 || uri.HostNameType != UriHostNameType.Dns ||
            value!.Any(char.IsControl) || value.Contains('\\')) return NavigationDecision.Block;
        return uri.IdnHost.Equals("monstergalaxy.cc", StringComparison.OrdinalIgnoreCase)
            ? NavigationDecision.Game : NavigationDecision.External;
    }
}
