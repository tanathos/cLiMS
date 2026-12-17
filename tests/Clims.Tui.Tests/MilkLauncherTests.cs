using Clims.Tui.Settings;
using Clims.Tui.Ui;

namespace Clims.Tui.Tests;

public class MilkLauncherTests
{
    [Theory]
    [InlineData(MilkWindowMode.Normal, null, null, "")]
    [InlineData(MilkWindowMode.Mini, null, null, "--mini")]
    [InlineData(MilkWindowMode.FullScreen, "http://nas:9000/", null, "--fullscreen --lms http://nas:9000/")]
    [InlineData(MilkWindowMode.Normal, "http://nas:9000/", "aa:bb", "--lms http://nas:9000/ --player aa:bb")]
    public void It_opens_the_way_the_settings_say_on_the_server_and_player_in_use(MilkWindowMode mode, string? server, string? player, string expected) =>
        Assert.Equal(expected, string.Join(' ', MilkLauncher.Arguments(mode, server, player)));

    [Fact]
    public void A_remote_session_has_no_screen()
    {
        var local = new Dictionary<string, string> { ["DISPLAY"] = ":0" };
        var remote = new Dictionary<string, string> { ["SSH_CONNECTION"] = "10.0.0.2 50000 10.0.0.1 22" };

        Assert.True(MilkLauncher.HasScreen(local.GetValueOrDefault));
        Assert.False(MilkLauncher.HasScreen(remote.GetValueOrDefault));
    }
}
