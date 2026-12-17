using System.Numerics;
using ImGuiNET;

namespace Clims.Milk;

/// <summary>
/// The panel shown when there are no presets: it offers to download them, then shows the progress. Enter (or the button) starts or
/// retries, Esc cancels or closes it; <c>L</c> brings it back.
/// </summary>
internal sealed class PresetOffer(PresetDownload download)
{
    public bool IsOpen { get; private set; }

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;

    /// <summary>Enter: starts the download, unless it runs already.</summary>
    public void Accept() => download.Start();

    /// <summary>Esc: stops a running download, else closes the panel.</summary>
    public void Dismiss()
    {
        if (download.IsRunning)
        {
            download.Cancel();
        }
        else
        {
            Close();
        }
    }

    /// <summary>Draws the panel for this frame, between the ImGui controller's Update and Render.</summary>
    public void Draw()
    {
        if (!IsOpen)
        {
            return;
        }

        var screen = ImGui.GetIO().DisplaySize;
        var width = MathF.Min(screen.X * 0.9f, ImGui.GetFontSize() * 30);
        ImGui.SetNextWindowPos(screen / 2, ImGuiCond.Always, new Vector2(0.5f));
        ImGui.SetNextWindowSize(new Vector2(width, 0));
        ImGui.SetNextWindowBgAlpha(0.92f);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings;
        if (ImGui.Begin("Offer", flags))
        {
            ImGui.PushTextWrapPos(0);
            if (download.IsRunning)
            {
                DrawProgress();
            }
            else
            {
                DrawQuestion();
            }

            ImGui.PopTextWrapPos();
        }

        ImGui.End();
    }

    private void DrawQuestion()
    {
        var failed = download.State == PresetDownloadState.Failed;
        ImGui.TextUnformatted(failed ? "The download failed" : "There are no presets yet");
        ImGui.Spacing();
        ImGui.TextUnformatted(failed
            ? download.Error
            : "Download the Cream of the Crop pack (about 9,800 MilkDrop presets) and its textures from the projectM project on GitHub? It is a 36 MB download and takes about 140 MB on disk.");
        ImGui.Spacing();
        if (ImGui.Button(failed ? "Try again (Enter)" : "Download (Enter)"))
        {
            Accept();
        }

        ImGui.SameLine();
        if (ImGui.Button("Not now (Esc)"))
        {
            Dismiss();
        }
    }

    private void DrawProgress()
    {
        var received = download.Received;
        ImGui.TextUnformatted(download.State == PresetDownloadState.Unpacking ? "Unpacking the presets..." : "Downloading the presets...");
        ImGui.Spacing();
        ImGui.ProgressBar(Math.Clamp(received / (float)PresetDownload.ExpectedBytes, 0, 1), new Vector2(-1, 0), $"{received / 1_000_000} of 36 MB");
        ImGui.Spacing();
        if (ImGui.Button("Cancel (Esc)"))
        {
            Dismiss();
        }
    }
}
