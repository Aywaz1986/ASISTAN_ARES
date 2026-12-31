using System.Globalization;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Core.Planning;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>"Maillerime bak, gönder, takvime ekle, taşı, sil." The same code serves typed words, the local commands and the models' tools.</summary>
public sealed partial class Assistant
{
    Gmail? TheMail => k.Connectors?.Get<Gmail>();
    GoogleCalendar? TheCalendar => k.Connectors?.Get<GoogleCalendar>();
    static string Name(string from) => Regex.Replace(from, @"\s*<[^>]*>", "").Trim(' ', '"') is { Length: > 0 } n ? n : from;
    static string Cropped(string s, int n) => s.Length <= n ? s : s[..n].TrimEnd() + "…";

    async Task<Reply> MailCommand(Intent i, string text, string g, CancellationToken c)
    {
        if (i.Name is "mail.send" or "mail.draft")
        {
            var send = i.Name == "mail.send";
            if (i["body"] is not { Length: > 0 } body) return new("What should it say? For example “ali@ornek.com adresine mail gönder, konu Toplantı, mesaj: Yarın görüşelim”.", null, g, Ok: false);
            if (Gmail.Addresses(i["to"] ?? "") is not { } to) return new("That address doesn't look right, so I didn't do anything.", null, g, Ok: false);
            return await MailSend(send, to, i["subject"] ?? "", body, null, text, g, Origin.Owner, false, c);
        }
        var m = TheMail; var missing = m == null ? "Needs you to sign in to Google." : m.Missing();
        if (missing != null) return new("Gmail isn't connected. " + missing, null, g, Ok: false);
        static string Term(string s) => "\"" + s.Replace("\"", "").Trim() + "\"";
        var query = i["from"] is { Length: > 0 } from ? "from:(" + Term(from) + ")" : i["q"] is { Length: > 0 } q ? Term(q) : When.Fold(i["which"] ?? "") is "yeni" or "okunmamis" ? "in:inbox is:unread" : "in:inbox";
        _private = true; // mail is the owner's own business
        List<Letter> found;
        try { found = await m!.Search(query, 5, c); } catch (Refused e) { return new("Gmail isn't connected. " + e.Message, null, g, Ok: false); }
        if (found.Count == 0) return new("No mail matches that.", null, g, Ok: false);
        Offer(found.Select(l => new Choice(Cropped(l.Subject, 60), _ => Task.FromResult(OpenMail(l, g)))));
        var said = found.Count == 1 ? "One message. Say “ilkini oku”." : $"The newest {found.Count} messages are on screen. Say which one, for example “ikincisini oku”.";
        return new(said, new("notice", [new Agenda([.. found.Select((l, n) => new AgendaItem($"{n + 1}. {Cropped(Name(l.From), 40)}: {l.Subject}", Phrase.Ago(l.At.LocalDateTime, k.Clock.Now), null))], "Mail")], null, 40), g);
    }

    Reply OpenMail(Letter l, string g)
    {
        _private = true;
        var shown = $"Gönderen: {Cropped(l.From, 80)}\nKonu: {Cropped(l.Subject, 100)}\n\n{Cropped(l.Text, 650)}";
        return new("The message is on screen.", new("notice", [new Notice(shown)], null, 90), g);
    }

