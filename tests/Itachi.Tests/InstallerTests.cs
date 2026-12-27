using System.Net;
using Itachi.Service;

namespace Itachi.Tests;

/// <summary>What setup.ps1 is told when it asks for a piece.</summary>
public sealed class InstallerTests
{
    sealed class Wrong : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage q, CancellationToken c) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
    }

    [Fact] public async Task A_file_that_is_not_the_expected_one_fails_the_installation()
    {
        var name = "test-" + Guid.NewGuid().ToString("n");
        var parts = new Parts(new HttpClient(new Wrong()), [new("x", "X", "", "", [new($"https://example.test/{name}.bin", 3, new string('0', 64), $"asr/{name}.bin")])]);
        var said = new StringWriter();
        Assert.Equal(1, await Installer.Get(parts, "x", said, TimeSpan.FromSeconds(1)));
        Assert.Contains("isn't the file I expected", said.ToString());
    }

    /// <summary>The script is run by hand on the owner's PC, so a mistake in its grammar should fail here first. Windows PowerShell reads it, as there.</summary>
    [Fact] public void The_setup_script_can_be_read_by_PowerShell()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !File.Exists(Path.Combine(d.FullName, "setup.ps1"))) d = d.Parent; Assert.NotNull(d);
        var ask = "$e = $null; [void][System.Management.Automation.Language.Parser]::ParseFile($env:SCRIPT, [ref]$null, [ref]$e); $e | ForEach-Object { $_.Message }; exit $e.Count";
        var i = new System.Diagnostics.ProcessStartInfo("powershell.exe") { UseShellExecute = false, RedirectStandardOutput = true }; foreach (var a in new[] { "-NoProfile", "-Command", ask }) i.ArgumentList.Add(a); i.Environment["SCRIPT"] = Path.Combine(d!.FullName, "setup.ps1");
        using var p = System.Diagnostics.Process.Start(i)!; var said = p.StandardOutput.ReadToEnd(); p.WaitForExit(); Assert.True(p.ExitCode == 0, said);
    }

    [Fact] public async Task An_unknown_piece_fails() => Assert.Equal(1, await Installer.Get(new Parts(), "nothing", new StringWriter(), TimeSpan.FromSeconds(1)));
}
