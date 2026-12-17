using System.Net;
using Clims.Lms;
using StbImageSharp;

namespace Clims.Milk;

/// <summary>
/// Asks LMS every second what the player plays and, when the track changes, fetches its cover. Runs on its own thread and never
/// throws: an unreachable server only means no card. The render thread takes the newest track with <see cref="TryTake"/>.
/// </summary>
internal sealed class TrackWatcher : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly LmsClient _lms;
    private readonly HttpClient _http;
    private readonly Func<string?> _playerId;
    private readonly Action<string> _log;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _run;
    private Tuple<NowPlaying, CoverImage?>? _pending; // a class, for Interlocked.Exchange

    /// <param name="playerId">The player to ask about, read at each poll (the MAC vismux reports arrives a moment after the start).</param>
    public TrackWatcher(LmsServer server, Func<string?> playerId, Action<string> log)
    {
        var credentials = server.User is { } user ? new NetworkCredential(user, SecretStore.Unprotect(server.ProtectedPassword) ?? "") : null;
        _lms = new LmsClient(new LmsClientOptions { BaseUri = server.Url, Credentials = credentials, Timeout = TimeSpan.FromSeconds(5) });
        _http = new HttpClient(new HttpClientHandler { Credentials = credentials, PreAuthenticate = credentials is not null }) { Timeout = TimeSpan.FromSeconds(5) };
        _playerId = playerId;
        _log = log;
        _run = Task.Run(() => RunAsync(server.Url, _stop.Token));
    }

    /// <summary>The track that started since the last call, with its cover when there is one; false when nothing changed.</summary>
    public bool TryTake(out NowPlaying track, out CoverImage? cover)
    {
        var pending = Interlocked.Exchange(ref _pending, null);
        (track, cover) = pending is { } p ? (p.Item1, p.Item2) : (null!, null);
        return pending is not null;
    }

    private async Task RunAsync(Uri server, CancellationToken stop)
    {
        string? lastKey = null;
        var reported = false;
        using var timer = new PeriodicTimer(Interval);
        do
        {
            if (_playerId() is not { Length: > 0 } player)
            {
                continue;
            }

            try
            {
                var status = await _lms.Player.GetStatusAsync(player, null, 1, TrackTags.List, stop).ConfigureAwait(false);
                if (!reported)
                {
                    _log($"Track info: asking {server} about {player}");
                    reported = true;
                }

                if (NowPlaying.From(status.CurrentTrack, server) is not { } now || now.Key == lastKey)
                {
                    continue;
                }

                lastKey = now.Key;
                var cover = now.Cover is { } uri ? await FetchCoverAsync(uri, stop).ConfigureAwait(false) : null;
                Interlocked.Exchange(ref _pending, Tuple.Create(now, cover));
            }
            catch (Exception e) when (e is LmsException or HttpRequestException or TaskCanceledException or System.Text.Json.JsonException && !stop.IsCancellationRequested)
            {
                // The server is away for a moment: try again at the next tick.
            }
        }
        while (await WaitAsync(timer, stop).ConfigureAwait(false));
    }

    private async Task<CoverImage?> FetchCoverAsync(Uri uri, CancellationToken stop)
    {
        try
        {
            var bytes = await _http.GetByteArrayAsync(uri, stop).ConfigureAwait(false);
            var image = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlueAlpha);
            return new CoverImage(image.Data, image.Width, image.Height);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException or ArgumentException && !stop.IsCancellationRequested)
        {
            return null; // no cover: the card shows the text alone
        }
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stop)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _run.Wait(2000); } catch (AggregateException) { }
        _stop.Dispose();
        _http.Dispose();
        _lms.Dispose();
    }
}
