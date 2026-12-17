using System.IO.Compression;

namespace Clims.Milk;

/// <summary>
/// Fetches the presets and their textures from the projectM project on GitHub into the milk folder. Each pack is unpacked aside and
/// moved into place whole, so a failed or cancelled download leaves nothing half done. A pack that is already there is kept.
/// </summary>
internal sealed class PresetDownload : IDisposable
{
    /// <summary>About what <see cref="Packs"/> weigh: GitHub does not announce the size of these zips.</summary>
    public const long ExpectedBytes = 36_300_000;

    /// <summary>The textures first: once there are presets, everything is there.</summary>
    public static readonly IReadOnlyList<PresetPack> Packs =
    [
        new("https://codeload.github.com/projectM-visualizer/presets-milkdrop-texture-pack/zip/6368812f27bc747b517218fbf89d21d59afce4d9", "textures", "textures"),
        new("https://codeload.github.com/projectM-visualizer/presets-cream-of-the-crop/zip/0180df21f5e0bd39b9060cc5de420ed2f1f9e509", "", "presets/cream-of-the-crop"),
    ];

    private readonly HttpClient _http;
    private readonly string _folder;
    private readonly IReadOnlyList<PresetPack> _packs;
    private CancellationTokenSource? _cancel;
    private Task _work = Task.CompletedTask;
    private long _received;
    private volatile PresetDownloadState _state;
    private volatile string _error = "";

    /// <param name="folder">The milk folder.</param>
    public PresetDownload(HttpClient http, string folder, IReadOnlyList<PresetPack> packs)
    {
        (_http, _folder, _packs) = (http, folder, packs);
    }

    public PresetDownloadState State => _state;

    public bool IsRunning => _state is PresetDownloadState.Downloading or PresetDownloadState.Unpacking;

    /// <summary>Bytes fetched so far.</summary>
    public long Received => Interlocked.Read(ref _received);

    /// <summary>Why it failed.</summary>
    public string Error => _error;

    /// <summary>Starts (again, after a failure or a cancel) in the background; the task never fails, <see cref="State"/> tells the end.</summary>
    public Task Start()
    {
        if (IsRunning)
        {
            return _work;
        }

        _cancel?.Dispose();
        _cancel = new CancellationTokenSource();
        Interlocked.Exchange(ref _received, 0);
        _state = PresetDownloadState.Downloading;
        var token = _cancel.Token;
        return _work = Task.Run(() => RunAsync(token), CancellationToken.None);
    }

    /// <summary>Stops a running download and waits for its files to be cleaned up; the state goes back to idle.</summary>
    public void Cancel()
    {
        _cancel?.Cancel();
        _work.Wait(TimeSpan.FromSeconds(10));
    }

    public void Dispose()
    {
        Cancel();
        _cancel?.Dispose();
        _http.Dispose();
    }

    private async Task RunAsync(CancellationToken cancel)
    {
        var staging = Path.Combine(_folder, "download");
        var end = PresetDownloadState.Done;
        try
        {
            Delete(staging);
            foreach (var pack in _packs)
            {
                var target = Path.GetFullPath(Path.Combine(_folder, pack.Target));
                if (Directory.Exists(target) && Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories).Any())
                {
                    continue;
                }

                await FetchAsync(pack, staging, target, cancel);
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            end = PresetDownloadState.Idle;
        }
        catch (Exception e)
        {
            // Whatever went wrong (network, disk, a broken zip), the panel says it and offers to try again.
            _error = e.Message;
            end = PresetDownloadState.Failed;
        }

        try
        {
            Delete(staging);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Something still reads a file there: the next download clears it.
        }

        _state = end;
    }

    private async Task FetchAsync(PresetPack pack, string staging, string target, CancellationToken cancel)
    {
        _state = PresetDownloadState.Downloading;
        Directory.CreateDirectory(staging);
        var zip = Path.Combine(staging, "pack.zip");
        using (var response = await _http.GetAsync(pack.Url, HttpCompletionOption.ResponseHeadersRead, cancel))
        {
            response.EnsureSuccessStatusCode();
            await using var from = await response.Content.ReadAsStreamAsync(cancel);
            await using var to = File.Create(zip);
            var buffer = new byte[81920];
            int read;
            while ((read = await from.ReadAsync(buffer, cancel)) > 0)
            {
                await to.WriteAsync(buffer.AsMemory(0, read), cancel);
                Interlocked.Add(ref _received, read);
            }
        }

        _state = PresetDownloadState.Unpacking;
        var unpacked = Path.Combine(staging, "files");
        await ZipFile.ExtractToDirectoryAsync(zip, unpacked, cancel);
        if (Directory.GetDirectories(unpacked) is not [var top])
        {
            throw new InvalidDataException("The downloaded zip is not laid out as expected.");
        }

        Delete(target);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        await MoveAsync(Path.Combine(top, pack.Inner), target, cancel);
        Delete(staging);
    }

    /// <summary>A virus scanner may still hold one of the thousands of new files, which blocks the move for a moment.</summary>
    private static async Task MoveAsync(string from, string to, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(from, to);
                return;
            }
            catch (Exception e) when (attempt < 10 && e is UnauthorizedAccessException or (IOException and not DirectoryNotFoundException))
            {
                await Task.Delay(500, cancel);
            }
        }
    }

    private static void Delete(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
