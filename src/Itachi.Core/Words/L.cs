using System.Globalization;

namespace Itachi.Core;

/// <summary>The words on screen. Turkish comes first and English second; the English sentence is the key, so a sentence with no translation is still readable.</summary>
public static partial class L
{
    /// <summary>"tr" or "en".</summary>
    public static string Language { get; private set; } = "tr";
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Language == "en" ? "en-US" : "tr-TR");
    public static void Use(string? language) => Language = language == "en" ? "en" : "tr";
    public static string T(string english) => Language == "tr" && Turkish.TryGetValue(english, out var t) ? t : english;
    public static string F(string english, params object?[] values) => string.Format(Culture, T(english), values);
}
