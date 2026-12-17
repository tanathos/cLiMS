namespace Clims.Milk.Tests;

public sealed class PresetDownloadTests : IDisposable
{
    private const string TexturesUrl = "http://test/textures";
    private const string PresetsUrl = "http://test/presets";
    private static readonly PresetPack[] Packs = [new(TexturesUrl, "textures", "textures"), new(PresetsUrl, "", "presets/pack")];
    private readonly string _folder = Directory.CreateTempSubdirectory("clims-milk-test-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Packs_land_in_their_folders_without_the_folder_of_the_zip()
    {
        using var download = new PresetDownload(new HttpClient(new ZipServer(Zips())), _folder, Packs);

        await download.Start();

        Assert.Equal(PresetDownloadState.Done, download.State);
        Assert.Equal(["presets/pack/Dancer/one.milk", "textures/clouds.jpg"], Files());
        Assert.True(download.Received > 0);
        Assert.False(Directory.Exists(Path.Combine(_folder, "download")));
    }

    [Fact]
    public async Task A_failure_keeps_the_finished_pack_and_a_retry_fetches_only_the_other()
    {
        var zips = Zips();
        zips.Remove(PresetsUrl);
        var server = new ZipServer(zips);
        using var download = new PresetDownload(new HttpClient(server), _folder, Packs);

        await download.Start();
        Assert.Equal(PresetDownloadState.Failed, download.State);
        Assert.Contains("404", download.Error);
        Assert.Equal(["textures/clouds.jpg"], Files());

        zips[PresetsUrl] = Zips()[PresetsUrl];
        await download.Start();
        Assert.Equal(PresetDownloadState.Done, download.State);
        Assert.Equal([TexturesUrl, PresetsUrl, PresetsUrl], server.Asked);
    }

    [Fact]
    public async Task A_zip_that_climbs_out_of_its_folder_is_refused()
    {
        var zips = Zips();
        zips[PresetsUrl] = ["pack-1/one.milk", "../../evil.milk"];
        using var download = new PresetDownload(new HttpClient(new ZipServer(zips)), _folder, Packs);

        await download.Start();

        Assert.Equal(PresetDownloadState.Failed, download.State);
        Assert.Equal(["textures/clouds.jpg"], Files());
    }

    [Fact]
    public void Cancelling_goes_back_to_idle_and_leaves_nothing()
    {
        using var download = new PresetDownload(new HttpClient(new StalledServer()), _folder, Packs);

        download.Start();
        Assert.True(download.IsRunning);
        download.Cancel();

        Assert.Equal(PresetDownloadState.Idle, download.State);
        Assert.Empty(Files());
    }

    private static Dictionary<string, string[]> Zips() => new()
    {
        [TexturesUrl] = ["textures-1/README.md", "textures-1/textures/clouds.jpg"],
        [PresetsUrl] = ["pack-1/Dancer/one.milk"],
    };

    private string[] Files() => Directory.GetFiles(_folder, "*", SearchOption.AllDirectories)
        .Select(f => Path.GetRelativePath(_folder, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToArray();
}
