namespace Clims.Milk;

/// <summary>
/// The presets saved with <c>S</c>: a text file with one preset per line, as its path under the preset folder
/// (<c>cream-of-the-crop/Dancer/name.milk</c>), the latest last. It lies outside the preset folder, so it survives a new download.
/// </summary>
internal sealed class Favorites
{
    private readonly string _file;
    private HashSet<string> _paths;

    public Favorites(string file)
    {
        _file = file;
        try
        {
            _paths = ToSet(Read());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not readable now: none are shown, and Toggle reads it again before it writes, so nothing is lost.
            _paths = ToSet([]);
        }
    }

    public bool Contains(PresetEntry preset) => _paths.Contains(preset.Path);

    /// <summary>Saves the preset as a favorite, or removes it when it is one; true when it is one now.</summary>
    /// <exception cref="IOException">The file cannot be read or written; the favorites are as before.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, for want of permission.</exception>
    public bool Toggle(PresetEntry preset)
    {
        // Read again: another window may have saved some since. Entries of packs that are not installed stay.
        var lines = Read();
        var removed = lines.RemoveAll(l => string.Equals(l, preset.Path, StringComparison.OrdinalIgnoreCase)) > 0;
        if (!removed)
        {
            lines.Add(preset.Path);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        var temp = _file + ".tmp";
        File.WriteAllLines(temp, lines);
        File.Move(temp, _file, overwrite: true);
        _paths = ToSet(lines);
        return !removed;
    }

    private List<string> Read() => File.Exists(_file)
        ? File.ReadAllLines(_file).Select(l => l.Trim()).Where(l => l.Length > 0).ToList()
        : [];

    private static HashSet<string> ToSet(IEnumerable<string> lines) => new(lines, StringComparer.OrdinalIgnoreCase);
}
