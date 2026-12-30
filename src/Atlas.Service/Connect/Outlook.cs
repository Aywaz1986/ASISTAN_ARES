using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Atlas.Core;
using Atlas.Core.Planning;
using Atlas.Core.Store;

namespace Atlas.Service;

public sealed record WorkAccount(string Address, string Name);
public sealed record WorkMail(string Id, string From, string Subject, DateTimeOffset At, string Text, bool Unread);
/// <param name="Organizer">False when someone else arranged it: then only they can move it for everybody.</param>
public sealed record WorkEvent(string Id, string Title, DateTimeOffset At, DateTimeOffset End, bool AllDay, bool Free, bool Organizer, string[] Guests);

/// <summary>The one account the owner chose in classic Outlook. Nothing outside that account is read or changed.</summary>
public interface IOutlook : IMailbox
{
    bool Installed { get; }
    bool Running { get; }
    Task<List<WorkAccount>> Accounts();
}

/// <summary>One mailbox and its calendar.</summary>
public interface IMailbox
{
    Task<List<WorkMail>> Mail(string account, string? words, bool unread, int most);
    Task<WorkMail> Read(string account, string id);
    /// <summary>Who an answer to this message would go to.</summary>
    Task<string[]> ReplyTo(string account, string id);
    /// <summary>Sends, or saves a draft. With reply set, the recipients are Outlook's own for answering that message.</summary>
    Task Post(string account, bool send, string[] to, string subject, string body, string? reply);
    Task Delete(string account, string id);
    Task<List<WorkEvent>> Between(string account, DateTimeOffset from, DateTimeOffset to);
    Task Add(string account, string title, DateTimeOffset at, DateTimeOffset end, bool allDay, string[] guests);
    /// <summary>False when the event is no longer the one that was shown.</summary>
    Task<bool> Move(string account, WorkEvent e, DateTimeOffset at);
    Task<bool> Remove(string account, WorkEvent e);
}

/// <summary>Talks to the installed classic Outlook through Windows automation. ATLAS holds no password and makes no connection of its own.</summary>
public sealed class ComOutlook : IOutlook
{
    const int Inbox = 6, Calendar = 9, Drafts = 16, MailClass = 43;
    readonly SemaphoreSlim _one = new(1);
    readonly Func<object>? _stand;
    /// <param name="stand">Tests give an object shaped like Outlook's; otherwise the installed program is used.</param>
    public ComOutlook(Func<object>? stand = null) => _stand = stand;
    static Type? App => OperatingSystem.IsWindows() ? Type.GetTypeFromProgID("Outlook.Application") : null;
    public bool Installed => _stand != null || App != null;
    public bool Running { get { if (_stand != null) return true; var p = Process.GetProcessesByName("OUTLOOK"); foreach (var x in p) x.Dispose(); return p.Length > 0; } }

    /// <summary>Outlook wants its calls from one kind of thread, and a question of its own must not hang ATLAS.</summary>
    async Task<T> Do<T>(Func<dynamic, dynamic, T> f)
    {
        var app = _stand != null ? null : App ?? throw new Refused("Classic Outlook isn't installed.", true);
        if (!Running) throw new Refused("Outlook isn't open.");
        if (!await _one.WaitAsync(TimeSpan.FromSeconds(60))) throw new Refused("Outlook isn't answering. Look at its window.");
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var t = new Thread(() =>
        {
            try { dynamic o = _stand?.Invoke() ?? Activator.CreateInstance(app!)!; done.SetResult(f(o, o.GetNamespace("MAPI"))); }
            catch (Refused e) { done.SetException(e); }
            catch (Exception e) { Log.Info("outlook: " + e.GetType().Name + " " + e.HResult.ToString("X8", CultureInfo.InvariantCulture)); done.SetException(new Refused("Outlook didn't do it.")); }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows()) t.SetApartmentState(ApartmentState.STA);
        t.Start();
        // The lock is given back when Outlook really finishes, even if nobody is waiting any more.
        _ = done.Task.ContinueWith(x => { _ = x.Exception; _one.Release(); });
        try { return await done.Task.WaitAsync(TimeSpan.FromSeconds(60)); }
        catch (TimeoutException) { throw new Refused("Outlook isn't answering. Look at its window."); }
    }

    static dynamic Account(dynamic session, string address)
    {
        foreach (dynamic a in session.Accounts) if (string.Equals((string)a.SmtpAddress, address, StringComparison.OrdinalIgnoreCase)) return a;
        throw new Refused("The chosen account isn't in Outlook any more.", true);
    }
    static dynamic Folder(dynamic session, string account, int which) => Account(session, account).DeliveryStore.GetDefaultFolder(which);
    static DateTimeOffset Local(DateTime d) => new(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), TimeZoneInfo.Local.GetUtcOffset(d));
    static string Short(string? s, int n) => s == null ? "" : s.Length <= n ? s : s[..n];
    static WorkMail Letter(dynamic m, int most) => new((string)m.EntryID, (string?)m.SenderName ?? "", (string?)m.Subject ?? "", Local((DateTime)m.ReceivedTime), Short((string?)m.Body, most), (bool)m.UnRead);