    /// <summary>Sends, or keeps as a draft. Sending shows the whole message and asks, every time.</summary>
    internal async Task<Reply> MailSend(bool send, string[] to, string subject, string body, Letter? answering, string text, string g, Origin origin, bool tainted, CancellationToken c)
    {
        var m = TheMail; var missing = m == null ? "Needs you to sign in to Google." : m.Missing() ?? (k.Connectors!.Google.Has(GoogleAccount.Compose) ? null : "This permission wasn't granted at sign-in.");
        if (missing != null) return new("Gmail isn't connected. " + missing, null, g, Ok: false);
        subject = Regex.Replace(subject, @"[\r\n]+", " ").Trim(); body = body.Replace("\r", "").Trim();
        if (body.Length == 0) return new("The message is empty, so I didn't do anything.", null, g, Ok: false);
        if (send && (body.Length > Gmail.Longest || body.Split('\n').Length > Gmail.MostLines || subject.Length > 150)) return new("That is too long to show whole on the approval card, so I don't send it. Say “taslak hazırla” instead and send it from Gmail.", null, g, Ok: false);
        if (body.Length > 20_000) return new("That is too long for a draft.", null, g, Ok: false);
        _private = true;
        string me; try { me = await m!.Me(c); } catch (Refused e) { return new("Gmail isn't connected. " + e.Message, null, g, Ok: false); }
        var card = $"Kimden: {me}\nKime: {string.Join(", ", to)}\nKonu: {(subject.Length > 0 ? subject : "(konu yok)")}\n\n{body}";
        // The screen cuts a card at this length; a message is never sent with part of it unseen.
        if (send && card.Length > 1400) return new("That is too long to show whole on the approval card, so I don't send it. Say “taslak hazırla” instead and send it from Gmail.", null, g, Ok: false);
        return await Act(send ? "mail.send" : "draft.write", new { to, subject, body, reply = answering?.Id }, send ? "Send this email" : "Save this as a Gmail draft", text, async x =>
        {
            try
            {
                if (!await m.Post(send, to, subject, body, answering, x)) return new(false, send ? "Gmail didn't confirm that it was sent. Look in Sent before trying again." : "Gmail didn't confirm the draft.");
                return new(true, send ? "Sent." : "The draft is in Gmail. Nothing has been sent.", true);
            }
            catch (Exception e) when (e is Refused or HttpRequestException or TaskCanceledException) { return new(false, (send ? "I couldn't confirm that it was sent. Look in Sent before trying again. " : "The draft wasn't saved. ") + e.Message); }
        }, g, origin, tainted, detail: send ? card : null, c: c);
    }

    // ---------------------------------------------------------------- the calendar

    static (DateTime From, DateTime To) Range(string when, DateTime today)
    {
        var monday = today.AddDays(7 - ((int)today.DayOfWeek + 6) % 7);
        return when switch { "bugun" => (today, today.AddDays(1)), "yarin" => (today.AddDays(1), today.AddDays(2)), "bu hafta" => (today, monday), "haftaya" or "gelecek hafta" => (monday, monday.AddDays(7)), _ => (today, today.AddDays(7)) };
    }

    /// <summary>A new event as it was said: name, time, length and whoever is invited. Otherwise what is missing, to ask.</summary>
    static ((string Title, DateTimeOffset At, int Minutes, bool AllDay, string[] Guests)? Event, string? Problem) NewEvent(string what, DateTimeOffset now)
    {
        const string Mailbox = @"[\w.+-]+@[\w-]+(?:\.[\w-]+)+";
        var guests = Regex.Matches(what, Mailbox).Select(x => x.Value).ToArray();
        if (guests.Length > 0) what = Regex.Replace(Regex.Replace(what, Mailbox + @"(?:'[a-zçğıöşü]+)?", " "), @"(?<!\w)(?:davetli(?:ler)?|ile birlikte)(?!\w)[ :]*", " ", RegexOptions.IgnoreCase);
        var minutes = 60;
        if (Regex.Match(When.Fold(what), @"(?<!\w)(?<n>\d{1,3}|yarim|bir|iki|uc) (?<u>saatlik|dakikalik|dk'?lik)(?!\w)") is { Success: true } d)
        {
            var n = d.Groups["n"].Value switch { "yarim" => .5, "bir" => 1, "iki" => 2, "uc" => 3, var x => int.Parse(x) };
            minutes = Math.Clamp((int)(n * (d.Groups["u"].Value.StartsWith('s') ? 60 : 1)), 5, 24 * 60); what = what.Remove(d.Index, d.Length);
        }
        var (at, title, timed) = When.Parse(Regex.Replace(what, @"\s{2,}", " "), now);
        title = Regex.Replace(title, @"\s+diye$", "").Trim(' ', ',', '.', '"', '“', '”', ':');
        if (at is not { } when) return (null, "Ne zaman? Gün veya saatle söyleyin.");
        if (title.Length == 0) return (null, "Etkinliğin adı ne olsun?");
        var day = when.LocalDateTime.Date;
        return ((Cropped(title, 200), timed ? when : new DateTimeOffset(day, TimeZoneInfo.Local.GetUtcOffset(day)), timed ? minutes : 24 * 60, !timed, guests), null);
    }

    /// <summary>"yarın", "saat 16'ya", "cuma 10'da": what isn't said stays as it is. Null when neither day nor time was.</summary>
    static DateTimeOffset? NewTime(string said, DateTimeOffset was, bool allDay, DateTimeOffset now)
    {
        var (to, _, timed) = When.Parse(said, now); if (to is not { } when) return null;
        var named = Regex.IsMatch(When.Fold(said), DayWords); if (!timed && !named) return null;
        var date = named ? when.LocalDateTime.Date : was.LocalDateTime.Date; var time = timed ? when.LocalDateTime.TimeOfDay : was.LocalDateTime.TimeOfDay;
        var local = allDay ? date : date + time; return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
    }

