using System.Globalization;
using System.Text.RegularExpressions;
using Atlas.Core;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Atlas.Core.Planning;
using Atlas.Core.Store;

namespace Atlas.Service;

/// <summary>
/// The company account, through classic Outlook. There are no model tools for it: only the owner's own commands reach it,
/// and what it says is shown on screen and given to no AI. Approvals carry a fingerprint, never the content.
/// </summary>
public sealed partial class Assistant
{
    /// <summary>Set for an answer that holds company content. Guarded by the turn.</summary>
    bool _company;
    WorkMail? _opened; string _openedIn = ""; DateTimeOffset _openedAt;

    static Reply Said(string text, bool ok = false) => new(text, null, "tr", Ok: ok);
    static string Fingerprint(params object?[] parts) => Ids.Hash(Json.Write(parts));

    async Task<Reply> WorkCommand(Intent i, string text, CancellationToken c)
    {
        _private = _company = true;
        var work = k.Connectors?.Get<WorkOutlook>();
        if (work == null || work.Missing() != null) return Said((work?.Missing()) switch
        {
            "Choose your company account in Settings." => "Önce Ayarlar → Bağlantılar'da şirket hesabınızı seçin.",
            "Outlook isn't open." => "Outlook kapalı. Klasik Outlook'u açıp yeniden deneyin.",
            _ => "Klasik Outlook bulunamadı.",
        });
        try
        {
            return i.Name switch
            {
                "work.mail.list" or "work.mail.find" => await WorkList(work, i),
                "work.send" or "work.draft" => await WorkSend(work, i, text, c),
                "work.reply" => await WorkReply(work, i["body"] ?? "", text, c),
                "work.mail.delete" => await WorkDelete(work, text, c),
                "work.cal.list" => await WorkAgenda(work, i),
                "work.cal.add" => await WorkAdd(work, i["what"]!, text, c),
                _ => await WorkChange(work, i, text, c),
            };
        }
        catch (Refused e) { return Said(OutlookSays(e.Message)); }
    }

    static string OutlookSays(string english) => english switch
    {
        "Outlook isn't open." => "Outlook kapalı. Klasik Outlook'u açıp yeniden deneyin.",
        "Classic Outlook isn't installed." => "Klasik Outlook bulunamadı.",
        "Outlook isn't answering. Look at its window." => "Outlook yanıt vermiyor. Penceresine bakın; bir soru soruyor olabilir.",
        "The chosen account isn't in Outlook any more." => "Seçtiğiniz hesap artık Outlook'ta yok. Ayarlar'dan yeniden seçin.",
        "Outlook wouldn't send from the chosen account, so nothing was sent." => "Outlook seçili hesaptan göndermeyi kabul etmedi; hiçbir şey gönderilmedi.",
        "Outlook doesn't recognise one of the addresses, so nothing was sent." => "Outlook adreslerden birini tanımadı; hiçbir şey gönderilmedi.",
        "That message isn't in the chosen account." => "Bu ileti seçili hesapta değil.",
        _ => "Outlook bunu yapmadı.",
    };

    async Task<Reply> WorkList(WorkOutlook work, Intent i)
    {
        var which = When.Fold(i["which"] ?? ""); var words = i["q"]?.Trim(' ', '"', '“', '”');
        var found = await work.Client.Mail(work.Account, words, which is "yeni" or "okunmamis", 5);
        if (found.Count == 0) return Said("Buna uyan şirket e-postası yok.", true);
        Offer(found.Select(m => new Choice("e-posta", _ => OpenWork(work, m.Id))));
        return new($"{found.Count} şirket e-postası ekranda. Okumak için örneğin “ilkini oku” deyin.", new("notice", [new Agenda([.. found.Select((m, n) => new AgendaItem($"{n + 1}. {Cropped(m.From, 40)}: {m.Subject}", m.At.LocalDateTime.ToString("d MMM HH:mm", Turkish), null))], "Şirket")], null, 40), "tr");
    }

