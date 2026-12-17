namespace Clims.Milk;

/// <summary>One preset of the playlist, as the preset list shows it.</summary>
/// <param name="Index">Its position in projectM's playlist (what <c>projectm_playlist_set_position</c> takes).</param>
/// <param name="Name">The file name without <c>.milk</c>.</param>
/// <param name="Folder">The folder under the preset root, with <c>/</c> between levels; empty at the root.</param>
/// <param name="Path">The file under the preset root, with <c>/</c> between levels: what the favorites are saved by.</param>
internal sealed record PresetEntry(int Index, string Name, string Folder, string Path);
