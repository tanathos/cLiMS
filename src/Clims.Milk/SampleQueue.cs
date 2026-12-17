using System.Collections.Concurrent;

namespace Clims.Milk;

/// <summary>
/// The samples between the receive thread (vismux) and the render thread (projectM): queued as they arrive, handed over before
/// each frame in pieces projectM accepts. Stereo, interleaved (LRLR).
/// </summary>
internal sealed class SampleQueue
{
    // About two seconds at 48 kHz in 20 ms datagrams: if frames stop (a minimised window), older sound is dropped, not piled up.
    private const int MaxBlocks = 100;

    private readonly ConcurrentQueue<short[]> _blocks = new();

    /// <summary>The newest sample rate, 0 before any sound.</summary>
    public int Rate { get; private set; }

    /// <summary>When the last block arrived (UTC), or null before any.</summary>
    public DateTime? LastArrival { get; private set; }

    public void Add(short[] samples, int rate)
    {
        _blocks.Enqueue(samples);
        (Rate, LastArrival) = (rate, DateTime.UtcNow);
        while (_blocks.Count > MaxBlocks && _blocks.TryDequeue(out _))
        {
        }
    }

    /// <summary>Hands every queued block to <paramref name="feed"/> as (offset in samples, frames per channel), each at most <paramref name="maxFrames"/>.</summary>
    public void Drain(int maxFrames, Action<short[], int, int> feed)
    {
        while (_blocks.TryDequeue(out var block))
        {
            foreach (var (offset, frames) in Pieces(block.Length / 2, maxFrames))
            {
                feed(block, offset * 2, frames);
            }
        }
    }

    /// <summary>Cuts <paramref name="frames"/> stereo frames into pieces of at most <paramref name="max"/>: (first frame, frame count).</summary>
    public static IEnumerable<(int Start, int Count)> Pieces(int frames, int max)
    {
        max = Math.Max(1, max);
        for (var start = 0; start < frames; start += max)
        {
            yield return (start, Math.Min(max, frames - start));
        }
    }
}
