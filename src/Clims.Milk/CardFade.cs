namespace Clims.Milk;

/// <summary>How a card comes and goes: it fades in over half a second, stays, and fades out over the last second and a bit.</summary>
internal static class CardFade
{
    public static readonly TimeSpan Shown = TimeSpan.FromSeconds(8);
    private const double FadeIn = 0.5;
    private const double FadeOut = 1.2;

    /// <summary>The card's opacity (0 to 1) <paramref name="since"/> it was shown; 0 before and after.</summary>
    public static float Alpha(TimeSpan since)
    {
        var t = since.TotalSeconds;
        var end = Shown.TotalSeconds;
        return t < 0 || t >= end ? 0f
            : t < FadeIn ? (float)(t / FadeIn)
            : t > end - FadeOut ? (float)((end - t) / FadeOut)
            : 1f;
    }
}
