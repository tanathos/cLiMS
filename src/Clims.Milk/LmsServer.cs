using System.Net;
using Clims.Lms;

namespace Clims.Milk;

/// <summary>The LMS server to ask what is playing, as the cLiMS settings keep it.</summary>
/// <param name="Url">Its address, e.g. <c>http://192.168.1.20:9000/</c>.</param>
/// <param name="User">The login name when the server asks for one, else null.</param>
/// <param name="ProtectedPassword">The password as cLiMS saved it (protected with the Windows user), or null.</param>
/// <param name="PlayerId">The player chosen in cLiMS, or null; the MAC vismux reports is used first.</param>
internal sealed record LmsServer(Uri Url, string? User, string? ProtectedPassword, string? PlayerId)
{
    public NetworkCredential? Credentials() => User is { } user ? new NetworkCredential(user, SecretStore.Unprotect(ProtectedPassword) ?? "") : null;

    public LmsClient CreateClient() => new(new LmsClientOptions { BaseUri = Url, Credentials = Credentials(), Timeout = TimeSpan.FromSeconds(5) });
}