    async Task<Reply> OpenWork(WorkOutlook work, string id)
    {
        _private = _company = true;
        try
        {
            var m = await work.Client.Read(work.Account, id); _opened = m; _openedIn = work.Account; _openedAt = k.Clock.Now;
            return new("E-posta ekranda.", new("notice", [new Notice($"Gönderen: {Cropped(m.From, 80)}\nKonu: {Cropped(m.Subject, 100)}\n\n{Cropped(m.Text, 650)}")], null, 90), "tr");
        }
        catch (Refused e) { return Said(OutlookSays(e.Message)); }
    }

    const string TooLong = "Onay kartında tamamını gösteremeyecek kadar uzun, bu yüzden göndermiyorum. “Gönder” yerine “taslağı hazırla” deyin ve Outlook'tan gönderin.";

    async Task<Reply> WorkSend(WorkOutlook work, Intent i, string text, CancellationToken c)
    {
        var send = i.Name == "work.send"; var account = work.Account;
        if (i["body"] is not { Length: > 0 } body) return Said("Ne yazılsın? Örneğin “ali@ornek.com adresine iş maili gönder, konu Toplantı, mesaj: Yarın görüşelim”.");
        if (Gmail.Addresses(i["to"] ?? "") is not { } to) return Said("Bu adres doğru görünmüyor, hiçbir şey yapmadım.");
        var subject = Regex.Replace(i["subject"] ?? "", @"[\r\n]+", " ").Trim(); body = body.Replace("\r", "").Trim();
        if (body.Length > 20_000) return Said("Taslak için bile çok uzun.");
        var card = $"Kimden: {account}\nKime: {string.Join(", ", to)}\nKonu: {(subject.Length > 0 ? subject : "(konu yok)")}\n\n{body}";
        if (!send)
        {
            try { await work.Client.Post(account, false, to, subject, body, null); } catch (Refused e) { return Said(OutlookSays(e.Message)); }
            return Said("Taslak Outlook'ta. Hiçbir şey gönderilmedi.", true);
        }
        if (body.Length > Gmail.Longest || body.Split('\n').Length > Gmail.MostLines || card.Length > 1400) return Said(TooLong);
        return await WorkAct("work.send", Fingerprint("send", account, to, subject, body), "Şirket hesabından e-posta gönderilsin mi", text, async () => { await work.Client.Post(account, true, to, subject, body, null); return new(true, "Gönderildi.", true); }, card, c);
    }

    bool HasOpen(string account) => _opened != null && _openedIn == account && k.Clock.Now - _openedAt < TimeSpan.FromMinutes(15);
    const string NoneOpen = "Önce e-postayı açın: “iş maillerime bak”, sonra “ilkini oku”.";

    async Task<Reply> WorkReply(WorkOutlook work, string body, string text, CancellationToken c)
    {
        if (!HasOpen(work.Account)) return Said(NoneOpen);
        var m = _opened!; var account = work.Account; body = body.Replace("\r", "").Trim();
        if (body.Length == 0) return Said("Ne yazılsın?");
        var to = await work.Client.ReplyTo(account, m.Id);
        var card = $"Kimden: {account}\nKime: {string.Join(", ", to)}\nYanıtlanan: {Cropped(m.Subject, 100)}\n\n{body}\n\n(Altında önceki yazışma yer alır.)";
        if (body.Length > Gmail.Longest || body.Split('\n').Length > Gmail.MostLines || card.Length > 1400) return Said("Onay kartında tamamını gösteremeyecek kadar uzun, bu yüzden göndermiyorum.");
        return await WorkAct("work.send", Fingerprint("reply", account, m.Id, to, body), "Bu yanıt şirket hesabından gönderilsin mi", text, async () =>
        {
            if (!(await work.Client.ReplyTo(account, m.Id)).SequenceEqual(to)) return new(false, "Alıcılar size sorduktan sonra değişti, göndermedim.");
            await work.Client.Post(account, true, [], "", body, m.Id); return new(true, "Gönderildi.", true);
        }, card, c);
    }