    static readonly string DayWords = @"\b(?:bugun|yarin|obur gun|pazartesi|sali|carsamba|persembe|cuma|cumartesi|pazar|haftaya|gelecek|ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik|gun sonra|hafta sonra)|\d+[./]\d+";
    static string Days(Appointment e) => e.AllDay ? $"{e.At.LocalDateTime.ToString("d MMMM dddd", Turkish)}, tüm gün" : $"{e.At.LocalDateTime.ToString("d MMMM dddd HH:mm", Turkish)}–{e.End.LocalDateTime:HH:mm}";
    static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    static AgendaItem Item(Appointment e, int n) => new($"{n}. {e.Title}", e.At.LocalDateTime.ToString(e.AllDay ? "d MMM ddd" : "d MMM HH:mm", Turkish), null);

    string? CalendarMissing() => TheCalendar is not { } cal ? "Needs you to sign in to Google." : cal.Missing();

    async Task<Reply> CalendarCommand(Intent i, string text, string g, CancellationToken c)
    {
        if (CalendarMissing() is { } missing) return new("The calendar isn't connected. " + missing, null, g, Ok: false);
        var cal = TheCalendar!; var now = k.Clock.Now; var today = now.LocalDateTime.Date;
        static DateTimeOffset Local(DateTime d) => new(d, TimeZoneInfo.Local.GetUtcOffset(d));
        _private = true;
        try
        {
            if (i.Name == "calendar.list")
            {
                var (from, to) = Range(When.Fold(i["when"] ?? ""), today);
                var on = await cal.Between(Local(from), Local(to), c);
                if (on.Count == 0) return new("Nothing on the calendar then.", null, g);
                return new(on.Count > 5 ? $"{on.Count} events; the first five are on screen." : $"{on.Count} {(on.Count == 1 ? "event is" : "events are")} on screen.", new("notice", [new Agenda([.. on.Take(5).Select((e, n) => Item(e, n + 1))], "Takvim")], null, 40), g);
            }
            if (i.Name == "calendar.add")
            {
                var (event_, problem_) = NewEvent(i["what"]!, now);
                if (event_ is not { } e) return new(problem_!.StartsWith("Ne zaman") ? "When is it? Say it with a day or a time, for example “takvime yarın saat 15'te diş hekimi ekle”." : "What should I call it?", null, g, Ok: false);
                return await CalendarAdd(e.Title, e.At, e.Minutes, e.AllDay, e.Guests, text, g, Origin.Owner, false, c);
            }
            // Moving and deleting: find the one meant among what is coming.
            var said = i["what"]!; DateTime? day = null;
            var fold = When.Fold(said);
            if (Regex.Match(fold, @"(?<!\w)(bugun|yarin)(?:ku|ki)?(?!\w)") is { Success: true } r) { day = r.Groups[1].Value == "bugun" ? today : today.AddDays(1); said = said.Remove(r.Index, r.Length).Trim(); }
            var (matches, problem) = await CalendarFind(said, day, c);
            if (problem != null) return new(problem, null, g, Ok: false);
            var whenText = i["when"];
            Task<Reply> Do(Appointment e, CancellationToken x) => i.Name == "calendar.delete" ? CalendarDelete(e, text, g, Origin.Owner, false, x) : CalendarMove(e, whenText!, text, g, Origin.Owner, false, x);
            if (matches.Count == 1) return await Do(matches[0], c);
            Offer(matches.Take(5).Select(e => new Choice(e.Title, x => Do(e, x))));
            return new("Several events match. Say which one, for example “ikincisini seç”.", new("notice", [new Agenda([.. matches.Take(5).Select((e, n) => Item(e, n + 1))], "Takvim")], null, 60), g);
        }
        catch (Refused e) { return new("The calendar isn't connected. " + e.Message, null, g, Ok: false); }
    }

    /// <summary>Coming events whose name holds every word said.</summary>
    internal async Task<(List<Appointment> Found, string? Problem)> CalendarFind(string name, DateTime? day, CancellationToken c)
    {
        var from = day ?? k.Clock.Now.LocalDateTime.Date; var to = day?.AddDays(1) ?? from.AddDays(60);
        var words = Memory.Norm(name).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var all = await TheCalendar!.Between(new DateTimeOffset(from), new DateTimeOffset(to), c);
        var found = all.Where(e => Memory.Norm(e.Title) is var t && words.All(t.Contains)).ToList();
        return (found, found.Count == 0 ? $"I can't find an event called “{name}”." : null);
    }

