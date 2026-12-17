using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Clims.Visualizer;

/// <summary>
/// Subscribes to the vismux source on the player and keeps the latest spectrum bands. Runs on its own thread, retries forever
/// (the player may be off, or vismux not started yet) and never throws to the caller. Where nothing answers it
/// asks less and less often, since most players do not run vismux.
/// </summary>
public sealed class VismuxClient : IVisualSource, IDisposable
{
    private const int FramesPerSecond = 30;
    private static readonly TimeSpan Fresh = TimeSpan.FromMilliseconds(1500);

    private static readonly TimeSpan Silence = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LastRetry = TimeSpan.FromSeconds(30);

    private readonly Func<CancellationToken, Task<string?>> _locate;
    private readonly int _port;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _run;
    private readonly Action<string>? _log;
    private readonly object _gate = new();
    private readonly float[] _pending = new float[LiveSpectrum.Bands];
    private readonly float[] _pendingChroma = new float[Chromagram.Notes];
    private float _pendingBeat;
    private long _lastFrameTicks;
    private volatile bool _lastRunning;
    private volatile bool _heard;
    private volatile bool _found;
    private volatile string? _host;
    private bool _answered; // by the session now running
    private string? _said;

    /// <param name="host">Address or name of the player running vismux.</param>
    /// <param name="port">The vismux port (23483 unless started with <c>--port</c>).</param>
    /// <param name="log">Told what happens (subscribed, first samples, errors), since the client otherwise fails silently.</param>
    public VismuxClient(string host, int port = VismuxProtocol.DefaultPort, Action<string>? log = null)
        : this(_ => Task.FromResult<string?>(host), port, log)
    {
    }

    /// <param name="locate">Finds the address of the player, asked again at each try; null while it is not known.</param>
    /// <param name="port">The vismux port.</param>
    /// <param name="log">As in the other constructor.</param>
    public VismuxClient(Func<CancellationToken, Task<string?>> locate, int port = VismuxProtocol.DefaultPort, Action<string>? log = null)
    {
        _locate = locate;
        _port = port;
        _log = log;
        _run = Task.Run(() => RunAsync(_stop.Token));
    }

    /// <summary>
    /// The new samples of each delta datagram while the player plays: interleaved channels (Squeezelite: stereo, LRLR) and the
    /// sample rate. Raised on the receive thread, as they arrive; full frames (a resync of the whole ring) are not new sound and
    /// are left out. For a visualizer that does its own analysis (MilkDrop).
    /// </summary>
    public event Action<short[], int>? SamplesReceived;

    /// <summary>
    /// The MAC address of the player the samples come from, as vismux names it when it accepts the subscription (the LMS player
    /// id); null until then. Lets a visualizer ask LMS what that very player is playing.
    /// </summary>
    public string? PlayerMac { get; private set; }

    /// <summary>The address of the player last tried; null until it is known.</summary>
    public string? Host => _host;

    public bool IsFound => _found;

    public int Bands => LiveSpectrum.Bands;

    public VisualState State
    {
        get
        {
            if (!_heard)
            {
                return VisualState.Offline;
            }

            var age = Stopwatch.GetElapsedTime(Interlocked.Read(ref _lastFrameTicks));
            if (!_lastRunning)
            {
                return VisualState.Paused; // a paused source sends one silent frame and then nothing
            }

            return age < Fresh ? VisualState.Live : VisualState.Offline;
        }
    }

    public bool TakeBands(float[] bands)
    {
        if (State != VisualState.Live || bands.Length < Bands)
        {
            return false;
        }

        lock (_gate)
        {
            Array.Copy(_pending, bands, Bands);
            Array.Clear(_pending);
        }

        return true;
    }

    public bool TakeChroma(float[] chroma)
    {
        if (State != VisualState.Live || chroma.Length < Chromagram.Notes)
        {
            return false;
        }

        lock (_gate)
        {
            Array.Copy(_pendingChroma, chroma, Chromagram.Notes);
            Array.Clear(_pendingChroma);
        }

        return true;
    }

