namespace Clims.Milk;

/// <summary>A decoded cover, ready for a texture: RGBA bytes, top row first.</summary>
internal sealed record CoverImage(byte[] Rgba, int Width, int Height);
