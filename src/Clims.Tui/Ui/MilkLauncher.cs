using System.Diagnostics;
using System.Runtime.InteropServices;
using Clims.Catalog;
using Clims.Tui.Settings;

namespace Clims.Tui.Ui;

/// <summary>
/// Opens clims-milk, the MilkDrop visualizer, or brings its window to the front when it is already open. It runs on its own,
/// with the same settings file, and stays open when cLiMS quits.
/// </summary>
public static class MilkLauncher
{
    /// <summary>Opens the visualizer; returns what to tell the user, or null when there is nothing to say.</summary>
    /// <param name="settings">Where the program is, how it opens, and whether there is a live feed.</param>
    /// <param name="server">The address of the server cLiMS is connected to; null in demo mode.</param>
    /// <param name="player">The id of the player it controls, when known.</param>
    /// <param name="failed">Called later, from another thread, when the program ended with an error.</param>
    public static string? Open(VisualizerSettings settings, string? server, string? player, Action<string> failed)
    {
        try
        {
            if (Running() is { } running)
            {
                using (running)
                {
                    return !OperatingSystem.IsWindows() ? "The MilkDrop visualizer is already open"
                        : BringToFront(running.MainWindowHandle) ? null
                        : "The MilkDrop visualizer is starting…";
                }
            }

            if (!HasScreen(Environment.GetEnvironmentVariable))
            {
                return "The MilkDrop visualizer needs a screen: it cannot open over a remote (SSH) connection";
            }

            if (!settings.LiveFeed)
            {
                return "The MilkDrop visualizer needs the live feed: Settings → UI → Visualizer → Live feed";
            }

            if (MilkProgram.Find(settings.MilkProgram, AppContext.BaseDirectory, CatalogPaths.DataFolder) is not { } program)
            {
                return settings.MilkProgram.Trim().Length > 0
                    ? "clims-milk is not where Settings → UI → Visualizer → MilkDrop program says"
                    : "clims-milk not found: download it from github.com/tanathos/cLiMS/releases and run it once";
            }

            Start(program, Arguments(settings.MilkWindow, server, player), failed);
            return null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            CrashLog.Info("clims-milk: " + e.Message);
            return "Could not open the MilkDrop visualizer: " + e.Message;
        }
    }

    public static string[] Arguments(MilkWindowMode mode, string? server, string? player)
    {
        string[] window = mode switch
        {
            MilkWindowMode.Mini => ["--mini"],
            MilkWindowMode.FullScreen => ["--fullscreen"],
            _ => [],
        };
        string[] lms = string.IsNullOrEmpty(server) ? [] : ["--lms", server];
        string[] id = string.IsNullOrEmpty(player) ? [] : ["--player", player];
        return [.. window, .. lms, .. id];
    }

    /// <summary>Whether a window opened from here would be seen: not in an SSH session, or on Linux without a display.</summary>
    public static bool HasScreen(Func<string, string?> variable)
    {
        bool Set(string name) => !string.IsNullOrEmpty(variable(name));
        return OperatingSystem.IsLinux()
            ? Set("DISPLAY") || Set("WAYLAND_DISPLAY")
            : !Set("SSH_CONNECTION") && !Set("SSH_CLIENT") && !Set("SSH_TTY");
    }

    private static Process? Running()
    {
        using var self = Process.GetCurrentProcess();
        Process? found = null;
        foreach (var process in Process.GetProcessesByName(MilkProgram.Name))
        {
            if (found is null && process.SessionId == self.SessionId)
            {
                found = process;
            }
            else
            {
                process.Dispose();
            }
        }

        return found;
    }

    private static void Start(string program, string[] arguments, Action<string> failed)
    {
        // It prints what it does: that must not land on the screen of cLiMS. On Windows it gets a console of its own, without a
        // window. Elsewhere a shell sends it nowhere, and nohup keeps the program open when the terminal closes. Not a pipe: nobody would read it.
        var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? program : "/bin/sh")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(program)!,
        };
        if (!OperatingSystem.IsWindows())
        {
            start.ArgumentList.Add("-c");
            start.ArgumentList.Add("exec nohup \"$0\" \"$@\" </dev/null >/dev/null 2>&1");
            start.ArgumentList.Add(program);
        }

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var process = new Process { StartInfo = start, EnableRaisingEvents = true };
        process.Exited += (_, _) =>
        {
            var code = process.ExitCode;
            process.Dispose();
            if (code != 0)
            {
                CrashLog.Info($"clims-milk ended with code {code} ({program})");
                try
                {
                    failed("The MilkDrop visualizer stopped with an error: run clims-milk in a terminal to see it");
                }
                catch (Exception e)
                {
                    // The window that asked may be gone (another server, quitting). On this thread it would end cLiMS.
                    CrashLog.Write(e);
                }
            }
        };
        process.Start();
        CrashLog.Info($"clims-milk started ({program})");
    }

    /// <summary>False when it has no window yet.</summary>
    private static bool BringToFront(nint window)
    {
        if (window == 0)
        {
            return false;
        }

        if (IsIconic(window))
        {
            ShowWindow(window, Restore);
        }

        if (!SetForegroundWindow(window) && (GetWindowLong(window, ExtendedStyle) & TopMostStyle) == 0)
        {
            // Windows may refuse to hand over the keyboard, but the window can still be put above the others.
            SetWindowPos(window, TopMost, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
            SetWindowPos(window, NotTopMost, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
        }

        return true;
    }

    private const int Restore = 9;
    private const int ExtendedStyle = -20;
    private const int TopMostStyle = 8;
    private const uint NoSize = 1;
    private const uint NoMove = 2;
    private const uint NoActivate = 0x10;
    private static readonly nint TopMost = -1;
    private static readonly nint NotTopMost = -2;

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