    public float TakeBeat()
    {
        if (State != VisualState.Live)
        {
            return 0;
        }

        lock (_gate)
        {
            var beat = _pendingBeat;
            _pendingBeat = 0;
            return beat;
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        try
        {
            _run.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }

        _stop.Dispose();
    }

    private async Task RunAsync(CancellationToken stop)
    {
        var retry = FirstRetry;
        while (!stop.IsCancellationRequested)
        {
            _answered = false;
            try
            {
                await SessionAsync(stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                // Unreachable name, network down, socket closed under us, or a bug: say so, wait and subscribe again.
                Say($"{e.GetType().Name}: {e.Message}");
            }

            _heard = false;
            _found = _answered;
            if (_answered)
            {
                retry = FirstRetry; // a paused player goes quiet too: be there when it plays again
            }

            try
            {
                await Task.Delay(retry, stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!_answered)
            {
                retry = retry * 2 < LastRetry ? retry * 2 : LastRetry;
            }
        }
    }

    /// <summary>Logs what happens, once: the tries go on for as long as the program runs.</summary>
    private void Say(string what)
    {
        if (what != _said)
        {
            _said = what;
            _log?.Invoke("Visualizer: " + what);
        }
    }

    private async Task SessionAsync(CancellationToken stop)
    {
        if (await _locate(stop).ConfigureAwait(false) is not { Length: > 0 } host)
        {
            Say("the address of the player is not known yet");
            return;
        }

        if (host != _host)
        {
            _host = host;
            Say($"looking for vismux at {host}:{_port}");
        }

        var addresses = await Dns.GetHostAddressesAsync(host, stop).ConfigureAwait(false);
        var address = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? throw new SocketException((int)SocketError.HostNotFound);
        var remote = new IPEndPoint(address, _port);
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
        udp.Client.ReceiveBufferSize = 1 << 20;

        // The source only streams to clients it heard from in the last 2 s.
        var request = VismuxProtocol.BuildRequest();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var keepAlive = Task.Run(async () =>
        {
            try
            {
                while (!linked.IsCancellationRequested)
                {
                    udp.Client.SendTo(request, remote);
                    await Task.Delay(1000, linked.Token).ConfigureAwait(false);
                }
            }
            catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
            {
            }
        }, linked.Token);

        var ring = new SampleRing();
        var spectrum = new LiveSpectrum();
        var levels = new float[LiveSpectrum.Bands];
        var chromagram = new Chromagram();
        var chroma = new float[Chromagram.Notes];
        var onsets = new OnsetDetector();
        var clock = Stopwatch.StartNew();
        var lastAnalysis = TimeSpan.FromSeconds(-1); // not MinValue: the subtraction below would overflow
        var lastAnswer = TimeSpan.Zero;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                using var silence = CancellationTokenSource.CreateLinkedTokenSource(stop);
                var quiet = Silence - (clock.Elapsed - lastAnswer);
                silence.CancelAfter(quiet > TimeSpan.Zero ? quiet : TimeSpan.Zero);
                UdpReceiveResult result;
                try
                {
                    result = await udp.ReceiveAsync(silence.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!stop.IsCancellationRequested)
                {
                    if (!_answered)
                    {
                        Say($"no answer from vismux at {host}:{_port}, trying again from time to time");
                    }

                    return; // ten seconds of nothing: find the player again and resubscribe
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset)
                {
                    continue; // ICMP "port unreachable" from an earlier send: vismux is not there (yet). No answer either: the silence goes on
                }

                if (VismuxProtocol.TryParseSubAck(result.Buffer) is { Length: > 0 } mac)
                {
                    PlayerMac = mac;
                    _answered = true;
                    lastAnswer = clock.Elapsed;
                    continue;
                }

                if (!VismuxProtocol.TryParseData(result.Buffer, out var frame) || frame is null)
                {
                    continue;
                }

                _answered = true;
                _found = true;
                lastAnswer = clock.Elapsed;
                Say($"receiving from {host}");

                ring.Apply(frame);
                if (frame is { IsFull: false, Running: true, Samples.Length: > 0 })
                {
                    SamplesReceived?.Invoke(frame.Samples, (int)frame.Rate);
                }

                Interlocked.Exchange(ref _lastFrameTicks, Stopwatch.GetTimestamp());
                _lastRunning = frame.Running;
                _heard = true;

                // Every datagram, not only 30 times a second: a hit is over in a few milliseconds.
                var hit = onsets.Advance(ring, frame.BufIndex, frame.BufSize, frame.Rate);
                if (hit > 0 && frame.Running)
                {
                    lock (_gate)
                    {
                        _pendingBeat = Math.Max(_pendingBeat, hit);
                    }
                }

                if (!frame.Running || clock.Elapsed - lastAnalysis < TimeSpan.FromSeconds(1.0 / FramesPerSecond))
                {
                    continue;
                }

                lastAnalysis = clock.Elapsed;
                var banded = spectrum.Analyze(ring, frame.BufIndex, frame.Rate, levels);
                var pitched = chromagram.Analyze(ring, frame.BufIndex, frame.Rate, chroma);
                lock (_gate)
                {
                    for (var b = 0; b < LiveSpectrum.Bands && banded; b++)
                    {
                        _pending[b] = Math.Max(_pending[b], levels[b]);
                    }

                    for (var p = 0; p < Chromagram.Notes && pitched; p++)
                    {
                        _pendingChroma[p] = Math.Max(_pendingChroma[p], chroma[p]);
                    }
                }
            }
        }
        finally
        {
            linked.Cancel();
            await keepAlive.ConfigureAwait(false);
        }
    }
}
