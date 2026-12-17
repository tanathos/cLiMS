using Clims.Milk;

namespace Clims.Milk.Tests;

public class NativeLibrariesTests
{
    [Fact]
    public void Each_system_names_projectM_its_own_way()
    {
        Assert.Equal("libprojectM-4-4.dll", NativeLibraries.FileNames(NativeLibraries.ProjectM, "windows")[0]);
        Assert.Equal("libprojectM-4-playlist-4.dll", NativeLibraries.FileNames(NativeLibraries.Playlist, "windows")[0]);
        Assert.Equal("libprojectM-4.so.4", NativeLibraries.FileNames(NativeLibraries.ProjectM, "linux")[0]);
        Assert.Equal("libprojectM-4-playlist.4.dylib", NativeLibraries.FileNames(NativeLibraries.Playlist, "osx")[0]);
        Assert.Equal(["glew32.dll"], NativeLibraries.FileNames(NativeLibraries.Glew, "windows"));
    }
}
