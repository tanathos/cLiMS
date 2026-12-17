using Clims.Tui.Ui;

namespace Clims.Tui.Settings;

/// <summary>The "UI.Visualizer" node: the live spectrum fed by vismux on the player.</summary>
public sealed record VisualizerSettings
{
    /// <summary>True: the live spectrum, when vismux runs on the player (next to Squeezelite started with <c>-v</c>).</summary>
    public bool LiveFeed { get; init; } = true;

    /// <summary>Address to look for vismux at, for networks where the server does not know the real one. Empty: where the server says the player is.</summary>
    public string Host { get; init; } = "";

    /// <summary>The spectrum style at start-up. F9 or a click on the spectrum switches it for the session.</summary>
    public SpectrumStyle Style { get; init; } = SpectrumStyle.Bars;

    /// <summary>True: the full-screen album view also shows the waveform or spectrum, above the progress bars and under the lyrics.</summary>
    public bool FullScreen { get; init; }

    /// <summary>True: the spectrum bars rest dimmer and flash on the beat of the music.</summary>
    public bool BeatPulse { get; init; }

    /// <summary>The port vismux listens on.</summary>
    public int Port { get; init; } = 23483;

    /// <summary>How Alt+V opens the MilkDrop visualizer (clims-milk).</summary>
    public MilkWindowMode MilkWindow { get; init; }

    /// <summary>Where clims-milk is (the program or its folder). Empty: it is looked for.</summary>
    public string MilkProgram { get; init; } = "";
}
