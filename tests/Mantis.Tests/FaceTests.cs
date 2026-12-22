using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class FaceTests
{
    private const float Tick = 1 / 60f;

    private static SkinnedModel Model(params string[] shapes) => new([SkinPart.Rigid("face",
        new Mesh([new(default, Vector3.UnitZ, Vector4.One, default)], []), 0, [.. shapes.Select(s => new MorphTarget(s, [Vector3.UnitX]))])],
        [new("root", -1, default, Quaternion.Identity, Vector3.One)], []);

    // jaw 0, smile 1, lids 2, press 3
    private static FaceRig Rig() => new(Model("jaw", "smile", "lids", "press"), new Dictionary<string, FaceShape>
    {
        ["happy"] = new(("smile", 1), ("jaw", .2f)), ["gasp"] = new(("jaw", 1), ("lids", -.5f)), ["blink"] = new(("lids", 1))
    }, new Dictionary<Viseme, FaceShape> { [Viseme.AA] = new(("jaw", .8f)), [Viseme.PP] = new(("press", 1)) });

    private static float[] At(MotionClip clip, float seconds)
    {
        var weights = new float[4];
        clip.SampleMorphs(weights, seconds, loop: false);
        return weights;
    }

    private static float[] Weights(Face face)
    {
        var weights = new float[4];
        face.Evaluate(weights);
        return weights;
    }

    [Fact]
    public void ASpokenLineReachesEveryShapeOnItsCueAndEndsAtRest()
    {
        var line = Rig().Speak("line", [new(.2f, Viseme.PP), new(.4f, Viseme.AA, .5f), new(.44f, Viseme.PP), new(1, Viseme.Rest)]);
        Assert.Equal(1, line.Duration);
        Assert.Empty(line.Tracks);
        Assert.Equal([0, 0, 0, 0], At(line, 0));
        // Halfway on the cue, there after half the blend.
        Assert.Equal(.5f, At(line, .2f)[3], 4);
        Assert.Equal(1, At(line, .251f)[3]);
        // A short vowel is still reached before the lips close again.
        Assert.Equal(.4f, At(line, .42f)[0], 4);
        Assert.Equal([0, 0, 0, 1], At(line, .7f));
        Assert.Equal([0, 0, 0, 0], At(line, 1));
        Assert.Equal(1, At(Rig().Speak("snap", [new(0, Viseme.PP)], .5f, blend: 0), .25f)[3]);
        Assert.Throws<ArgumentException>(() => Rig().Speak("late", [new(2, Viseme.PP)], 1));
        Assert.Throws<ArgumentException>(() => Rig().Speak("order", [new(.5f, Viseme.PP), new(.5f, Viseme.AA)], 1));
        Assert.Throws<InvalidOperationException>(() => new FaceRig(Model("nose")).Speak("mute", [new(0, Viseme.PP)], 1));
    }

    [Fact]
    public void AnActedClipEasesBetweenExpressions()
    {
        var clip = Rig().Act("turn", new(0, "happy"), new(1, "happy"), new(2, "gasp", .5f), new(3, null));
        Assert.Equal([.2f, 1, 0, 0], At(clip, .5f));
        Assert.Equal(.5f, At(clip, 1.5f)[1], 5);
        Assert.Equal([.5f, 0, -.25f, 0], At(clip, 2));
        Assert.Equal([0, 0, 0, 0], At(clip, 3));
        Assert.Equal([0, 1, 2], clip.Morphs.Select(m => m.Morph));
        Assert.Throws<KeyNotFoundException>(() => Rig().Act("no", new ExpressionKey(0, "grin")));
    }

    [Fact]
    public void SpeechTakesTheMouthAndKeepsTheRestOfTheExpression()
    {
        var rig = Rig();
        var face = rig.CreateFace(null, rig.Speak("hello", [new(0, Viseme.PP), new(.5f, Viseme.AA), new(1, Viseme.Rest)]));
        face.Express("happy", seconds: 0);
        Assert.Equal([.2f, 1, 0, 0], Weights(face));
        face.Say("hello");
        Assert.Equal("hello", face.Line);
        for (int i = 0; i < 15; i++) face.Update(Tick);
        // The lips close although the smile opens the jaw a little.
        Assert.Equal([0, 1, 0, 1], Weights(face));
        for (int i = 0; i < 30; i++) face.Update(Tick);
        Assert.Equal(.8f, Weights(face)[0], 4);
        for (int i = 0; i < 25; i++) face.Update(Tick);
        Assert.Null(face.Line);
        Assert.Equal([.2f, 1, 0, 0], Weights(face));
        Assert.Throws<KeyNotFoundException>(() => face.Say("bye"));
    }

    [Fact]
    public void NoChangeOfExpressionOrLineJumps()
    {
        var rig = Rig();
        var a = rig.Speak("a", [new(0, Viseme.AA), new(2, Viseme.Rest)]);
        var b = rig.Speak("b", [new(0, Viseme.PP), new(2, Viseme.Rest)]);
        var face = rig.CreateFace(new("blink", 1.5f), a, b);
        var last = Weights(face);
        for (int i = 0; i < 600; i++)
        {
            if (i % 71 == 0) face.Express((i / 71 % 3) switch { 0 => "happy", 1 => "gasp", _ => null });
            if (i % 53 == 0) face.Say(i / 53 % 2 == 0 ? "a" : "b");
            if (i % 97 == 0) face.Quiet();
            face.Update(Tick);
            var now = Weights(face);
            // Lids are the fastest part of a face.
            for (int m = 0; m < 4; m++) Assert.True(MathF.Abs(now[m] - last[m]) < (m == 2 ? .6f : .35f), $"tick {i}, shape {m}: {last[m]} to {now[m]}");
            last = now;
        }
        face.Quiet();
        for (int i = 0; i < 60; i++) face.Update(Tick);
        Assert.Equal(0, Weights(face)[3]);
    }

    [Fact]
    public void BlinksCloseTheEyesOncePerStretchWhateverTheExpression()
    {
        var rig = Rig();
        List<int> Blinks(int seed)
        {
            var face = rig.CreateFace(new("blink", 2, seed));
            face.Express("gasp", seconds: 0);
            List<int> closed = [];
            bool shut = false;
            for (int i = 0; i < 1200; i++)
            {
                face.Update(Tick);
                float lids = Weights(face)[2];
                Assert.InRange(lids, -.5f, 1);
                if (lids > .99f && !shut) closed.Add(i);
                shut = lids > .99f;
            }
            return closed;
        }
        var first = Blinks(1);
        Assert.Equal(10, first.Count);
        Assert.Equal(first, Blinks(1));
        Assert.NotEqual(first, Blinks(2));
    }

    [Fact]
    public void ASnapshotResumesInTheMiddleOfAWord()
    {
        var rig = Rig();
        Face Create() => rig.CreateFace(new("blink", 1), rig.Speak("a", MouthCues.FromText("Papa made a map, papa.", 2)),
            rig.Speak("b", MouthCues.FromText("Abracadabra", 1)));
        var live = Create();
        List<byte[]> saved = [];
        List<float[]> seen = [];
        for (int i = 0; i < 200; i++)
        {
            if (i == 5) live.Say("a");
            if (i == 20) live.Express("happy");
            if (i is 30) live.Express("gasp", .6f);
            if (i == 60) live.Say("b");
            live.Update(Tick);
            saved.Add(live.Capture());
            seen.Add(Weights(live));
        }
        foreach (int start in new[] { 3, 25, 33, 62, 64, 119, 150 })
        {
            var face = Create();
            face.Restore(saved[start]);
            Assert.Equal(seen[start], Weights(face));
            // The remaining inputs are all before the last starts.
            for (int i = start + 1; i < 200; i++)
            {
                if (i == 5) face.Say("a");
                if (i == 20) face.Express("happy");
                if (i is 30) face.Express("gasp", .6f);
                if (i == 60) face.Say("b");
                face.Update(Tick);
                Assert.Equal(seen[i], Weights(face));
            }
        }
        Assert.Throws<InvalidDataException>(() => live.Restore(saved[0].AsSpan(0, 20)));
        Assert.Throws<InvalidDataException>(() => Create().Restore(new byte[80]));
        Assert.Throws<InvalidDataException>(() => new FaceRig(Model("viseme_aa")).CreateFace().Restore(saved[0]));
    }

    [Fact]
    public void RhubarbTsvAndJsonGiveTheSameCues()
    {
        var tsv = MouthCues.ReadRhubarb("0.00\tX\n0.05\tD\n0.27\tC\n0.31\tB\n0.43\tX\n0.47\tA\n");
        var json = MouthCues.ReadRhubarb("""
            { "metadata": { "soundFile": "hi.wav", "duration": 0.47 }, "mouthCues": [
              { "start": 0.00, "end": 0.05, "value": "X" }, { "start": 0.05, "end": 0.27, "value": "D" },
              { "start": 0.27, "end": 0.31, "value": "C" }, { "start": 0.31, "end": 0.43, "value": "B" },
              { "start": 0.43, "end": 0.47, "value": "X" } ] }
            """);
        Assert.Equal(tsv, json);
        Assert.Equal([Viseme.Rest, Viseme.AA, Viseme.E, Viseme.SS, Viseme.Rest, Viseme.Rest], tsv.Select(c => c.Shape));
        Assert.Equal(.47f, Rig().Speak("hi", tsv).Duration);
        foreach (var bad in new[] { "", "0.1 X", "0.1\tQ", "1\tA\n0.5\tB", "{}", "{\"mouthCues\":[{}]}", "{" })
            Assert.Throws<InvalidDataException>(() => MouthCues.ReadRhubarb(bad));
    }

    [Fact]
    public void TextBecomesShapesThatFillTheLine()
    {
        var cues = MouthCues.FromText("Move the bee, Phil!", 2);
        Assert.Equal([Viseme.PP, Viseme.OH, Viseme.FF, Viseme.TH, Viseme.E, Viseme.PP, Viseme.IH, Viseme.Rest, Viseme.FF, Viseme.IH, Viseme.NN, Viseme.Rest],
            cues.Select(c => c.Shape));
        Assert.Equal(0, cues[0].Seconds);
        Assert.Equal(2, cues[^1].Seconds);
        Assert.True(cues.Zip(cues.Skip(1)).All(p => p.First.Seconds < p.Second.Seconds));
        Assert.Equal([new(1, Viseme.Rest)], MouthCues.FromText("...", 1));
        Assert.Equal(1, Rig().Speak("silence", MouthCues.FromText("?", 1)).Duration);
        Assert.Contains(Viseme.OU, MouthCues.FromText("2", 1).Select(c => c.Shape));
    }

    [Fact]
    public void CommonShapeNamesNeedNoTable()
    {
        var visemes = new FaceRig(Model("viseme_PP", "viseme_aa", "viseme_O"));
        Assert.Equal(3, visemes.Speak("line", [new(0, Viseme.AA)], 1).Morphs.Count);
        var arkit = Model("browInnerUp", "eyeBlinkLeft", "eyeBlinkRight", "jawOpen", "mouthFunnel");
        var face = new FaceRig(arkit);
        Assert.Contains("surprised", face.Expressions);
        Assert.Contains("blink", face.Expressions);
        Assert.DoesNotContain("disgusted", face.Expressions);
        Assert.Equal([3, 4], face.Speak("line", [new(0, Viseme.OH)], 1).Morphs.Select(m => m.Morph));
        Assert.Throws<KeyNotFoundException>(() => new FaceRig(arkit, new Dictionary<string, FaceShape> { ["x"] = new(("grin", 1)) }));
    }
}
