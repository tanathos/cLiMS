using Clims.Tui.Settings;
using Clims.Tui.Ui;

namespace Clims.Tui.Tests;

public class MilkLauncherTests
{
    [Theory]
    [InlineData(MilkWindowMode.Normal, "")]
    [InlineData(MilkWindowMode.Mini, "--mini")]
    [InlineData(MilkWindowMode.FullScreen, "--fullscreen")]
    public void The_way_it_opens_is_an_option_of_the_program(MilkWindowMode mode, string expected) =>
        Assert.Equal(expected, string.Join(' ', MilkLauncher.Arguments(mode)));

    [Fact]
    public void A_remote_session_has_no_screen()
    {
        var local = new Dictionary<string, string> { ["DISPLAY"] = ":0" };
        var remote = new Dictionary<string, string> { ["SSH_CONNECTION"] = "10.0.0.2 50000 10.0.0.1 22" };

        Assert.True(MilkLauncher.HasScreen(local.GetValueOrDefault));
        Assert.False(MilkLauncher.HasScreen(remote.GetValueOrDefault));
    }
}
