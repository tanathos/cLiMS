using System.Net;
using System.Net.Sockets;

namespace Clims.Visualizer.Tests;

public class VismuxClientTests
{
    [Fact]
    public async Task The_new_samples_of_each_delta_reach_SamplesReceived_and_full_frames_and_pauses_do_not()
    {
        // A fake vismux source on this machine: it answers the client's request with a full frame, a paused delta and a delta.
        using var source = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)source.Client.LocalEndPoint!).Port;
        var received = new List<(short[] Samples, int Rate)>();
        using var client = new VismuxClient("127.0.0.1", port);
        client.SamplesReceived += (samples, rate) => { lock (received) { received.Add((samples, rate)); } };

        var request = await source.ReceiveAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Null(client.PlayerMac);
        await source.SendAsync(Datagram.SubAck("b8:27:eb:a9:77:8f"), request.RemoteEndPoint);
        await source.SendAsync(Datagram.Data(1, 4, 0, 48000, true, [9, 9, 9, 9]), request.RemoteEndPoint);
        await source.SendAsync(Datagram.Data(2, 4, 2, 48000, false, [7, 7]), request.RemoteEndPoint);
        await source.SendAsync(Datagram.Data(3, 4, 0, 48000, true, [1, -1]), request.RemoteEndPoint);

        for (var i = 0; i < 200 && received.Count == 0; i++)
        {
            await Task.Delay(10);
        }

        await Task.Delay(50);
        lock (received)
        {
            var only = Assert.Single(received);
            Assert.Equal(new short[] { 1, -1 }, only.Samples);
            Assert.Equal(48000, only.Rate);
        }

        // The subscription's answer names the player, for asking LMS what it plays.
        Assert.Equal("b8:27:eb:a9:77:8f", client.PlayerMac);
        Assert.True(client.IsFound);
        Assert.Equal("127.0.0.1", client.Host);
    }

    [Fact]
    public async Task The_address_is_asked_for_again_until_the_player_is_known()
    {
        using var source = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)source.Client.LocalEndPoint!).Port;
        var asked = 0;
        var log = new List<string>();
        using var client = new VismuxClient(_ => Task.FromResult(++asked == 1 ? null : "127.0.0.1"), port, line => { lock (log) { log.Add(line); } });

        await source.ReceiveAsync().WaitAsync(TimeSpan.FromSeconds(8)); // the second try comes after 3 s
        Assert.Equal(2, asked);
        Assert.False(client.IsFound); // asked, but nothing answered yet
        lock (log)
        {
            Assert.Equal(2, log.Count); // not known yet, then looking for it
        }
    }
}
