using System.Text.RegularExpressions;

namespace Atlas.Voice;

/// <summary>What the recogniser on this PC writes down when somebody calls "Hey Atlas" in Turkish, quietly or from across the room.</summary>
public static class WakeWords
{
    // The last letters are often lost ("Hey atla", "Hey atlar", "Hey Adla", "Hey aplas"), so after "hey" those count too.
    // Without "hey" they don't: "atla" and "atlar" are everyday words.
    static readonly Regex Near = new(@"^\W*(?:hey|hay|hei|heye|ey)[\s,.!]+(?:h?a[td]+la(?:s+|r|ş|z)?|a[pb]las+)(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool Called(string heard) => Conversation.Called(heard) || Near.IsMatch(heard);

    /// <summary>The same words with a near spelling of the name put right.</summary>
    public static string Plain(string heard) => Near.Replace(heard, "Atlas");

    /// <summary>What was asked in the same breath as the name; empty when only the name was said.</summary>
    public static string After(string heard)
    {
        var name = Regex.Match(Plain(heard), @"(?<!\w)(?:h?[ae][td]+ ?las+|atla[zş])(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return name.Success ? Plain(heard)[(name.Index + name.Length)..].Trim(' ', ',', '.', '!', '?') : "";
    }
}
