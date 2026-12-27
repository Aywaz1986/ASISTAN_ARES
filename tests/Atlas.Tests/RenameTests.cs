using Atlas.Core;
using Atlas.Core.Store;

namespace Atlas.Tests;

public sealed class RenameTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("atlas-rename-").FullName;
    const string Old = "Ita" + "chi";
    string At(params string[] p) => Path.Combine([_dir, .. p]);

    [Fact] public void The_old_database_is_renamed_with_what_is_in_it()
    {
        var was = At(Old.ToLowerInvariant() + ".db");
        File.WriteAllText(was, "memory"); File.WriteAllText(was + "-wal", "tail");
        Assert.Equal(At("atlas.db"), Paths.Database(_dir));
        Assert.Equal("memory", File.ReadAllText(At("atlas.db"))); Assert.Equal("tail", File.ReadAllText(At("atlas.db-wal"))); Assert.False(File.Exists(was));
    }

    [Fact] public void A_new_database_is_never_overwritten_by_the_old_one()
    {
        File.WriteAllText(At(Old.ToLowerInvariant() + ".db"), "old"); File.WriteAllText(At("atlas.db"), "new");
        Assert.Equal("new", File.ReadAllText(Paths.Database(_dir)));
    }

    [Fact] public void The_installed_folder_moves_once()
    {
        Directory.CreateDirectory(At(Old, "data")); File.WriteAllText(At(Old, "data", "x"), "kept");
        Assert.Equal(At("Atlas"), Paths.Home(_dir)); Assert.Equal("kept", File.ReadAllText(At("Atlas", "data", "x"))); Assert.False(Directory.Exists(At(Old)));
        Assert.Equal(At("Atlas"), Paths.Home(_dir));
    }

    public void Dispose() => Directory.Delete(_dir, true);
}
