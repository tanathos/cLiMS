namespace Clims.Milk;

/// <summary>
/// Every preset of the playlist by name, and the search over them: each word typed must appear in the name or the folder
/// (case ignored, in any order), so "glow mirror" finds "Dancer/Glowsticks Mirror".
/// </summary>
internal sealed class PresetList
{
    private readonly PresetEntry[] _byPlaylist;

    /// <param name="paths">The playlist's files, in playlist order.</param>
    /// <param name="root">The preset folder they were read from; folders are shown relative to it.</param>
    public PresetList(IReadOnlyList<string> paths, string root)
    {
        _byPlaylist = new PresetEntry[paths.Count];
        for (var i = 0; i < paths.Count; i++)
        {
            var relative = Path.GetRelativePath(root, paths[i]);
            var folder = Path.GetDirectoryName(relative) ?? "";
            if (folder.StartsWith("..", StringComparison.Ordinal))
            {
                folder = Path.GetFileName(Path.GetDirectoryName(paths[i])) ?? "";
            }

            _byPlaylist[i] = new PresetEntry(i, Path.GetFileNameWithoutExtension(paths[i]), folder.Replace('\\', '/'), relative.Replace('\\', '/'));
        }

        // A single pack under the root ("cream-of-the-crop/Dancer/…") would repeat its name on every line: it is left out.
        var top = _byPlaylist.Select(e => e.Folder.Split('/')[0]).Distinct().ToArray();
        if (top is [{ Length: > 0 } pack])
        {
            for (var i = 0; i < _byPlaylist.Length; i++)
            {
                var folder = _byPlaylist[i].Folder;
                _byPlaylist[i] = _byPlaylist[i] with { Folder = folder.Length > pack.Length ? folder[(pack.Length + 1)..] : "" };
            }
        }

        All = _byPlaylist
            .OrderBy(e => e.Name, Comparer<string>.Create(Natural))
            .ThenBy(e => e.Folder, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private PresetList(PresetEntry[] byPlaylist, IReadOnlyList<PresetEntry> all) => (_byPlaylist, All) = (byPlaylist, all);

    /// <summary>The same playlist with only the presets <paramref name="keep"/> accepts listed (the favorites).</summary>
    public PresetList Only(Func<PresetEntry, bool> keep) => new(_byPlaylist, All.Where(keep).ToArray());

    /// <summary>Compares names with their numbers by value, case ignored: "Mashup (14)" before "Mashup (107)".</summary>
    public static int Natural(string? a, string? b)
    {
        a ??= "";
        b ??= "";
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                var (si, sj) = (i, j);
                while (i < a.Length && char.IsAsciiDigit(a[i])) i++;
                while (j < b.Length && char.IsAsciiDigit(b[j])) j++;
                var x = a[si..i].TrimStart('0');
                var y = b[sj..j].TrimStart('0');
                var byValue = x.Length != y.Length ? x.Length.CompareTo(y.Length) : string.CompareOrdinal(x, y);
                if (byValue != 0)
                {
                    return byValue;
                }

                continue;
            }

            var byChar = char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));
            if (byChar != 0)
            {
                return byChar;
            }

            i++;
            j++;
        }

        return (a.Length - i).CompareTo(b.Length - j);
    }

    /// <summary>Every preset listed, by name.</summary>
    public IReadOnlyList<PresetEntry> All { get; }

    public int Count => All.Count;

    /// <summary>The preset at a playlist position, or null outside the playlist.</summary>
    public PresetEntry? AtPosition(int index) => index >= 0 && index < _byPlaylist.Length ? _byPlaylist[index] : null;

    /// <summary>The presets that match every word of <paramref name="query"/>, by name; all of them for an empty query.</summary>
    public IReadOnlyList<PresetEntry> Filter(string query)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return All;
        }

        return All.Where(e => words.All(w =>
            e.Name.Contains(w, StringComparison.OrdinalIgnoreCase) || e.Folder.Contains(w, StringComparison.OrdinalIgnoreCase))).ToArray();
    }
}
