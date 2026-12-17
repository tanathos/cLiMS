using System.Net;

namespace Clims.Lms;

/// <summary>
/// Finds the address of a player on the network, as the server knows it: for what runs next to the player itself, such as vismux,
/// and not on the server.
/// </summary>
public sealed class PlayerLocator
{
    private readonly IServerApi _server;
    private readonly Uri _serverUri;
    private readonly Func<string?> _playerId;

    /// <param name="server">The server to ask.</param>
    /// <param name="serverUri">Its address: also that of a player on the same machine, which the server only sees as 127.0.0.1.</param>
    /// <param name="playerId">The player in use, read at each call; null: the one <see cref="Pick"/> chooses.</param>
    public PlayerLocator(IServerApi server, Uri serverUri, Func<string?> playerId)
    {
        _server = server;
        _serverUri = serverUri;
        _playerId = playerId;
    }

    /// <summary>The player to use when none was chosen: the first connected hardware player, else any connected one, else any.</summary>
    public static PlayerInfo? Pick(IReadOnlyList<PlayerInfo> players) =>
        players.FirstOrDefault(p => p.IsConnected && p.IsHardwarePlayer)
        ?? players.FirstOrDefault(p => p.IsConnected)
        ?? players.FirstOrDefault();

    /// <summary>The address (without a port) of a player from its <see cref="PlayerInfo.Ip"/>; null when there is none.</summary>
    public static string? AddressOf(string? ip, Uri server)
    {
        if (string.IsNullOrWhiteSpace(ip) || !IPEndPoint.TryParse(ip.Trim(), out var end))
        {
            return null;
        }

        var address = end.Address.IsIPv4MappedToIPv6 ? end.Address.MapToIPv4() : end.Address;
        return IPAddress.IsLoopback(address) ? server.Host
            : address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ? null
            : address.ToString();
    }

    /// <summary>The address of the player now; null when the server does not know it.</summary>
    public async Task<string?> LocateAsync(CancellationToken cancellationToken)
    {
        var players = await _server.GetPlayersAsync(cancellationToken).ConfigureAwait(false);
        var player = _playerId() is { Length: > 0 } id
            ? players.FirstOrDefault(p => string.Equals(p.PlayerId, id, StringComparison.OrdinalIgnoreCase))
            : Pick(players);
        return AddressOf(player?.Ip, _serverUri);
    }
}
