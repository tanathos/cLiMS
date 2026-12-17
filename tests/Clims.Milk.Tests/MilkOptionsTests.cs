using Clims.Milk;

namespace Clims.Milk.Tests;

public class MilkOptionsTests
{
    private const string Settings = """{"UI":{"Visualizer":{"Host":" 192.168.1.20 ","Style":"Slim","Port":23999}}}""";

    [Fact]
    public void The_player_comes_from_the_cLiMS_settings()
    {
        var options = MilkOptions.Parse([], Settings);

        Assert.Equal(("192.168.1.20", 23999), (options.Host, options.Port));
        Assert.Equal(30, options.PresetSeconds);
        Assert.True(options.Shuffle);
        Assert.False(options.FullScreen);
        Assert.False(options.Mini);
    }

    [Fact]
    public void The_command_line_wins_over_the_settings()
    {
        var options = MilkOptions.Parse(["--host", "player.lan", "--port", "1234", "--seconds", "12.5", "--ordered", "--fullscreen", "--mini", "--presets", @"D:\milk"], Settings);

        Assert.Equal(("player.lan", 1234, 12.5), (options.Host, options.Port, options.PresetSeconds));
        Assert.False(options.Shuffle);
        Assert.True(options.FullScreen);
        Assert.True(options.Mini);
        Assert.Equal(@"D:\milk", options.Presets);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"UI":{"Visualizer":{"Host":""}}}""")]
    [InlineData("""{"Servers":[]}""")]
    public void No_player_without_one_in_the_settings_or_on_the_command_line(string? settings)
    {
        var options = MilkOptions.Parse([], settings);

        Assert.Null(options.Host);
        Assert.Equal(MilkOptions.DefaultPort, options.Port);
    }

    [Fact]
    public void A_bad_number_falls_back_on_the_default()
    {
        var options = MilkOptions.Parse(["--seconds", "soon", "--port", "x"], null);

        Assert.Equal((30.0, MilkOptions.DefaultPort), (options.PresetSeconds, options.Port));
    }

    [Fact]
    public void The_server_is_the_one_cLiMS_opens_at_start_else_the_first()
    {
        const string servers = """
            {"Servers":[
              {"Url":"http://one:9000/","Uuid":"u1"},
              {"Url":"http://two:9000/","Uuid":"u2","Username":"me","ProtectedPassword":"xyz","PlayerId":"aa:bb"}],
             "Startup":{"Server":"u2"}}
            """;

        Assert.Equal(new LmsServer(new Uri("http://two:9000/"), "me", "xyz", "aa:bb"), MilkOptions.Parse([], servers).Server);
        Assert.Equal(new Uri("http://one:9000/"), MilkOptions.Parse([], servers.Replace("\"u2\"}}", "\"gone\"}}")).Server?.Url);
        Assert.Equal(new Uri("http://lms.lan:9000/"), MilkOptions.Parse(["--lms", "http://lms.lan:9000/"], servers).Server?.Url);
        Assert.Null(MilkOptions.Parse([], Settings).Server);
    }

    [Fact]
    public void Help_is_asked_for()
    {
        Assert.True(MilkOptions.Parse(["--help"], null).Help);
        Assert.False(MilkOptions.Parse([], null).Help);
    }
}
