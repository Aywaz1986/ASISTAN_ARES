using Atlas.Core;
using Atlas.Hands;
using Atlas.Service;

namespace Atlas.Tests;

public sealed class WatchTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-test-" + Guid.NewGuid().ToString("n"));
    readonly Kernel k;
    Action<Observed>? _see;
    bool _stopped;
    sealed class Source(Action stop) : IDisposable { public void Dispose() => stop(); }

    public WatchTests()
    {
        k = new(_dir, new FakeClock(new DateTimeOffset(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Local))), _ => [new Scripted("local")]);
        k.Watch = see => { _see = see; _stopped = false; return new Source(() => _stopped = true); };
        k.UiWait = TimeSpan.FromMilliseconds(100);
    }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }

    Task<Core.Mind.Reply> Say(string text) => k.Assistant.Ask(text, "typed", false);

    static IReadOnlyList<string> Seen(params Observed[] all) { var r = new Recorder(); foreach (var o in all) r.Add(o); return r.Steps; }

    [Theory]
    [InlineData("program: Not Defteri")]
    [InlineData("klasör: C:\\Windows")]
    [InlineData("dosya: C:\\Windows\\win.ini")]
    [InlineData("bas [Not Defteri]: Kaydet")]
    [InlineData("yaz [Muhasebe] <Müşteri>: {{müşteri}}")]
    [InlineData("ekle [Not Defteri]: bir↵iki; üç, sonra")]
    [InlineData("tuş [Not Defteri]: ctrl+s")]
    public void A_step_is_read_back_as_written(string step)
    {
        var w = WatchedStep.Parse(step);
        Assert.NotNull(w); Assert.Equal(step, w.Step); Assert.Null(w.Refusal);
    }

    [Theory]
    [InlineData("tuş [X]: ctrl+alt+y")]
    [InlineData("tuş [X]: win+r")]
    [InlineData("klasör: belgeler")]
    public void Some_steps_are_refused(string step) => Assert.NotNull(WatchedStep.Parse(step)!.Refusal);

    [Fact] public void Typing_is_one_step_and_a_click_into_the_field_is_part_of_it() => Assert.Equal(
        ["program: Muhasebe", "yaz [Muhasebe] <Müşteri>: Ayşe", "bas [Muhasebe]: Ara", "tuş [Muhasebe]: ctrl+p"],
        Seen(new InApp("Muhasebe"), new Clicked("Muhasebe", "Müşteri"), new Typed("Muhasebe", "Müşteri", "Ay", false), new Typed("Muhasebe", "Müşteri", "Ayşe", false),
            new Clicked("Muhasebe", "Ara"), new Shortcut("Muhasebe", "ctrl+p")));

    [Fact] public void Only_the_folder_one_ends_up_in_is_kept() => Assert.Equal(
        ["klasör: C:\\Windows\\System32", "dosya: C:\\Windows\\win.ini", "bas [Not Defteri]: Dosya"],
        Seen(new InApp("Dosya Gezgini"), new InFolder("C:\\Windows"), new InFolder("C:\\Windows\\System32"), new OpenedFile("C:\\Windows\\win.ini"), new InApp("Not Defteri"), new Clicked("Not Defteri", "Dosya")));

    [Fact] public void Numbers_of_cards_and_identities_are_not_kept()
    {
        var r = new Recorder();
        r.Add(new Typed("Banka", "Kart", "4111 1111 1111 1111", false)); r.Add(new Typed("Banka", "Kimlik", "12345678901", false));
        Assert.Equal(["program: Banka"], r.Steps); Assert.Single(r.Missed);
    }

    [Fact] public void Only_what_was_added_to_a_document_is_kept() => Assert.Equal("yeni ", Watcher.Added("eski metin", "eski yeni metin"));

    [Fact] public async Task Watching_then_naming_saves_a_skill()
    {
        Assert.Contains("İzliyorum", (await Say("beni izle")).Text);
        _see!(new InApp("Not Defteri")); _see(new Typed("Not Defteri", "", "merhaba", true)); _see(new Shortcut("Not Defteri", "ctrl+s"));
        var done = await Say("bitti");
        Assert.True(_stopped); Assert.Contains("1. program: Not Defteri", done.Text); Assert.Contains("tuş [Not Defteri]: ctrl+s", done.Text);
        Assert.Empty(k.Workflows.All());
        var saved = await Say("sabah notu");
        Assert.True(saved.Ok, saved.Text);
        Assert.Equal(["program: Not Defteri", "ekle [Not Defteri]: merhaba", "tuş [Not Defteri]: ctrl+s"], k.Workflows.Find("sabah notu")!.Steps);
        Assert.False(k.Assistant.Naming);
    }

    [Fact] public async Task Giving_up_keeps_nothing()
    {
        await Say("beni izle"); _see!(new InApp("Not Defteri"));
        await Say("vazgeç");
        Assert.True(_stopped); Assert.False(k.Assistant.Watching); Assert.False(k.Assistant.Naming); Assert.Empty(k.Workflows.All());
    }

    [Fact] public async Task A_bare_yes_is_not_taken_as_the_name()
    {
        await Say("beni izle"); _see!(new InApp("Not Defteri")); await Say("bitti");
        await Say("tamam");
        Assert.Empty(k.Workflows.All()); Assert.True(k.Assistant.Naming);
        await Say("bunu not işi diye kaydet");
        Assert.NotNull(k.Workflows.Find("not işi"));
    }

    [Fact] public void A_click_cannot_be_taught_in_a_sentence_but_can_be_changed_in_settings()
    {
        var (_, problem) = k.Workflows.Check("deneme işi", "bas [Not Defteri]: Kaydet", true);
        Assert.NotNull(problem);
        Assert.Null(k.Workflows.Check("deneme işi", [.. Enumerable.Repeat("bas [Not Defteri]: Kaydet", 12)], true));
        Assert.NotNull(k.Workflows.Check("deneme işi", [.. Enumerable.Repeat("excel aç", 12)], true));
    }

    [Fact] public async Task A_skill_stops_when_its_program_is_not_there()
    {
        k.Workflows.Save("yok işi", ["bas [Olmayan Program 7f3a]: Kaydet", "tuş [Olmayan Program 7f3a]: ctrl+s"]);
        var r = await Say("yok işi");
        Assert.False(r.Ok); Assert.Contains("açık değil", r.Text); Assert.True(r.Private);
    }

    [Fact] public void Watching_can_start_and_stop_on_this_machine() => Watcher.Start(_ => { })?.Dispose();
}