    async Task<Reply> WorkDelete(WorkOutlook work, string text, CancellationToken c)
    {
        if (!HasOpen(work.Account)) return Said(NoneOpen);
        var m = _opened!; var account = work.Account;
        return await WorkAct("work.delete", Fingerprint("delete", account, m.Id), "Bu şirket e-postası silinsin mi", text, async () => { await work.Client.Delete(account, m.Id); _opened = null; return new(true, "E-posta Silinmiş Öğeler'e taşındı.", true); },
            $"Gönderen: {Cropped(m.From, 80)}\nKonu: {Cropped(m.Subject, 100)}\nSilinmiş Öğeler'e taşınır.", c);
    }

    static string WorkDays(WorkEvent e) => e.AllDay ? $"{e.At.LocalDateTime.ToString("d MMMM dddd", Turkish)}, tüm gün" : $"{e.At.LocalDateTime.ToString("d MMMM dddd HH:mm", Turkish)}–{e.End.LocalDateTime:HH:mm}";
    static AgendaItem WorkItem(WorkEvent e, int n) => new($"{n}. {e.Title}", e.At.LocalDateTime.ToString(e.AllDay ? "d MMM ddd" : "d MMM HH:mm", Turkish), null);
    static DateTimeOffset AtLocal(DateTime d) => new(d, TimeZoneInfo.Local.GetUtcOffset(d));

    async Task<Reply> WorkAgenda(WorkOutlook work, Intent i)
    {
        var (from, to) = Range(When.Fold(i["when"] ?? ""), k.Clock.Now.LocalDateTime.Date);
        var on = await work.Client.Between(work.Account, AtLocal(from), AtLocal(to));
        if (on.Count == 0) return Said("O aralıkta iş takviminde bir şey yok.", true);
        return new(on.Count > 5 ? $"{on.Count} etkinlik var; ilk beşi ekranda." : $"{on.Count} etkinlik ekranda.", new("notice", [new Agenda([.. on.Take(5).Select((e, n) => WorkItem(e, n + 1))], "İş takvimi")], null, 40), "tr");
    }

    async Task<Reply> WorkAdd(WorkOutlook work, string what, string text, CancellationToken c)
    {
        var (event_, problem) = NewEvent(what, k.Clock.Now);
        if (event_ is not { } e) return Said(problem!);
        var account = work.Account; var end = e.AllDay ? e.At.AddDays(1) : e.At.AddMinutes(e.Minutes);
        var card = $"{e.Title}\n{WorkDays(new("", e.Title, e.At, end, e.AllDay, false, true, []))}" + (e.Guests.Length > 0 ? $"\nDavetliler: {string.Join(", ", e.Guests)}\nToplantı daveti gönderilir." : "\nŞirket takvimi");
        if (card.Length > 1400) return Said("Davetli listesi onay kartına sığmıyor.");
        return await WorkAct("work.write", Fingerprint("add", account, e.Title, e.At, end, e.AllDay, e.Guests), "İş takvimine eklensin mi", text, async () => { await work.Client.Add(account, e.Title, e.At, end, e.AllDay, e.Guests); await RefreshWork(work); return new(true, "İş takvimine eklendi.", true); }, card, c);
    }

