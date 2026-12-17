using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Clims.Milk;

/// <summary>projectM's callback for a preset that would not load (the playlist then skips to another one): counted and logged.</summary>
internal static class PresetFailures
{
    private static int _count;

    public static int Count => Volatile.Read(ref _count);

    /// <summary>Told about each failure: the preset's file name and projectM's message.</summary>
    public static Action<string>? Log { get; set; }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static void OnFailed(nint file, nint message, nint userData)
    {
        Interlocked.Increment(ref _count);
        Log?.Invoke($"{Path.GetFileName(Marshal.PtrToStringUTF8(file))}: {Marshal.PtrToStringUTF8(message)}");
    }
}
