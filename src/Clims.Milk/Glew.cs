using System.Runtime.InteropServices;

namespace Clims.Milk;

/// <summary>
/// GLEW, which the Windows build of projectM reaches OpenGL through. Its function pointers stay null until glewInit runs with a
/// context current, and projectM does not call it: without this, projectm_create crashes (an access violation).
/// </summary>
internal static partial class Glew
{
    [LibraryImport(NativeLibraries.Glew)]
    private static partial uint glewInit();

    /// <summary>On Windows, initialises GLEW for the current context (experimental mode, for core profiles). GLEW's code: 0 is fine.</summary>
    public static uint Init()
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }

        // The resolver finds the same glew32.dll projectM will load: loaded first here, it is the one projectM then uses.
        if (NativeLibrary.TryLoad(NativeLibraries.Glew, typeof(Glew).Assembly, null, out var handle)
            && NativeLibrary.TryGetExport(handle, "glewExperimental", out var experimental))
        {
            Marshal.WriteByte(experimental, 1);
        }

        return glewInit();
    }
}
