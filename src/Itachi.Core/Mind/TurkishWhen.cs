using System.Text.RegularExpressions;

namespace Itachi.Core.Mind;

/// <summary>
/// Turkish dates and times: "yarın saat 15'te", "haftaya salı", "3 ocak", "akşam 8", "beşe çeyrek kala", "yarım saat sonra".
/// Matching runs on a copy without Turkish letters, so "yarin aksam" reads like "yarın akşam". The copy has the same length
/// as the text, so what is cut from one is cut from the other and the rest of the sentence stays as it was written.
/// </summary>
public static partial class When
{
    const string Units = "bir|iki|uc|dor[td]|bes|alti|yedi|sekiz|dokuz";
    const string Count = $@"(?:\d{{1,3}}|(?:on|yirmi|otuz|kirk|elli)(?: (?:{Units}))?|{Units})";
    const string Hour = $@"(?:\d{{1,2}}|(?:on|yirmi)(?: (?:{Units}))?|{Units})";
    const string Tail = @"(?: (?:kadar|gibi|civarinda|civari|sularinda|icin))?";
    const string Locative = "(?:'?(?:te|ta|de|da))";
    const string Ending = "(?:'?(?:te|ta|de|da|ye|ya|yi|yu|e|a|i|u))";

    static readonly string[] TurkishMonths = ["ocak", "subat", "mart", "nisan", "mayis", "haziran", "temmuz", "agustos", "eylul", "ekim", "kasim", "aralik"];

    internal static string Fold(string s) => string.Create(s.Length, s, static (to, from) =>
    {
        for (var i = 0; i < from.Length; i++)
            to[i] = from[i] switch { 'İ' or 'I' or 'ı' => 'i', 'Ş' or 'ş' => 's', 'Ç' or 'ç' => 'c', 'Ğ' or 'ğ' => 'g', 'Ü' or 'ü' => 'u', 'Ö' or 'ö' => 'o', 'â' or 'Â' => 'a', '’' => '\'', var c => char.ToLowerInvariant(c) };
    });

    static int Value(string s)
    {
        if (int.TryParse(s, out var n)) return n;
        var sum = 0;
        foreach (var w in s.Split(' '))
            sum += w switch { "bir" => 1, "iki" => 2, "uc" => 3, "dort" or "dord" => 4, "bes" => 5, "alti" => 6, "yedi" => 7, "sekiz" => 8, "dokuz" => 9, "on" => 10, "yirmi" => 20, "otuz" => 30, "kirk" => 40, "elli" => 50, _ => 0 };
        return sum;
    }

