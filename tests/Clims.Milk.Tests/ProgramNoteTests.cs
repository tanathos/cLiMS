using Clims.Milk;

namespace Clims.Milk.Tests;

public sealed class ProgramNoteTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "clims-note-" + Guid.NewGuid().ToString("N"));

    private string Note => Path.Combine(_folder, "milk", "program.txt");

    [Fact]
    public void The_latest_path_is_noted()
    {
        var first = Path.Combine(_folder, "a", "clims-milk.exe");
        var second = Path.Combine(_folder, "b", "clims-milk.exe");

        ProgramNote.Write(Note, first);
        ProgramNote.Write(Note, second);

        Assert.Equal(second, File.ReadAllText(Note).Trim());
    }

    [Fact]
    public void The_dotnet_host_is_not_noted()
    {
        ProgramNote.Write(Note, Path.Combine(_folder, "dotnet.exe"));
        ProgramNote.Write(Note, null);

        Assert.False(File.Exists(Note));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
