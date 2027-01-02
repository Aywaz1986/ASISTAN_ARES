using Atlas.Core;
using Atlas.Service;

namespace Atlas.Tests;

public sealed class CommandRunTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "atlas-test-" + Guid.NewGuid().ToString("n"));
    readonly Kernel k;
    string? _copied;
    public CommandRunTests()
    {
        k = new(_dir, new FakeClock(new DateTimeOffset(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Local))), _ => [new Scripted("local")]);
        k.Clipboard = () => _copied; k.Elevated = () => false; // the build machine itself runs as administrator
    }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }

    Task<Core.Mind.Reply> Say(string text) => k.Assistant.Ask(text, "typed", false);

    [Theory]
    [InlineData("komutu çalıştır", false, null, "")]
    [InlineData("Şu komutu çalıştır.", false, null, "")]
    [InlineData("cmd'de komutu çalıştır", true, null, "")]
    [InlineData("indirilenler klasöründe şu komutu çalıştır", false, "indirilenler", "")]
    [InlineData("komutu proje klasöründe cmd'de çalıştır", true, "proje", "")]
    [InlineData("komut: cd .", false, null, "cd .")]
    [InlineData("cmd komutu: echo a; echo b", true, null, "echo a; echo b")]
    [InlineData("C:\\Windows klasöründe cmd: dir", true, "C:\\Windows", "dir")]
    public void A_request_to_run_is_understood(string said, bool cmd, string? folder, string text)
    {
        var c = Commands.Read(said);
        Assert.NotNull(c); Assert.Equal((cmd, folder, text), (c.Cmd, c.Folder, c.Text));
    }

    [Theory]
    [InlineData("excel aç")]
    [InlineData("bunu komut diye kaydet")]
    [InlineData("komutu neden çalıştırmadın")]
    public void Other_sentences_are_left_alone(string said) => Assert.Null(Commands.Read(said));

    [Fact] public void A_copied_command_loses_its_fences_and_prompt() => Assert.Equal("dir\necho a", Commands.Clean("```powershell\r\nPS C:\\Users\\x> dir\r\n> echo a\r\n```"));

    [Theory]
    [InlineData("sudo ls")]
    [InlineData("runas /user:Administrator cmd")]
    [InlineData("Start-Process cmd -Verb RunAs")]
    [InlineData("echo a\u202Eb")]
    public void Some_commands_are_never_run(string text) => Assert.NotNull(Commands.Refusal(text));

    [Fact] public async Task The_whole_command_is_shown_and_nothing_runs_until_the_screen_approves()
    {
        Directory.CreateDirectory(_dir); var made = Path.Combine(_dir, "yapildi.txt");
        _copied = "Set-Content -Path yapildi.txt -Value 'tamam'; Write-Output 'bitti çğş'";
        var r = await Say($"{_dir} klasöründe komutu çalıştır");
        Assert.NotNull(r.Approval); Assert.True(r.Private); Assert.False(File.Exists(made));
        Assert.Contains(_copied, Assert.Single(r.Scene!.Parts.OfType<Core.Mind.Ask>()).Detail);
        Assert.Equal("screen", Assistant.Refusal("command.run", "evet onaylıyorum", true));
        var done = await k.Assistant.Decide(r.Approval!, true);
        Assert.True(File.Exists(made)); Assert.Contains("bitti çğş", done.Text);
    }

    [Fact] public async Task A_failure_is_reported_with_its_code()
    {
        var r = await Say("cmd komutu: exit /b 3");
        var done = await k.Assistant.Decide(r.Approval!, true);
        Assert.False(done.Ok); Assert.Contains("kod 3", done.Text);
        Assert.Empty(k.Assistant.RecentSteps());
    }

    [Fact] public async Task An_elevated_atlas_runs_nothing()
    {
        k.Elevated = () => true;
        Assert.Null((await Say("komut: dir")).Approval);
    }

    [Fact] public async Task What_ran_can_be_saved_and_run_again_and_still_asks()
    {
        var r = await Say("cmd komutu: echo selam");
        await k.Assistant.Decide(r.Approval!, true);
        await Say("bunu selam ver diye kaydet");
        Assert.Equal(["cmd: echo selam"], Assert.Single(k.Workflows.All()).Steps);
        var again = await Say("selam ver");
        Assert.NotNull(again.Approval);
        var done = await k.Assistant.Decide(again.Approval!, true);
        Assert.Contains("selam", done.Text);
        Assert.Equal(1, k.Workflows.All()[0].Runs);
    }

    [Fact] public async Task A_skill_asks_for_the_value_it_needs()
    {
        await Say("yankı deyince cmd komutu: echo {{söz}}, tamam");
        Assert.Equal(["cmd: echo {{söz}}, tamam"], Assert.Single(k.Workflows.All()).Steps);
        var asked = await Say("yankı");
        Assert.Null(asked.Approval); Assert.Contains("söz", asked.Text); Assert.True(k.Assistant.Asking);
        var card = await Say("merhaba");
        Assert.NotNull(card.Approval); Assert.False(k.Assistant.Asking);
        Assert.Contains("echo merhaba, tamam", Assert.Single(card.Scene!.Parts.OfType<Core.Mind.Ask>()).Detail);
    }

    [Fact] public async Task A_value_can_be_given_up()
    {
        k.Workflows.Save("ağ", ["cmd: ping {{adres}}"]);
        await Say("ağ");
        Assert.Contains("Vazgeçtim", (await Say("vazgeç")).Text);
        Assert.False(k.Assistant.Asking); Assert.Empty(k.Guardian.Pending());
    }
}
