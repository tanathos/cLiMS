namespace Clims.Lms.Tests;

public class PlayerLocatorTests
{
    private static readonly Uri Server = new("http://nas.lan:9000/");

    [Theory]
    [InlineData("192.168.1.20:57296", "192.168.1.20")]
    [InlineData("192.168.1.20", "192.168.1.20")]
    [InlineData("[::ffff:192.168.1.20]:57296", "192.168.1.20")]
    [InlineData("127.0.0.1:40000", "nas.lan")] // the player runs on the server's own machine
    [InlineData("[::1]:40000", "nas.lan")]
    [InlineData("0.0.0.0:0", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("somewhere", null)]
    public void The_address_of_a_player(string? ip, string? expected) =>
        Assert.Equal(expected, PlayerLocator.AddressOf(ip, Server));

    [Fact]
    public async Task The_chosen_player_is_located_else_the_one_cLiMS_would_pick()
    {
        const string players = """
            {"count":3,"players_loop":[
              {"playerid":"web","ip":"10.0.0.1:1","connected":1,"isplayer":0},
              {"playerid":"aa:bb","ip":"10.0.0.2:2","connected":1,"isplayer":1},
              {"playerid":"cc:dd","ip":"10.0.0.3:3","connected":1,"isplayer":1}]}
            """;
        string? chosen = null;
        var client = TestClient.Create(new FakeHandler(_ => FakeHandler.Result(players)));
        var locator = new PlayerLocator(client.Server, Server, () => chosen);

        Assert.Equal("10.0.0.2", await locator.LocateAsync(CancellationToken.None));
        chosen = "CC:DD";
        Assert.Equal("10.0.0.3", await locator.LocateAsync(CancellationToken.None));
        chosen = "gone";
        Assert.Null(await locator.LocateAsync(CancellationToken.None));
    }
}
