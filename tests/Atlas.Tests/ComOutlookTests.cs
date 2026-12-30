using System.Collections;
using Atlas.Service;

namespace Atlas.Tests;

/// <summary>
/// Objects shaped like the parts of Outlook's object model that ATLAS touches. They prove that the late-bound code binds and
/// picks the right occurrence; they can't prove how Outlook itself behaves.
/// </summary>
public sealed class Om
{
    public sealed class Store(Om om) { public string StoreID => "s1"; public Folder GetDefaultFolder(int which) => which == 9 ? om.Calendar : om.Other; }
    public sealed class Account(Om om) { public string SmtpAddress => "murat@sirket.example"; public string DisplayName => "Şirket"; public Store DeliveryStore => new(om); }
    public sealed class Folder { public Items Items { get; } = []; }
    public sealed class Items : IEnumerable
    {
        public List<Appointment> All = []; public bool IncludeRecurrences { get; set; } public string Filter = "";
        public void Sort(string by) => All = [.. All.OrderBy(a => a.Start)];
        public Items Restrict(string filter) { Filter = filter; return this; }
        public IEnumerator GetEnumerator() => All.GetEnumerator();
    }
    public sealed class Appointment
    {
        public string EntryID { get; set; } = "series"; public string Subject { get; set; } = ""; public DateTime Start { get; set; } public DateTime End { get; set; }
        public bool AllDayEvent { get; set; } public int BusyStatus { get; set; } = 2; public int MeetingStatus { get; set; } public int ResponseStatus { get; set; }
        public int RecurrenceState { get; set; } = 2; public List<object> Recipients { get; } = []; public int Saved, Deleted;
        public void Save() => Saved++; public void Delete() => Deleted++;
    }
    public sealed class Session { public Session(Om om) => Accounts = [new(om)]; public List<Account> Accounts { get; } }
    public sealed class App(Om om) { public Session GetNamespace(string name) => new(om); }
    public readonly Folder Calendar = new(), Other = new();
}

public sealed class ComOutlookTests
{
    const string Me = "murat@sirket.example";
    static DateTimeOffset At(int day, int hour) { var d = new DateTime(2026, 12, day, hour, 0, 0); return new(d, TimeZoneInfo.Local.GetUtcOffset(d)); }
    static Om.Appointment Weekly(int day) => new() { Subject = "Haftalık", Start = new(2026, 12, day, 10, 0, 0), End = new(2026, 12, day, 11, 0, 0) };
    static (ComOutlook Outlook, Om Model) Made() { var om = new Om(); om.Calendar.Items.All.AddRange([Weekly(29), Weekly(22)]); return (new ComOutlook(() => new Om.App(om)), om); }

    [Fact] public async Task Accounts_and_events_are_read()
    {
        var (o, om) = Made(); Assert.Equal(Me, Assert.Single(await o.Accounts()).Address);
        var found = await o.Between(Me, At(21, 0), At(31, 0)); Assert.Equal([At(22, 10), At(29, 10)], found.Select(e => e.At));
        Assert.True(om.Calendar.Items.IncludeRecurrences);
    }

    [Fact] public async Task Only_the_occurrence_shown_is_moved_or_removed()
    {
        var (o, om) = Made(); var shown = (await o.Between(Me, At(29, 0), At(30, 0))).Single(e => e.At == At(29, 10));
        Assert.True(await o.Move(Me, shown, At(29, 16)));
        var first = om.Calendar.Items.All.Single(a => a.Start.Day == 22); var second = om.Calendar.Items.All.Single(a => a.Start.Day == 29);
        Assert.Equal(16, second.Start.Hour); Assert.Equal(17, second.End.Hour); Assert.Equal(1, second.Saved); Assert.Equal(0, first.Saved); Assert.Equal(10, first.Start.Hour);
        Assert.False(await o.Remove(Me, shown)); // it is no longer where it was shown
        Assert.True(await o.Remove(Me, (await o.Between(Me, At(22, 0), At(23, 0))).Single(e => e.At == At(22, 10)))); Assert.Equal(1, first.Deleted); Assert.Equal(0, second.Deleted);
    }
}
