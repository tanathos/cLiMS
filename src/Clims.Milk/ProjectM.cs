using System.Runtime.InteropServices;

namespace Clims.Milk;

/// <summary>The part of the libprojectM 4 C API the visualizer uses: core, audio, OpenGL rendering and the playlist library.</summary>
internal static unsafe partial class ProjectM
{
    public const int Stereo = 2;

    [LibraryImport(NativeLibraries.ProjectM)] public static partial nint projectm_create();
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_destroy(nint instance);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial nint projectm_get_version_string();
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_free_string(nint str);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_window_size(nint instance, nuint width, nuint height);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_fps(nint instance, int fps);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_mesh_size(nint instance, nuint width, nuint height);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_preset_duration(nint instance, double seconds);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_soft_cut_duration(nint instance, double seconds);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_hard_cut_enabled(nint instance, [MarshalAs(UnmanagedType.U1)] bool enabled);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_preset_locked(nint instance, [MarshalAs(UnmanagedType.U1)] bool locked);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_set_texture_search_paths(nint instance, nint* paths, nuint count);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial uint projectm_pcm_get_max_samples();
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_pcm_add_int16(nint instance, short* samples, uint count, int channels);
    [LibraryImport(NativeLibraries.ProjectM)] public static partial void projectm_opengl_render_frame(nint instance);

    [LibraryImport(NativeLibraries.Playlist)] public static partial nint projectm_playlist_create(nint projectm);
    [LibraryImport(NativeLibraries.Playlist)] public static partial void projectm_playlist_destroy(nint playlist);
    [LibraryImport(NativeLibraries.Playlist, StringMarshalling = StringMarshalling.Utf8)]
    public static partial uint projectm_playlist_add_path(nint playlist, string path, [MarshalAs(UnmanagedType.U1)] bool recurse, [MarshalAs(UnmanagedType.U1)] bool allowDuplicates);
    [LibraryImport(NativeLibraries.Playlist)] public static partial void projectm_playlist_set_shuffle(nint playlist, [MarshalAs(UnmanagedType.U1)] bool shuffle);
    [LibraryImport(NativeLibraries.Playlist)] public static partial void projectm_playlist_sort(nint playlist, uint start, uint count, int predicate, int order);
    [LibraryImport(NativeLibraries.Playlist)] public static partial uint projectm_playlist_play_next(nint playlist, [MarshalAs(UnmanagedType.U1)] bool hardCut);
    [LibraryImport(NativeLibraries.Playlist)] public static partial uint projectm_playlist_play_previous(nint playlist, [MarshalAs(UnmanagedType.U1)] bool hardCut);
    [LibraryImport(NativeLibraries.Playlist)] public static partial uint projectm_playlist_get_position(nint playlist);
    [LibraryImport(NativeLibraries.Playlist)] public static partial uint projectm_playlist_set_position(nint playlist, uint position, [MarshalAs(UnmanagedType.U1)] bool hardCut);
    [LibraryImport(NativeLibraries.Playlist)] public static partial uint projectm_playlist_size(nint playlist);
    [LibraryImport(NativeLibraries.Playlist)] public static partial nint* projectm_playlist_items(nint playlist, uint start, uint count);
    [LibraryImport(NativeLibraries.Playlist)] public static partial void projectm_playlist_free_string_array(nint* array);
    [LibraryImport(NativeLibraries.Playlist)] public static partial nint projectm_playlist_item(nint playlist, uint index);
    [LibraryImport(NativeLibraries.Playlist)] public static partial void projectm_playlist_free_string(nint str);
    [LibraryImport(NativeLibraries.Playlist)]
    public static partial void projectm_playlist_set_preset_switch_failed_event_callback(nint playlist, delegate* unmanaged[Cdecl]<nint, nint, nint, void> callback, nint userData);

    /// <summary>The file of every preset in the playlist, in playlist order.</summary>
    public static IReadOnlyList<string> PlaylistFiles(nint playlist)
    {
        var count = projectm_playlist_size(playlist);
        var files = new List<string>((int)count);
        if (count == 0)
        {
            return files;
        }

        var array = projectm_playlist_items(playlist, 0, count);
        if (array == null)
        {
            return files;
        }

        for (var i = 0; i < count && array[i] != 0; i++)
        {
            files.Add(Marshal.PtrToStringUTF8(array[i]) ?? "");
        }

        projectm_playlist_free_string_array(array);
        return files;
    }

    /// <summary>Reads a UTF-8 string projectM allocated, then frees it with <paramref name="free"/>.</summary>
    public static string Take(nint str, Action<nint> free)
    {
        if (str == 0)
        {
            return "";
        }

        var text = Marshal.PtrToStringUTF8(str) ?? "";
        free(str);
        return text;
    }
}
