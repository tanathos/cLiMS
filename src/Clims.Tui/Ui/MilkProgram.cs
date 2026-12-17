namespace Clims.Tui.Ui;

/// <summary>Finds clims-milk, the MilkDrop visualizer: a program of its own, downloaded apart and unpacked anywhere.</summary>
public static class MilkProgram
{
    public const string Name = "clims-milk";

    public static string FileName => OperatingSystem.IsWindows() ? Name + ".exe" : Name;

    /// <summary>The full path of the program, or null.</summary>
    /// <param name="chosen">The path of the settings (the program or its folder). When there is one, nothing else is tried.</param>
    /// <param name="appFolder">The folder of cLiMS: the program may be in it, or in a <c>clims-milk*</c> folder in it or next to it.</param>
    /// <param name="dataFolder">The data folder, where clims-milk notes its own path each time it starts.</param>
    public static string? Find(string chosen, string appFolder, string dataFolder)
    {
        chosen = chosen.Trim().Trim('"');
        if (chosen.Length > 0)
        {
            return Existing(chosen) ?? Existing(Path.Combine(chosen, FileName));
        }

        return Existing(Path.Combine(appFolder, FileName)) ?? InFolders(appFolder) ?? InFolders(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(appFolder))) ?? Noted(dataFolder);
    }

    /// <summary>The latest program in the <c>clims-milk*</c> folders of <paramref name="parent"/>.</summary>
    private static string? InFolders(string? parent)
    {
        if (parent is null)
        {
            return null;
        }

        try
        {
            // "Extract all" of Windows puts the folder of the zip inside another one with the same name.
            return Directory.EnumerateDirectories(parent, Name + "*")
                .SelectMany(d => new[] { Path.Combine(d, FileName), Path.Combine(d, Path.GetFileName(d), FileName) })
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? Noted(string dataFolder)
    {
        try
        {
            var note = Path.Combine(dataFolder, "milk", "program.txt");
            return File.Exists(note) ? Existing(File.ReadAllText(note).Trim()) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? Existing(string path) => Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
}
