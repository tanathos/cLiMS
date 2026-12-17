using Clims.Milk;

namespace Clims.Milk.Tests;

public class SampleQueueTests
{
    [Fact]
    public void A_block_is_cut_into_pieces_projectM_accepts()
    {
        Assert.Equal(new[] { (0, 576), (576, 576), (1152, 48) }, SampleQueue.Pieces(1200, 576));
        Assert.Equal(new[] { (0, 10) }, SampleQueue.Pieces(10, 576));
        Assert.Empty(SampleQueue.Pieces(0, 576));
    }

    [Fact]
    public void Draining_hands_over_every_block_in_order_with_offsets_in_samples()
    {
        var queue = new SampleQueue();
        queue.Add([1, 2, 3, 4, 5, 6], 48000); // three stereo frames
        queue.Add([7, 8], 48000);
        var fed = new List<(short First, int Offset, int Frames)>();

        queue.Drain(2, (block, offset, frames) => fed.Add((block[offset], offset, frames)));

        Assert.Equal(new[] { ((short)1, 0, 2), ((short)5, 4, 1), ((short)7, 0, 1) }, fed);
        Assert.Equal(48000, queue.Rate);

        fed.Clear();
        queue.Drain(2, (block, offset, frames) => fed.Add((block[offset], offset, frames)));
        Assert.Empty(fed);
    }

    [Fact]
    public void Sound_piling_up_while_nothing_draws_is_dropped_oldest_first()
    {
        var queue = new SampleQueue();
        for (short i = 0; i < 150; i++)
        {
            queue.Add([i, i], 48000);
        }

        var firsts = new List<short>();
        queue.Drain(576, (block, offset, _) => firsts.Add(block[offset]));

        Assert.Equal(100, firsts.Count);
        Assert.Equal(50, firsts[0]);
        Assert.Equal(149, firsts[^1]);
    }
}
