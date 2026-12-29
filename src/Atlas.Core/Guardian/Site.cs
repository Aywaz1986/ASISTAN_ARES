namespace Atlas.Core.Guardian;

/// <summary>The site an address belongs to. Exact host names: permission for one never covers another.</summary>
public static class Site
{
    public const string Scope = "site:";

    static readonly HashSet<string> Known = ["youtube.com", "music.youtube.com", "google.com", "google.com.tr", "mail.google.com", "drive.google.com", "calendar.google.com", "outlook.live.com", "github.com", "tr.wikipedia.org", "en.wikipedia.org"];

    /// <summary>
    /// The bare front page of a well-known site: no path, search or anything else that could carry words out,
    /// so opening it shares nothing even after something private has been read.
    /// </summary>
    public static bool FrontPage(string? address) => Uri.TryCreate(address?.Trim(), UriKind.Absolute, out var u) && u.Scheme == "https" && u.IsDefaultPort
        && u.UserInfo.Length == 0 && u.PathAndQuery == "/" && u.Fragment.Length == 0 && Of(address) is { } host && Known.Contains(host);

    /// <summary>The host of a web address, without a leading "www.", or null when it isn't one.</summary>
    public static string? Of(string? address)
    {
        var s = address?.Trim();
        if (string.IsNullOrEmpty(s) || s.Any(char.IsWhiteSpace)) return null;
        if (!s.Contains("://")) s = "https://" + s; // browsers leave the scheme out
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) return null;
        var host = u.IdnHost.ToLowerInvariant().TrimEnd('.');
        if (host.StartsWith("www.")) host = host[4..];
        return host == "localhost" || host.Contains('.') ? host : null;
    }
}
