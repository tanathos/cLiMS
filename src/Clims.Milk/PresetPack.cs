namespace Clims.Milk;

/// <summary>A folder of files from one commit of a GitHub repository.</summary>
/// <param name="Url">The zip of that commit; everything in it is inside one folder.</param>
/// <param name="Inner">The folder wanted within the repository; empty for all of it.</param>
/// <param name="Target">Where it goes, relative to the milk folder.</param>
internal sealed record PresetPack(string Url, string Inner, string Target);
