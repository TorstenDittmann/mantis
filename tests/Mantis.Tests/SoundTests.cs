using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public class SoundTests
{
    [Fact]
    public void FeedbackIsRepeatableAndFadesToSilence()
    {
        var clip = SoundClip.Sweep(100, 440, 700, .5f);
        Assert.Equal(SoundClip.SampleRate / 10, clip.Samples.Length);
        Assert.Equal(0, clip.Samples[0]);
        Assert.Equal(0, clip.Samples[^1]);
        Assert.Contains(clip.Samples, s => s > .01f);
        Assert.Equal(clip.Samples, SoundClip.Sweep(100, 440, 700, .5f).Samples);
        Assert.Equal(clip.Samples.Length * 3, SoundClip.Notes(100, 440, 660, 880).Samples.Length);
    }

    [Fact]
    public void InvalidAudioIsRejectedBeforePlayback()
    {
        Assert.Throws<ArgumentException>(() => new SoundClip([float.NaN]));
        Assert.Throws<ArgumentException>(() => new SoundClip([2f]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundClip.Sweep(0, 220, 440));
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundClip.Sweep(100, 220, float.NaN));
    }
}
