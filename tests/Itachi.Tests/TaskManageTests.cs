using Itachi.Core;
using Itachi.Core.Mind;
using Itachi.Core.Planning;
using Itachi.Service;
using Xunit;

namespace Itachi.Tests;

public class TaskRouteTests
{
    [Theory]
    [InlineData("Ali'yi ara görevini kapat", "task.done", "Ali'yi ara")]
    [InlineData("Ali'yi ara görevini tamamla.", "task.done", "Ali'yi ara")]
    [InlineData("raporu gönder görevini sil", "task.drop", "raporu gönder")]
    [InlineData("Ali'yi ara hatırlatmasını iptal et", "task.drop", "Ali'yi ara")]
    [InlineData("görevi kapat", "task.done", null)]
    [InlineData("hatırlatmayı sil", "task.drop", null)]
    [InlineData("görevleri göster", "task.list", null)]
    public void Tasks_are_managed_in_Turkish(string said, string name, string? task)
    {
        var i = Router.Read(said); Assert.Equal(name, i?.Name); Assert.Equal(task, i!["task"]);
    }

    [Fact] public void All_tasks_can_be_cleared_and_one_can_be_moved()
    {
        Assert.NotNull(Router.Read("tüm görevleri sil")!["all"]);
        var m = Router.Read("Ali'yi ara görevini yarına ertele")!; Assert.Equal("task.move", m.Name); Assert.Equal("Ali'yi ara", m["task"]); Assert.Equal("yarına", m["when"]);
    }
}
