using System.Globalization;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Atlas.Service;

/// <summary>
/// Turns a camera's head, in the words most makes share (ONVIF). It signs in with the camera's own account: the password
/// is only ever sent as a fingerprint of itself, and only to the address the owner typed.
/// </summary>
public sealed class Onvif(HttpClient http, string host, string user, string password, int[]? ports = null)
{
    static readonly XNamespace Env = "http://www.w3.org/2003/05/soap-envelope", Tds = "http://www.onvif.org/ver10/device/wsdl", Trt = "http://www.onvif.org/ver10/media/wsdl", Ptz = "http://www.onvif.org/ver20/ptz/wsdl", Tt = "http://www.onvif.org/ver10/schema";
    static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd", Wsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
    const string Digest = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordDigest";

    Uri? _ptz; string _profile = ""; TimeSpan _ahead;

    /// <returns>What went wrong, or null once the head has turned and stopped.</returns>
    public async Task<string?> Turn(double x, double y, TimeSpan howLong, CancellationToken c)
    {
        try
        {
            if (_ptz == null && await Find(c) is { } wrong) return wrong;
            var speed = new XElement(Ptz + "Velocity", new XElement(Tt + "PanTilt", new XAttribute("x", N(x)), new XAttribute("y", N(y))));
            if (await Call(_ptz!, new(Ptz + "ContinuousMove", new XElement(Ptz + "ProfileToken", _profile), speed), c) != null)
            {
                try { await Task.Delay(howLong, c); }
                // Even when the owner says stop, the camera must not go on turning.
                finally { await Call(_ptz!, new(Ptz + "Stop", new XElement(Ptz + "ProfileToken", _profile), new XElement(Ptz + "PanTilt", true)), CancellationToken.None); }
                return null;
            }
            // Some heads only take a step of a given length.
            var step = howLong.TotalSeconds / 4;
            var by = new XElement(Ptz + "Translation", new XElement(Tt + "PanTilt", new XAttribute("x", N(Math.Sign(x) * step)), new XAttribute("y", N(Math.Sign(y) * step))));
            return await Call(_ptz!, new(Ptz + "RelativeMove", new XElement(Ptz + "ProfileToken", _profile), by), c) != null ? null : "Kamera dönme isteğini kabul etmedi. Bu yönde sona gelmiş olabilir.";
        }
        catch (UnauthorizedAccessException) { _ptz = null; return "Kamera, döndürme için kullanıcı adı ve şifreyi kabul etmedi."; }
        catch (Exception e) when (e is HttpRequestException or SocketException or TaskCanceledException && !c.IsCancellationRequested) { _ptz = null; return "Kameraya döndürme için ulaşamadım."; }
    }
    static string N(double d) => Math.Clamp(d, -1, 1).ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>Where the camera takes these requests and which of its pictures they are about.</summary>
    async Task<string?> Find(CancellationToken c)
    {
        Uri? device = null; XElement? time = null;
        foreach (var port in ports ?? [2020, 80, 8000, 8899])
        {
            var at = new UriBuilder("http", host, port, "/onvif/device_service").Uri;
            using var quick = CancellationTokenSource.CreateLinkedTokenSource(c); quick.CancelAfter(TimeSpan.FromSeconds(3));
            try { time = await Call(at, new(Tds + "GetSystemDateAndTime"), quick.Token, signed: false); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or UnauthorizedAccessException or System.Xml.XmlException && !c.IsCancellationRequested) { continue; }
            if (time != null) { device = at; break; }
        }
        if (device == null) return "Bu kamerada döndürme hizmetine (ONVIF) ulaşamadım.";
        // A camera refuses a sign-in stamped with an hour that isn't its own.
        if (time!.Descendants(Tt + "UTCDateTime").FirstOrDefault() is { } utc)
        {
            int Of(string name) => int.TryParse(utc.Descendants(Tt + name).FirstOrDefault()?.Value, out var v) ? v : 0;
            try { _ahead = new DateTimeOffset(Of("Year"), Of("Month"), Of("Day"), Of("Hour"), Of("Minute"), Of("Second"), TimeSpan.Zero) - DateTimeOffset.UtcNow; } catch (ArgumentOutOfRangeException) { }
        }
        var able = await Call(device, new(Tds + "GetCapabilities", new XElement(Tds + "Category", "All")), c);
        Uri? Service(string name) => able?.Descendants(Tt + name).FirstOrDefault()?.Element(Tt + "XAddr")?.Value is { } x && Uri.TryCreate(x, UriKind.Absolute, out var u)
            // Whatever address the camera gives, only the one the owner typed is spoken to.
            ? new UriBuilder("http", host, u.Port, u.AbsolutePath).Uri : null;
        var media = Service("Media"); var ptz = Service("PTZ");
        if (media == null || ptz == null) return "Bu kamera döndürmeyi desteklemiyor.";
        var profiles = (await Call(media, new(Trt + "GetProfiles"), c))?.Descendants(Trt + "Profiles").ToList() ?? [];
        var one = profiles.FirstOrDefault(p => p.Element(Tt + "PTZConfiguration") != null) ?? profiles.FirstOrDefault();
        if (one?.Attribute("token")?.Value is not { } token) return "Bu kamera döndürmeyi desteklemiyor.";
        _profile = token; _ptz = ptz; return null;
    }

    /// <returns>The answer's body, or null when the camera said no.</returns>
    async Task<XElement?> Call(Uri at, XElement body, CancellationToken c, bool signed = true)
    {
        var envelope = new XElement(Env + "Envelope", signed ? new XElement(Env + "Header", Sign()) : null, new XElement(Env + "Body", body));
        using var said = new StringContent(envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "application/soap+xml");
        using var reply = await http.PostAsync(at, said, c);
        var text = await reply.Content.ReadAsStringAsync(c);
        if (reply.StatusCode == System.Net.HttpStatusCode.Unauthorized || !reply.IsSuccessStatusCode && text.Contains("NotAuthorized", StringComparison.Ordinal)) throw new UnauthorizedAccessException();
        if (!reply.IsSuccessStatusCode) return null;
        var answer = XElement.Parse(text).Element(Env + "Body");
        return answer == null || answer.Element(Env + "Fault") != null ? null : answer;
    }

    XElement Sign()
    {
        var nonce = RandomNumberGenerator.GetBytes(16); var made = (DateTimeOffset.UtcNow + _ahead).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        var print = Convert.ToBase64String(SHA1.HashData([.. nonce, .. Encoding.UTF8.GetBytes(made), .. Encoding.UTF8.GetBytes(password)]));
        return new(Wsse + "Security", new XElement(Wsse + "UsernameToken",
            new XElement(Wsse + "Username", user), new XElement(Wsse + "Password", new XAttribute("Type", Digest), print),
            new XElement(Wsse + "Nonce", Convert.ToBase64String(nonce)), new XElement(Wsu + "Created", made)));
    }
}
