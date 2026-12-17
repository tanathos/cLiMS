namespace Clims.Milk;

/// <summary>Where a <see cref="PresetDownload"/> is.</summary>
internal enum PresetDownloadState
{
    Idle,
    Downloading,
    Unpacking,
    Done,
    Failed,
}