    public Task<List<WorkAccount>> Accounts() => Do((app, session) =>
    {
        var l = new List<WorkAccount>(); foreach (dynamic a in session.Accounts) if ((string?)a.SmtpAddress is { Length: > 0 } s) l.Add(new(s, (string?)a.DisplayName ?? s)); return l;
    });

    public Task<List<WorkMail>> Mail(string account, string? words, bool unread, int most) => Do((app, session) =>
    {
        dynamic items = Folder(session, account, Inbox).Items;
        if (words is { Length: > 0 })
        {
            var w = words.Replace("'", "''").Replace("%", "");
            items = items.Restrict($"@SQL=(\"urn:schemas:httpmail:subject\" like '%{w}%' OR \"urn:schemas:httpmail:fromname\" like '%{w}%' OR \"urn:schemas:httpmail:textdescription\" like '%{w}%')");
        }
        else if (unread) items = items.Restrict("[UnRead] = True");
        items.Sort("[ReceivedTime]", true);
        var l = new List<WorkMail>(); var seen = 0;
        foreach (dynamic m in items) { if (++seen > 200 || l.Count >= most) break; if ((int)m.Class == MailClass) l.Add(Letter(m, 400)); }
        return l;
    });

    static dynamic Item(dynamic session, string account, string id)
    {
        string store = (string)Account(session, account).DeliveryStore.StoreID; dynamic item = session.GetItemFromID(id, store);
        if (!string.Equals((string)item.Parent.StoreID, store, StringComparison.OrdinalIgnoreCase)) throw new Refused("That message isn't in the chosen account.");
        return item;
    }
    public Task<WorkMail> Read(string account, string id) => Do((app, session) => (WorkMail)Letter(Item(session, account, id), 4000));

    static string Address(dynamic recipient)
    {
        try { return (string)recipient.PropertyAccessor.GetProperty("http://schemas.microsoft.com/mapi/proptag/0x39FE001E"); }
        catch (Exception) { return (string?)recipient.Address ?? ""; }
    }
    static string Who(dynamic r) { string name = (string?)r.Name ?? "", at = Address(r); return at.Contains('@') && !name.Contains('@') ? $"{name} <{at}>" : name; }
    static string[] Recipients(dynamic item) { var l = new List<string>(); foreach (dynamic r in item.Recipients) l.Add((string)Who(r)); return [.. l]; }
    public Task<string[]> ReplyTo(string account, string id) => Do((app, session) => { dynamic a = Item(session, account, id).Reply(); var to = (string[])Recipients(a); a.Close(1); return to; }); // 1: discard

    /// <summary>A message must go out from the chosen account or not at all.</summary>
    static void From(dynamic item, dynamic account)
    {
        // Assigning this through late binding can silently do nothing, so it is set by name and then read back.
        ((object)item).GetType().InvokeMember("SendUsingAccount", BindingFlags.SetProperty, null, (object)item, [(object)account], CultureInfo.InvariantCulture);
        if (!string.Equals((string?)item.SendUsingAccount?.SmtpAddress, (string)account.SmtpAddress, StringComparison.OrdinalIgnoreCase)) throw new Refused("Outlook wouldn't send from the chosen account, so nothing was sent.");
    }

    public Task Post(string account, bool send, string[] to, string subject, string body, string? reply) => Do((app, session) =>
    {
        dynamic from = Account(session, account); dynamic m;
        if (reply != null)
        {
            m = Item(session, account, reply).Reply();
            m.BodyFormat = 1; // plain text: what was shown is what is sent, above the quoted message
            m.Body = body + "\r\n\r\n" + (string)m.Body;
        }
        else
        {
            m = Folder(session, account, Drafts).Items.Add(0);
            foreach (var x in to) m.Recipients.Add(x);
            m.Subject = subject; m.Body = body;
        }
        if (!(bool)m.Recipients.ResolveAll()) throw new Refused("Outlook doesn't recognise one of the addresses, so nothing was sent.");
        From(m, from);
        if (send) m.Send(); else m.Save();
        return true;
    });

    public Task Delete(string account, string id) => Do((app, session) => { Item(session, account, id).Delete(); return true; }); // to Deleted Items