    static void Turkish(ref string text, DateTimeOffset now, ref DateTime? day, ref TimeOnly? time, ref DateTimeOffset? exact)
    {
        var rest = text.Normalize(); var folded = Fold(rest);
        var today = now.LocalDateTime.Date; DateTime? on = null; var cut = false;

        Match Find(string pattern) => Regex.Match(folded, $@"(?<![\w'.:/]){pattern}(?!\w)", RegexOptions.CultureInvariant);
        void Cut(Capture m)
        {
            var blank = new string(' ', m.Length); cut = true;
            rest = rest.Remove(m.Index, m.Length).Insert(m.Index, blank); folded = folded.Remove(m.Index, m.Length).Insert(m.Index, blank);
        }

        // "2 saat sonra", "yarım saat sonra", "3 gün içinde"
        if (Find($@"(?:(?<n>{Count})(?<half> bucuk)?|(?<part>yarim|ceyrek)) (?<u>dakika|dk|saat|gun|hafta|ay)(?: (?<n2>{Count}) (?:dakika|dk))? (?:sonraya|sonra|icinde|icerisinde)") is { Success: true } r)
        {
            var n = r.Groups["part"].Value switch { "yarim" => .5, "ceyrek" => .25, _ => Value(r.Groups["n"].Value) + (r.Groups["half"].Success ? .5 : 0) };
            var extra = r.Groups["n2"].Success ? Value(r.Groups["n2"].Value) : 0;
            switch (r.Groups["u"].Value)
            {
                case "dakika" or "dk": exact = now.AddMinutes(n); break;
                case "saat": exact = now.AddHours(n).AddMinutes(extra); break;
                case "gun": on = today.AddDays((int)n); break;
                case "hafta": on = today.AddDays((int)(7 * n)); break;
                default: on = today.AddMonths((int)n); break;
            }
            Cut(r);
        }

        // "3 ocak", "25 aralık 2027'de", "25.12.2026"
        if (on == null && exact == null)
        {
            var d = Find($@"(?<d>\d{{1,2}}) (?<m>{string.Join('|', TurkishMonths)})(?:'?[a-z]{{1,4}})?(?: (?<y>20\d\d)(?:'[a-z]{{1,4}})?)?{Tail}");
            if (!d.Success) d = Find($@"(?<d>\d{{1,2}})[./](?<m>\d{{1,2}})[./](?<y>20\d\d)(?:'[a-z]{{1,4}})?{Tail}");
            if (d.Success)
            {
                var dd = int.Parse(d.Groups["d"].Value); var named = Array.IndexOf(TurkishMonths, d.Groups["m"].Value) + 1; var mm = named > 0 ? named : int.Parse(d.Groups["m"].Value);
                var yy = d.Groups["y"].Success ? int.Parse(d.Groups["y"].Value) : now.LocalDateTime.Year;
                if (mm is >= 1 and <= 12 && dd >= 1 && dd <= DateTime.DaysInMonth(yy, mm))
                {
                    on = new DateTime(yy, mm, dd);
                    if (!d.Groups["y"].Success && on < today.AddDays(-30)) on = on.Value.AddYears(1);
                    Cut(d);
                }
            }
        }

        if (on == null && exact == null)
        {
            var w = Find($@"(?<pre>(?:haftaya|gelecek hafta|onumuzdeki hafta|gelecek|onumuzdeki|bu) )?(?<w>pazartesi|cumartesi|carsamba|persembe|sali|cuma|pazar)(?<post> gunu(?:ne|nde)?)?(?<end>'?(?:ya|ye|a|e|da|de))?{Tail}");
            // "pazar" is also a market: it is Sunday only when the words around it say so.
            if (w.Success && w.Groups["w"].Value == "pazar" && !w.Groups["pre"].Success && !w.Groups["post"].Success
                && !Regex.IsMatch(folded[(w.Index + w.Groups["w"].Length)..], @"^(?:(?:'?a)? kadar| (?:sabah|ogle|aksam|gece|saat)\w*)(?!\w)")) w = Match.Empty;
            if (w.Success)
            {
                var dow = w.Groups["w"].Value switch { "pazartesi" => DayOfWeek.Monday, "sali" => DayOfWeek.Tuesday, "carsamba" => DayOfWeek.Wednesday, "persembe" => DayOfWeek.Thursday, "cuma" => DayOfWeek.Friday, "cumartesi" => DayOfWeek.Saturday, _ => DayOfWeek.Sunday };
                var pre = w.Groups["pre"].Value.Trim(); var add = ((int)dow - (int)today.DayOfWeek + 7) % 7;
                if (pre.EndsWith("hafta") || pre == "haftaya") // that day of next week, the week starting on Monday
                    on = today.AddDays(7 - ((int)today.DayOfWeek + 6) % 7 + ((int)dow + 6) % 7);
                else on = today.AddDays(add == 0 && pre != "bu" ? 7 : add);
                Cut(w);
            }
            else if (Find($@"(?:bu )?hafta ?sonu(?:na|nda)?{Tail}") is { Success: true } end)
            { on = today.AddDays(today.DayOfWeek == DayOfWeek.Sunday ? 0 : (6 - (int)today.DayOfWeek)); Cut(end); }
            else if (Find($@"(?:bu )?ay ?sonu(?:na|nda)?{Tail}") is { Success: true } month)
            { on = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month)); Cut(month); }
            else if (Find($@"(?:haftaya|gelecek hafta|onumuzdeki hafta){Tail}") is { Success: true } week) { on = today.AddDays(7); Cut(week); }
            else if (Find($@"(?:yarindan sonraki gun|yarindan sonra|obur gun)(?:e|ku)?{Tail}") is { Success: true } after) { on = today.AddDays(2); Cut(after); }
            else if (Find($@"yarin(?:a|ki)?{Tail}") is { Success: true } next) { on = today.AddDays(1); Cut(next); }
            else if (Find($@"(?:bugun(?:e|ku)?{Tail}|bu(?= (?:sabah|ogle|aksam|gece)))") is { Success: true } now_) { on = today; Cut(now_); }
        }

        int? hour = null; var minute = 0; var literal = false; // literal: written as a 24-hour time, "05:00" or "17"
        void Take(Match m, int h, int min)
        {
            if (h > 23 || min is < 0 or > 59) return;
            hour = h; minute = min; literal = m.Groups["h"].Value.StartsWith('0') || h > 12; Cut(m);
        }
        static int Minutes(Match m) => (m.Groups["mm"].Success ? int.Parse(m.Groups["mm"].Value) : 0) + (m.Groups["b"].Success ? 30 : 0);

        if (time == null && exact == null)
        {
            // "üçü çeyrek geçe", "beşe on kala"
            if (Find($@"(?:saat )?(?<h>{Hour})'?y?[iu] (?<m>ceyrek|{Count}) (?:gece|geciyor){Tail}") is { Success: true } past)
                Take(past, Value(past.Groups["h"].Value), past.Groups["m"].Value == "ceyrek" ? 15 : Value(past.Groups["m"].Value));
            else if (Find($@"(?:saat )?(?<h>{Hour})'?y?[ea] (?<m>ceyrek|{Count}) (?:kala|var){Tail}") is { Success: true } to)
            {
                var h = Value(to.Groups["h"].Value); var m = to.Groups["m"].Value == "ceyrek" ? 15 : Value(to.Groups["m"].Value);
                if (h is >= 1 and <= 23 && m is >= 1 and <= 59) Take(to, h - 1, 60 - m);
            }
            else if (Find($@"saat (?<h>{Hour})(?:[:.](?<mm>\d\d))?(?<b> bucuk)?{Ending}?{Tail}") is { Success: true } said)
                Take(said, Value(said.Groups["h"].Value), Minutes(said));
        }

        // The part of the day, with the hour right after it: "akşam 8", "sabah dokuzda", "öğleden sonra 3 buçukta".
        var part = Find($@"(?<p>sabaha karsi|sabahleyin|sabah|ogleden once|ogleden sonra|oglen|ogleyin|ogle|ikindi|aksamustu|aksamleyin|aksam|geceleyin|gece)(?:ye|ya|de|da|e|a|i)?(?! (?:gazetesi|haberleri))" +
                        $@"(?: (?:saat )?(?<h>(?!bir(?![\w'])){Hour})(?:[:.](?<mm>\d\d))?(?<b> bucuk)?{Ending}?(?! (?:adet|tane|kisi|video|dakika|dk|saat)(?!\w)))?{Tail}");
        var period = part.Success ? part.Groups["p"].Value : null;
        if (part.Success)
        {
            var h = part.Groups["h"];
            // "akşam yemeği" keeps its words; it still says when.
            var named = Regex.IsMatch(folded[(part.Index + part.Length)..], @"^ (?:yemegi|namazi|kahvaltisi|toplantisi|vardiyasi)");
            if (h.Success && time == null && hour == null && exact == null && Value(h.Value) <= 23 && Minutes(part) <= 59)
            { hour = Value(h.Value); minute = Minutes(part); literal = h.Value.StartsWith('0') || hour > 12; }
            if (!named) Cut(part);
        }

        // Without "saat", only what cannot be read otherwise: "3 buçukta", and next to a day word "15:30" or "5'te".
        if (time == null && hour == null && exact == null)
        {
            if (Find($@"(?<h>{Hour})(?<b> bucuk){Locative}{Tail}") is { Success: true } half) Take(half, Value(half.Groups["h"].Value), 30);
            else if ((on != null || period != null) && Find($@"(?<h>\d{{1,2}})(?:[:.](?<mm>\d\d){Locative}?|{Locative}){Tail}") is { Success: true } short_) Take(short_, int.Parse(short_.Groups["h"].Value), Minutes(short_));
            else if ((on != null || period != null) && Find($@"(?<h>(?!bir|on(?:da)?(?!\w)){Hour})(?:te|ta|de|da){Tail}") is { Success: true } word) Take(word, Value(word.Groups["h"].Value), 0);
        }

        if (hour is { } at)
        {
            switch (period)
            {
                case "ogle" or "oglen" or "ogleyin": if (at <= 5) at += 12; break;
                case "ogleden sonra" or "ikindi" or "aksamustu" or "aksam" or "aksamleyin": if (at < 12) at += 12; break;
                case "gece" or "geceleyin":
                    if (at == 12) { at = 0; if (on != null) on = on.Value.AddDays(1); }
                    else if (at is >= 6 and < 12) at += 12;
                    else if (at < 6 && on == today) on = today.AddDays(1);
                    break;
                case null when !literal:
                    if (at is >= 1 and <= 6) at += 12; // "saat 5'te" is the afternoon
                    else if (at is >= 7 and < 12 && (on ?? day ?? today) == today && today.AddHours(at).AddMinutes(minute) <= now.LocalDateTime) at += 12;
                    break;
            }
            time = new TimeOnly(at, minute);
        }
        else if (time == null && exact == null && period != null)
            time = new TimeOnly(period switch { "sabaha karsi" => 5, "ogleden once" => 10, "ogle" or "oglen" or "ogleyin" => 12, "ogleden sonra" => 15, "ikindi" => 16, "aksamustu" => 17, "aksam" or "aksamleyin" => 19, "gece" or "geceleyin" => 22, _ => 9 }, 0);

        day ??= on;
        if (cut) text = rest;
    }
}
