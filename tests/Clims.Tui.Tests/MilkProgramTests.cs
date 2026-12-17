using Clims.Tui.Ui;

namespace Clims.Tui.Tests;

public sealed class MilkProgramTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "clims-find-" + Guid.NewGuid().ToString("N"));

    private string App => Path.Combine(_root, "apps", "clims-v1");

    private string Data => Path.Combine(_root, "data");

    public MilkProgramTests() => Directory.CreateDirectory(App);

    private string Program(params string[] folder)
    {
        var path = Path.Combine([_root, .. folder, MilkProgram.FileName]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
        return path;
    }

    private void Note(string path)
    {
        Directory.CreateDirectory(Path.Combine(Data, "milk"));
        File.WriteAllText(Path.Combine(Data, "milk", "program.txt"), path + "\n");
    }

    private string? Find(string chosen = "") => MilkProgram.Find(chosen, App + Path.DirectorySeparatorChar, Data);

    [Fact]
    public void Nowhere_is_null() => Assert.Null(Find());

    [Fact]
    public void Where_it_last_ran_from_is_found_unless_it_is_gone()
    {
        var noted = Program("elsewhere");
        Note(noted);
        Assert.Equal(noted, Find());

        File.Delete(noted);
        Assert.Null(Find());
    }

    [Fact]
    public void The_one_next_to_cLiMS_wins_over_the_noted_one()
    {
        Note(Program("elsewhere"));
        var nested = Program("apps", "clims-milk-v1", "clims-milk-v1"); // as "Extract all" leaves it
        Assert.Equal(nested, Find());

        var inside = Program("apps", "clims-v1", "clims-milk-v1");
        Assert.Equal(inside, Find());

        var same = Program("apps", "clims-v1");
        Assert.Equal(same, Find());
    }

    [Fact]
    public void Of_several_folders_the_latest_program_is_taken()
    {
        var old = Program("apps", "clims-milk-v2");
        var latest = Program("apps", "clims-milk-v10");
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));

        Assert.Equal(latest, Find());
    }

    [Fact]
    public void The_path_of_the_settings_may_be_the_program_or_its_folder_and_is_the_only_one_tried()
    {
        var chosen = Program("chosen");
        Note(Program("elsewhere"));

        Assert.Equal(chosen, Find(chosen));
        Assert.Equal(chosen, Find($" \"{Path.GetDirectoryName(chosen)}\" "));
        Assert.Null(Find(Path.Combine(_root, "wrong")));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
