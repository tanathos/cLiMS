namespace Clims.Milk.Tests;

/// <summary>Never answers; only a cancel ends the request.</summary>
internal sealed class StalledServer : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Unreachable.");
    }
}
