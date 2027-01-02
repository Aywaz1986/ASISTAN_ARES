using System.Net;
using System.Text.RegularExpressions;
using Atlas.Core.Mind;

namespace Atlas.Core;

/// <summary>A camera on the home network. Its user name and password are kept apart, encrypted.</summary>
public sealed record Camera(string Name, string Address);

/// <summary>What may be typed as a camera's address, and which camera a sentence means.</summary>
public static partial class Cameras
{
    [GeneratedRegex(@"^[\w.\-]+$")] private static partial Regex Host();

    /// <summary>
    /// The stream to open, or why not. An address alone means a Tapo camera; any other make gives its whole rtsp:// line.
    /// A name or password written into the line is taken out of it, and only an address in the home is accepted.
    /// </summary>
    public static (string? Url, string? User, string? Password, string? Wrong) Stream(string typed)
    {
        var t = (typed ?? "").Trim();
        if (t.Length == 0) return (null, null, null, "Kameranın IP adresini ya da rtsp:// ile başlayan yayın adresini yazın.");
        if (!t.Contains("://", StringComparison.Ordinal))
        {
            if (!Host().IsMatch(t)) return (null, null, null, "Bu bir IP adresi gibi görünmüyor. Örnek: 192.168.1.25");
            t = $"rtsp://{t}:554/stream1";
        }
        var at = t.IndexOf("://", StringComparison.Ordinal); var scheme = t[..at].ToLowerInvariant(); var rest = t[(at + 3)..];
        if (scheme is not ("rtsp" or "rtsps") || t.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return (null, null, null, "Yalnız rtsp:// ile başlayan kamera yayını açabilirim.");
        // A password may itself hold “@” or “/”, so the last “@” ends it.
        string? user = null, password = null; var end = rest.LastIndexOf('@');
        if (end >= 0)
        {
            var who = rest[..end]; rest = rest[(end + 1)..]; var colon = who.IndexOf(':');
            user = Uri.UnescapeDataString(colon < 0 ? who : who[..colon]); password = colon < 0 ? null : Uri.UnescapeDataString(who[(colon + 1)..]);
        }
        var url = $"{scheme}://{rest}";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Host.Length == 0) return (null, null, null, "Yayın adresini okuyamadım.");
        return AtHome(u.Host) ? (url, user, password, null) : (null, null, null, "Bu adres ev ağında değil. Yalnız evdeki kameraları açarım.");
    }

    static bool AtHome(string host)
    {
        if (IPAddress.TryParse(host.Trim('[', ']'), out var ip))
        {
            var b = ip.GetAddressBytes();
            if (b.Length == 16) return ip.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC || IPAddress.IsLoopback(ip);
            return b[0] is 10 or 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 169 && b[1] == 254;
        }
        // A name only the home router knows. A bare number is another way to write an address on the internet.
        return host.Any(char.IsLetter) && !host.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && (!host.Contains('.') || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase));
    }

    static string[] Words(string s) => [.. When.Fold(s).Split([' ', '\'', '’', '-', '_'], StringSplitOptions.RemoveEmptyEntries).Where(w => !w.StartsWith("kamera", StringComparison.Ordinal))];

    /// <summary>
    /// The camera a sentence means: “kızımın” finds the one named “Kızım”. With only one camera there is nothing to
    /// choose; with several and no clear one, null.
    /// </summary>
    public static Camera? Pick(IReadOnlyList<Camera> all, string? said)
    {
        if (all.Count == 1) return all[0];
        var words = Words(said ?? "");
        if (words.Length == 0) return null;
        // Turkish adds endings, so the shorter word has only to begin the longer one.
        static bool Same(string a, string b) => a == b || Math.Min(a.Length, b.Length) >= 3 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal));
        var fit = all.Where(c => Words(c.Name) is { Length: > 0 } n && words.All(w => n.Any(x => Same(w, x)))).ToList();
        return fit.Count == 1 ? fit[0] : null;
    }
}
