using System.Reflection;
using System.Runtime.InteropServices;

namespace Clims.Milk;

/// <summary>
/// Finds projectM (and GLEW on Windows) for the <c>LibraryImport</c>s: first in the <c>native</c>
/// folder of a release, then next to the program, then in the data folder <c>setup.ps1</c> fills (a build from source), then wherever
/// the system looks (a Linux or macOS package).
/// </summary>
internal static class NativeLibraries
{
    public const string ProjectM = "projectM-4";
    public const string Playlist = "projectM-4-playlist";
    public const string Glew = "glew32";

    /// <summary>The file names a library goes by on <paramref name="os"/> ("windows", "linux" or "osx"), most likely first.</summary>
    public static IReadOnlyList<string> FileNames(string library, string os) => (library, os) switch
    {
        (ProjectM, "windows") => ["libprojectM-4-4.dll", "projectM-4.dll"],
        (Playlist, "windows") => ["libprojectM-4-playlist-4.dll", "projectM-4-playlist.dll"],
        (Glew, "windows") => ["glew32.dll"],
        (ProjectM, "osx") => ["libprojectM-4.4.dylib", "libprojectM-4.dylib"],
        (Playlist, "osx") => ["libprojectM-4-playlist.4.dylib", "libprojectM-4-playlist.dylib"],
        (ProjectM, _) => ["libprojectM-4.so.4", "libprojectM-4.so"],
        (Playlist, _) => ["libprojectM-4-playlist.so.4", "libprojectM-4-playlist.so"],
        _ => [library],
    };

    public static string CurrentOs => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "osx" : "linux";

    /// <summary>Installs the resolver; once, before the first call into projectM.</summary>
    public static void Register() => NativeLibrary.SetDllImportResolver(typeof(NativeLibraries).Assembly, Resolve);

    /// <summary>True when projectM can be loaded; else <paramref name="error"/> says what is missing.</summary>
    public static bool TryLoad(out string error)
    {
        foreach (var library in new[] { ProjectM, Playlist })
        {
            if (Resolve(library, typeof(NativeLibraries).Assembly, null) == 0)
            {
                error = $"{string.Join(" or ", FileNames(library, CurrentOs))} not found next to the program, in {MilkPaths.Native}, or on the system.";
                return false;
            }
        }

        error = "";
        return true;
    }

    private static nint Resolve(string library, Assembly assembly, DllImportSearchPath? searchPath)
    {
        var names = FileNames(library, CurrentOs);
        foreach (var folder in new[] { Path.Combine(AppContext.BaseDirectory, "native"), AppContext.BaseDirectory, MilkPaths.Native })
        {
            foreach (var name in names)
            {
                // A full path: Windows then finds the DLLs it depends on (GCC runtime, GLEW) in the same folder.
                if (File.Exists(Path.Combine(folder, name)) && NativeLibrary.TryLoad(Path.Combine(folder, name), out var handle))
                {
                    return handle;
                }
            }
        }

        foreach (var name in names)
        {
            if (NativeLibrary.TryLoad(name, assembly, searchPath, out var handle))
            {
                return handle;
            }
        }

        return 0;
    }
}
