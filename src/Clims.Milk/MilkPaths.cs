namespace Clims.Milk;

/// <summary>
/// Where the visualizer finds its files: under the cLiMS data folder (the same rule as cLiMS: <c>CLIMS_DATA</c>, else the per-user
/// local app data), in <c>milk/</c>.
/// </summary>
internal static class MilkPaths
{
    /// <summary>The cLiMS data folder, where its settings.json is.</summary>
    public static string DataFolder
    {
        get
        {
            if (Environment.GetEnvironmentVariable("CLIMS_DATA") is { Length: > 0 } custom)
            {
                return custom;
            }

            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(string.IsNullOrEmpty(root) ? Path.GetTempPath() : root, "cLiMS");
        }
    }

    public static string Milk => Path.Combine(DataFolder, "milk");

    /// <summary>The projectM libraries <c>setup.ps1</c> installs for a build from source (Windows); a release brings its own.</summary>
    public static string Native => Path.Combine(Milk, "native");

    /// <summary>The preset packs: every <c>.milk</c> file under it, in any folder.</summary>
    public static string Presets => Path.Combine(Milk, "presets");

    /// <summary>The pictures some presets draw with.</summary>
    public static string Textures => Path.Combine(Milk, "textures");

    /// <summary>The presets saved with <c>S</c>.</summary>
    public static string Favorites => Path.Combine(Milk, "favorites.txt");

    /// <summary>The place of the mini window (<c>M</c>).</summary>
    public static string Mini => Path.Combine(Milk, "mini.txt");

    /// <summary>Where this program last ran from, for cLiMS to open it.</summary>
    public static string Program => Path.Combine(Milk, "program.txt");

    /// <summary>Screenshots (<c>C</c>).</summary>
    public static string Shots => Path.Combine(Milk, "shots");

    public static string Settings => Path.Combine(DataFolder, "settings.json");
}
