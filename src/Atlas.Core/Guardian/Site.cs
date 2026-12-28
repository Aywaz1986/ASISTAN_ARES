namespace Atlas.Core.Guardian;

/// <summary>The site an address belongs to. Exact host names: permission for one never covers another.</summary>
public static class Site
{
    public const string Scope = "site:";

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
