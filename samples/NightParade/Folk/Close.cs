using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Folk;

/// <summary>The heads as one sees them in a talk. Each takes some ten megabytes, so they are made only for the people one comes near, and are let go again a while after one has left.</summary>
internal sealed partial class Likeness
{
    /// <summary>From how far such a head begins to come, and up to where one that is there stays. In metres.</summary>
    private const float Comes = 7, Stays = 14;
    private const long Waits = 10_000;

    /// <summary>A head that is there now, with everything that belongs to it, so that all of it goes at once.</summary>
    private sealed class Talk(SkinnedModel model, Pin[] pins)
    {
        public SkinnedModel Model => model; public Pin[] Pins => pins; public readonly Dictionary<Likeness, SkinPose> Poses = [];
    }
    /// <summary>The place for one, empty most of the time.</summary>
    private sealed class Place_
    {
        public Talk? In; public Task<Talk>? Coming; public long Asked; public int Step; public object? Held;
    }

    private static readonly List<Place_> Places = []; private static long _swept;
    /// <summary>How many heads for a talk are in memory now.</summary>
    internal static int Close_ => Places.Count(p => p.In != null);

    /// <summary>The near head, or null as long as it is not made. Only pictures ask.</summary>
    private Talk? Nigh(Kind kind, float far)
    {
        var place = _model.Near[(int)kind]; long now = Environment.TickCount64; if (far < Stays) place.Asked = now;
        if (now - _swept > 1000) { _swept = now; foreach (var p in Places.ToArray()) if (now - p.Asked > Waits && (p.Coming == null || p.Coming.IsCompleted)) { p.In = null; p.Coming = null; p.Held = null; p.Step = 0; Places.Remove(p); } }
        if (place.In != null || far > Comes) return place.In; if (!Places.Contains(place)) Places.Add(place); var who = _model;
        Talk Make() { var (model, pins) = Dress(who, 0, kind); return new(model, pins); }
        if (Show.Still || Backstage.Sudden) return place.In = place.Coming is { } comes ? comes.GetAwaiter().GetResult() : Make();
        if (OperatingSystem.IsBrowser())
        {
            // There is no second thread, so each of the pieces gets a picture of its own.
            switch (place.Step++) { case 0: place.Held = Rig($"folk_{who.Made}_hair"); return null; case 1: place.Held = (place.Held, Rig($"folk_{who.Made}_head")); return null; case 2: place.In = Make(); place.Held = null; return place.In; default: return null; }
        }
        place.Coming ??= Backstage.Run(Make); if (!place.Coming.IsCompleted) return null; place.In = place.Coming.GetAwaiter().GetResult(); place.Coming = null; return place.In;
    }

    private static readonly ConcurrentDictionary<string, WeakReference<SkinnedModel>> Read = [];
    /// <summary>What Art/folk/pack.cs has packed: a near head, or the points of all hairs. It is read to make something else from it, and then forgotten.</summary>
    private static SkinnedModel Packed(string id)
    {
        if (Read.TryGetValue(id, out var known) && known.TryGetTarget(out var there)) return there;
        string who = id["folk_".Length..id.LastIndexOf('_')]; var bones = Later.Of($"folk_{who}_head_mid").Rig($"folk_{who}_head_mid").Bones;
        using var file = Assets.Open(typeof(Likeness).Assembly, $"Folk/{who}.{(id.EndsWith("_hair", StringComparison.Ordinal) ? "hair" : "near")}") ?? throw new InvalidDataException($"The face of {who} is missing under Assets/Folk. Run Art/recipes.cs.");
        var rig = Near.Load(file, [.. bones]); Read[id] = new(rig); return rig;
    }

    // What a face can do, in the order in which others count it. The near heads can do all of it, those farther away some.
    private static readonly string[] Moves = ["jawOpen", "mouthFunnel", "mouthPucker", "mouthRollLower", "mouthRollUpper", "mouthShrugLower", "cheekPuff", "browInnerUp", "mouthLeft", "mouthRight", "eyeBlinkLeft", "eyeWideLeft", "eyeLookDownLeft", "eyeSquintLeft", "cheekSquintLeft", "browDownLeft", "browOuterUpLeft", "noseSneerLeft", "mouthSmileLeft", "mouthFrownLeft", "mouthStretchLeft", "mouthDimpleLeft", "mouthPressLeft", "mouthUpperUpLeft", "mouthLowerDownLeft", "eyeBlinkRight", "eyeWideRight", "eyeLookDownRight", "eyeSquintRight", "cheekSquintRight", "browDownRight", "browOuterUpRight", "noseSneerRight", "mouthSmileRight", "mouthFrownRight", "mouthStretchRight", "mouthDimpleRight", "mouthPressRight", "mouthUpperUpRight", "mouthLowerDownRight"];
    /// <summary>The bones and all shapes of a head without a head, so that nobody needs a near one only to know what is called how.</summary>
    private static SkinnedModel Bare(string made)
    {
        var bones = Later.Of($"folk_{made}_head_mid").Rig($"folk_{made}_head_mid").Bones; var speck = new Mesh([new(default, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitX * .001f, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitZ * .001f, Vector3.UnitY, Vector4.One, default)], [0, 1, 2]);
        return new([new("speck", speck, [0], [Matrix4x4.Identity], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), 3)], [.. Moves.Select(m => new MorphTarget(m, new Vector3[3]))])], [.. bones], []);
    }
}