    static IEnumerable<(object Item, WorkEvent Event)> Events(object outlookSession, string account, DateTimeOffset from, DateTimeOffset to)
    {
        dynamic session = outlookSession;
        dynamic items = Folder(session, account, Calendar).Items; items.Sort("[Start]"); items.IncludeRecurrences = true;
        static string Stamp(DateTimeOffset t) => t.LocalDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        dynamic some = items.Restrict($"[Start] < '{Stamp(to)}' AND [End] > '{Stamp(from)}'"); var n = 0;
        foreach (dynamic a in some)
        {
            if (++n > 500) break; // a repeating event without an end would go on for ever
            var at = Local((DateTime)a.Start); var end = Local((DateTime)a.End); if (at >= to) break; if (end <= from) continue;
            int meeting = (int)a.MeetingStatus; if (meeting is 5 or 7 || (int)a.ResponseStatus == 4) continue; // cancelled or declined
            var organizer = meeting is 0 or 1; var guests = new List<string>(); if (meeting == 1) foreach (dynamic r in a.Recipients) if ((int)r.Type != 0) guests.Add((string)Who(r));
            yield return ((object)a, new WorkEvent((string)a.EntryID, (string?)a.Subject ?? "(adsız)", at, end, (bool)a.AllDayEvent, (int)a.BusyStatus == 0, organizer, [.. guests]));
        }
    }
    public Task<List<WorkEvent>> Between(string account, DateTimeOffset from, DateTimeOffset to) => Do((app, session) => { var l = new List<WorkEvent>(); foreach (var x in Events((object)session, account, from, to)) l.Add(x.Event); return l; });

    /// <summary>
    /// Every occurrence of a repeating event has the same id, and asking for the id gives the whole series. So the one shown is
    /// found again by its own time, and only that occurrence is touched.
    /// </summary>
    static dynamic? Same(dynamic session, string account, WorkEvent e)
    {
        foreach (var x in Events((object)session, account, e.At.AddMinutes(-1), (e.End > e.At ? e.End : e.At).AddMinutes(1)))
            if (x.Event.Id == e.Id && x.Event.At == e.At && x.Event.End == e.End && x.Event.Title == e.Title && x.Event.Guests.SequenceEqual(e.Guests))
            {
                dynamic item = x.Item; return (int)item.RecurrenceState == 1 ? null : item; // never the series itself
            }
        return null;
    }

    public Task Add(string account, string title, DateTimeOffset at, DateTimeOffset end, bool allDay, string[] guests) => Do((app, session) =>
    {
        dynamic a = Folder(session, account, Calendar).Items.Add(1);
        a.Subject = title; a.AllDayEvent = allDay; a.Start = at.LocalDateTime; a.End = end.LocalDateTime;
        if (guests.Length == 0) { a.Save(); return true; }
        a.MeetingStatus = 1; foreach (var x in guests) a.Recipients.Add(x);
        if (!(bool)a.Recipients.ResolveAll()) throw new Refused("Outlook doesn't recognise one of the addresses, so nothing was sent.");
        From(a, Account(session, account)); a.Send(); return true;
    });

    public Task<bool> Move(string account, WorkEvent e, DateTimeOffset at) => Do((app, session) =>
    {
        dynamic? a = Same(session, account, e); if (a == null) return false;
        var length = e.End - e.At; a.Start = at.LocalDateTime; a.End = (at + length).LocalDateTime;
        if (e.Guests.Length > 0) { From(a, Account(session, account)); a.Send(); } else a.Save();
        return true;
    });

    public Task<bool> Remove(string account, WorkEvent e) => Do((app, session) =>
    {
        dynamic? a = Same(session, account, e); if (a == null) return false;
        if (e.Organizer && e.Guests.Length > 0)
        {
            a.MeetingStatus = 5; From(a, Account(session, account)); a.Send(); // tells the guests it is off
            try { a.Delete(); } catch (Exception x) { Log.Info("outlook: cancelled, not removed " + x.GetType().Name); } // Outlook may have moved it already
            return true;
        }
        a.Delete(); return true;
    });
}

/// <summary>The company account. Only the busy hours of its calendar are kept; no subject or title is stored anywhere.</summary>
public sealed class WorkOutlook(Kernel k, IOutlook outlook) : Connector(k)
{
    public IOutlook Client => outlook;
    public string Account => K.Settings.Get("work.account", "");
    public override string Id => "outlook"; public override string Name => "Outlook"; public override TimeSpan Every => TimeSpan.FromMinutes(10);
    public override string? Missing() => Account.Length == 0 ? "Choose your company account in Settings." : !outlook.Installed ? "Classic Outlook isn't installed." : !outlook.Running ? "Outlook isn't open." : null;
    public override (string, string)[] Abilities => [("company mail and calendar through classic Outlook, on this PC only; changes are approved on screen", "your open Outlook")];
    public override async Task<string> Sync(CancellationToken c)
    {
        var from = new DateTimeOffset(K.Clock.Now.LocalDateTime.Date);
        var found = await outlook.Between(Account, from, from.AddDays(28));
        K.WorkBusy = [.. found.Where(e => !e.AllDay && !e.Free).Select(e => new Span(e.At, e.End))];
        return "Connected; only the busy hours are used for planning.";
    }
}
