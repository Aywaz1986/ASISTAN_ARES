using System.Text.Json;
using Itachi.Core;
using Itachi.Core.Planning;
using Itachi.Service;

namespace Itachi.Tests;

/// <summary>The task tools the live voice uses.</summary>
public sealed class VoiceTaskTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "itachi-vtask-" + Guid.NewGuid().ToString("n")); readonly Kernel k;
    public VoiceTaskTests() { k = new Kernel(_dir); k.Settings.Set("mcp", "true", Origin.Owner); }
    public void Dispose() { k.Dispose(); try { Directory.Delete(_dir, true); } catch (IOException) { } }
    Task<string> Call(string tool, object args) => Tools.Agents(k).Single(t => t.Name == tool).Run(JsonSerializer.SerializeToElement(args), default);

    [Fact] public async Task Two_tasks_of_the_same_name_are_deleted_together_with_their_reminders()
    {
        k.Work.Add("Rapor gönder"); k.Work.Add("Rapor gönder"); k.Reminders.Add(k.Clock.Now.AddHours(2), "Rapor gönder", "note", "en");
        Assert.Contains("Deleted", await Call("task_set", new { task = "rapor gönder", status = "dropped" }));
        Assert.Empty(k.Work.All()); Assert.Empty(k.Reminders.Waiting());
    }

    [Fact] public async Task Same_named_tasks_can_be_completed_and_moved()
    {
        k.Work.Add("Rapor gönder"); k.Work.Add("Rapor gönder");
        await Call("task_set", new { task = "Rapor gönder", due = "tomorrow 5 pm" }); Assert.All(k.Work.All(), t => Assert.NotNull(t.Due));
        await Call("task_set", new { task = "Rapor gönder", status = "done" }); Assert.Empty(k.Work.All());
    }

    [Fact] public async Task A_name_that_matches_nothing_gets_the_open_list_back_and_a_task_is_not_added_twice()
    {
        k.Work.Add("Rapor gönder"); var r = await Call("task_set", new { task = "send the report", status = "dropped" });
        Assert.StartsWith("NOT DONE", r); Assert.Contains("Rapor gönder", r);
        Assert.Contains("already on the list", await Call("task_add", new { title = "rapor gönder" })); Assert.Single(k.Work.All());
    }
}