    internal async Task<Reply> CalendarAdd(string title, DateTimeOffset at, int minutes, bool allDay, string[] guests, string text, string g, Origin origin, bool tainted, CancellationToken c)
    {
        if (CalendarMissing() is { } m) return new("The calendar isn't connected. " + m, null, g, Ok: false);
        if (guests.Length > 0 && Gmail.Addresses(string.Join(' ', guests)) == null) return new("That address doesn't look right, so I didn't do anything.", null, g, Ok: false);
        title = Cropped(Regex.Replace(title, @"[\r\n]+", " ").Trim(), 200); var end = allDay ? at.AddDays(1) : at.AddMinutes(minutes);
        _private = true;
        var card = $"{title}\n{Days(new("", title, at, end, allDay, guests))}" + (guests.Length > 0 ? $"\nDavetliler: {string.Join(", ", guests)}\nDavet e-postası gönderilir." : "");
        if (card.Length > 1400) return new(GuestsDontFit, null, g, Ok: false);
        return await Act("calendar.write", new { op = "add", title, at, end, allDay, guests }, "Add this to your calendar", text, x => Changed(async () => await TheCalendar!.Add(title, at, end, allDay, guests, x) ? new(true, "Added to your calendar.", true) : new Outcome(false, "Google didn't confirm the event.")), g, origin, tainted, detail: card, c: c);
    }

    internal async Task<Reply> CalendarMove(Appointment e, string whenText, string text, string g, Origin origin, bool tainted, CancellationToken c) =>
        NewTime(whenText, e.At, e.AllDay, k.Clock.Now) is { } at ? await CalendarMoveTo(e, at, text, g, origin, tainted, c) : new("To when? For example “yarın saat 16'ya”.", null, g, Ok: false);

    internal async Task<Reply> CalendarMoveTo(Appointment e, DateTimeOffset at, string text, string g, Origin origin, bool tainted, CancellationToken c)
    {
        _private = true;
        var after = e with { At = at, End = at + (e.End - e.At) };
        var card = $"{e.Title}\nŞimdi: {Days(e)}\nYeni: {Days(after)}" + Guests(e);
        if (card.Length > 1400) return new(GuestsDontFit, null, g, Ok: false);
        return await Act("calendar.write", new { op = "move", e.Id, at }, "Move this event", text, x => Changed(async () =>
            !await TheCalendar!.Unchanged(e, x) ? new(false, "The event changed after you were asked, so I didn't change it.") : await TheCalendar!.Move(e, at, x) ? new(true, "The event was moved.", true) : new Outcome(false, "Google didn't confirm the change.")), g, origin, tainted, detail: card, c: c);
    }

    internal async Task<Reply> CalendarDelete(Appointment e, string text, string g, Origin origin, bool tainted, CancellationToken c)
    {
        _private = true;
        var shown = $"{e.Title}\n{Days(e)}" + Guests(e);
        if (shown.Length > 1400) return new(GuestsDontFit, null, g, Ok: false);
        return await Act("calendar.delete", new { op = "delete", e.Id }, "Delete this event", text, x => Changed(async () =>
        {
            if (!await TheCalendar!.Unchanged(e, x)) return new(false, "The event changed after you were asked, so I didn't change it.");
            await TheCalendar!.Delete(e, x); return new(true, "The event was deleted.", true);
        }), g, origin, tainted, detail: shown, c: c);
    }

    const string GuestsDontFit = "The guest list doesn't fit on the approval card, so I don't do it here. Use Google Calendar for this one.";

    static string Guests(Appointment e) => e.Guests.Length > 0 ? $"\nDavetliler: {string.Join(", ", e.Guests)}\nHepsine bildirim gider." : "";

    /// <summary>A change to the calendar, then a fresh look so the plan of the day agrees with it.</summary>
    async Task<Outcome> Changed(Func<Task<Outcome>> change)
    {
        try
        {
            var o = await change();
            if (o.Ok) try { await TheCalendar!.Sync(CancellationToken.None); } catch (Exception e) when (e is Refused or HttpRequestException or TaskCanceledException) { Log.Info("calendar: " + e.Message); }
            return o;
        }
        catch (Exception e) when (e is Refused or HttpRequestException or TaskCanceledException) { return new(false, "I couldn't confirm the change. Look at your calendar before trying again. " + e.Message); }
    }
}