    async Task<Reply> WorkChange(WorkOutlook work, Intent i, string text, CancellationToken c)
    {
        var said = i["what"] ?? ""; var today = k.Clock.Now.LocalDateTime.Date; DateTime? day = null;
        if (Regex.Match(When.Fold(said), @"(?<!\w)(bugun|yarin)(?:ku|ki)?(?!\w)") is { Success: true } r) { day = r.Groups[1].Value == "bugun" ? today : today.AddDays(1); said = said.Remove(r.Index, r.Length).Trim(); }
        var words = Memory.Norm(said).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 && day == null) return Said("Hangi toplantı? Adını veya gününü söyleyin.");
        var account = work.Account;
        var found = (await work.Client.Between(account, AtLocal(day ?? today), AtLocal(day?.AddDays(1) ?? today.AddDays(60)))).Where(e => Memory.Norm(e.Title) is var t && words.All(t.Contains)).ToList();
        if (found.Count == 0) return Said("İş takviminde bu adda bir etkinlik bulamadım.");
        Task<Reply> Do(WorkEvent e, CancellationToken x) => i.Name == "work.cal.delete" ? WorkRemove(work, account, e, text, x) : WorkMove(work, account, e, i["when"]!, text, x);
        if (found.Count == 1) return await Do(found[0], c);
        Offer(found.Take(5).Select(e => new Choice("etkinlik", x => { _private = _company = true; return Do(e, x); })));
        return new("Birden çok etkinlik uyuyor. Hangisi olduğunu söyleyin, örneğin “ikincisini seç”.", new("notice", [new Agenda([.. found.Take(5).Select((e, n) => WorkItem(e, n + 1))], "İş takvimi")], null, 60), "tr");
    }

    async Task<Reply> WorkMove(WorkOutlook work, string account, WorkEvent e, string whenText, string text, CancellationToken c)
    {
        if (!e.Organizer) return Said("Bu toplantıyı başkası düzenlemiş; saatini yalnız düzenleyen değiştirebilir.");
        if (NewTime(whenText, e.At, e.AllDay, k.Clock.Now) is not { } at) return Said("Ne zamana? Örneğin “yarın saat 16'ya”.");
        var card = $"{e.Title}\nŞimdi: {WorkDays(e)}\nYeni: {WorkDays(e with { At = at, End = at + (e.End - e.At) })}" + Notified(e);
        if (card.Length > 1400) return Said(WorkGuestsDontFit);
        return await WorkAct("work.write", Fingerprint("move", account, e, at), "İş takvimindeki bu etkinlik taşınsın mı", text, async () =>
        {
            if (!await work.Client.Move(account, e, at)) return new(false, "Etkinlik size sorduktan sonra değişmiş, dokunmadım.");
            await RefreshWork(work); return new(true, "Etkinlik taşındı.", true);
        }, card, c);
    }

    const string WorkGuestsDontFit = "Davetli listesi onay kartına sığmıyor; bunu Outlook'tan yapın.";

    async Task<Reply> WorkRemove(WorkOutlook work, string account, WorkEvent e, string text, CancellationToken c)
    {
        var card = $"{e.Title}\n{WorkDays(e)}" + Notified(e) + (e.Organizer ? "" : "\nDüzenleyen başkası: yalnız sizin takviminizden kalkar.");
        if (card.Length > 1400) return Said(WorkGuestsDontFit);
        return await WorkAct("work.delete", Fingerprint("remove", account, e), "İş takvimindeki bu etkinlik silinsin mi", text, async () =>
        {
            if (!await work.Client.Remove(account, e)) return new(false, "Etkinlik size sorduktan sonra değişmiş, dokunmadım.");
            await RefreshWork(work); return new(true, "Etkinlik silindi.", true);
        }, card, c);
    }

    static string Notified(WorkEvent e) => e.Guests.Length > 0 ? $"\nDavetliler: {string.Join(", ", e.Guests)}\nHepsine bildirim gider." : "";

    static async Task RefreshWork(WorkOutlook work) { try { await work.Sync(default); } catch (Refused e) { Log.Info("outlook: " + e.Message); } }

    Task<Reply> WorkAct(string capability, string print, string summary, string text, Func<Task<Outcome>> change, string card, CancellationToken c) =>
        Act(capability, new { print }, summary, "outlook", async _ =>
        {
            try { return await change(); }
            catch (Refused e) { return new(false, OutlookSays(e.Message) + " Denemeden önce Outlook'a bakın."); }
        }, "tr", detail: card, c: c);
}
