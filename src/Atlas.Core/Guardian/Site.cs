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
    /// <summary>
    /// A Google or YouTube search for words the owner said, as they said them and in that order. It carries nothing
    /// out that they did not just ask to have searched.
    /// </summary>
    public static bool OwnSearch(string url, string words)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || u.UserInfo.Length > 0 || u.Fragment.Length > 0) return false;
        var host = u.Host.StartsWith("www.") ? u.Host[4..] : u.Host;
        var key = (host, u.AbsolutePath) switch { ("google.com" or "google.com.tr", "/search") => "q", ("youtube.com", "/results") => "search_query", _ => null };
        if (key == null) return false;
        string? query = null;
        foreach (var part in u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var two = part.Split('=', 2); if (two.Length != 2) return false;
            if (two[0] == key && query == null) query = Uri.UnescapeDataString(two[1].Replace('+', ' '));
            else if (!(two[0] is "udm" or "tbm" && two[1] is "2" or "isch")) return false;
        }
        // Letters and digits only, lower case, Turkish letters as their plain forms: speech and address spell them differently.
        static string Squash(string t) => new([.. t.Replace('İ', 'i').ToLowerInvariant().Select(c => c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => c }).Where(char.IsLetterOrDigit)]);
        var q = Squash(query ?? ""); return q.Length >= 2 && Squash(words).Contains(q);
    }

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
