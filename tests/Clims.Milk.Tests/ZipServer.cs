using System.IO.Compression;
using System.Net;

namespace Clims.Milk.Tests;

/// <summary>Answers each address with a zip of the named files, or 404 for an address it does not know.</summary>
internal sealed class ZipServer(Dictionary<string, string[]> zips) : HttpMessageHandler
{
    public List<string> Asked { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        Asked.Add(url);
        if (!zips.TryGetValue(url, out var files))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                using var writer = new StreamWriter(zip.CreateEntry(file).Open());
                writer.Write(file);
            }
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes.ToArray()) });
    }
}
