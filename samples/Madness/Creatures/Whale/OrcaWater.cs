using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The water around an orca that comes up: the breath that stands over the sea like smoke, what runs off the back and the fin in strings, and the
/// crown that it throws up when it breaks through. Only a picture: nothing of it goes back into the rules.
/// </summary>
internal static class OrcaWater
{
    private static readonly Vector3 White = new(.80f, .86f, .91f), Steam = new(1.25f, 1.32f, 1.38f);
    // Two seconds of air at once, out of a hole as wide as a hand: a column that is thick and white below, widens like a tree, and hangs over the sea until the wind has it.
    private static readonly ParticleEffect Breath = new() { Capacity = 150, Rate = 230, Bursts = [new(0, 24)], Duration = .55f, Lifetime = new(1.5f, 4.2f), Shape = ParticleShape.Sphere, ShapeSize = new(.05f, .04f, .05f), Direction = Vector3.UnitY, Spread = .13f, Speed = new(2.5f, 13), Gravity = new(0, -.5f, 0), Drag = 2.9f, Size = new(.24f, .46f), SizeCurve = new(.35f, 1.5f, 3.2f, 4.6f), Opacity = new(.55f, .34f, .13f, 0), Erosion = .45f, Billows = .8f, StartColor = Steam, EndColor = Steam, Look = ParticleLook.Puff };
    private static readonly ParticleEffect Mist = new() { Capacity = 260, Rate = 300, Bursts = [new(0, 90)], Duration = .5f, Lifetime = new(.7f, 1.7f), Shape = ParticleShape.Sphere, ShapeSize = new(.05f, .04f, .05f), Direction = Vector3.UnitY, Spread = .19f, Speed = new(3, 9.5f), Gravity = new(0, -7, 0), Drag = .9f, Stretch = .02f, Size = new(.006f, .022f), Opacity = new(.9f, .8f, .6f, .1f), StartColor = Steam, EndColor = Steam, Look = ParticleLook.Lit };
    // Along the back and off the edge of the fin: first sheets of it, then strings of drops.
    private static readonly ParticleEffect Strings = new() { Capacity = 260, Rate = 120, Bursts = [new(0, 60)], Duration = 1.9f, Lifetime = new(.35f, .75f), Shape = ParticleShape.Box, ShapeSize = new(1.1f, .20f, 2.2f), Direction = -Vector3.UnitY, Spread = .6f, Speed = new(.2f, 1.3f), Gravity = new(0, -9.8f, 0), Stretch = .022f, Size = new(.008f, .022f), Opacity = new(.9f, .9f, .8f, .4f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };
    private static readonly ParticleEffect Chin = Strings with { Rate = 90, Bursts = [new(0, 90)], Duration = 4.5f, ShapeSize = new(.9f, .5f, .9f) };
    // It is heavy water and no steam: a thin haze that falls back at once, and most of it single drops, so that one sees the head behind it and can hit it.
    private static readonly ParticleEffect Crown = new() { Capacity = 60, Bursts = [new(0, 36), new(.1f, 24)], Duration = .3f, Lifetime = new(.45f, 1.05f), Shape = ParticleShape.Sphere, ShapeSize = new(1.5f, .15f, 1.5f), Direction = Vector3.UnitY, Spread = .55f, Speed = new(2, 7.5f), Gravity = new(0, -9.8f, 0), Drag = .3f, Size = new(.30f, .75f), SizeCurve = new(.4f, 1, 1.7f, 2.4f), Opacity = new(.55f, .40f, .16f, 0), Erosion = 1, Billows = 4, StartColor = White, EndColor = White, Look = ParticleLook.Puff };
    private static readonly ParticleEffect Thrown = new() { Capacity = 760, Bursts = [new(0, 480), new(.08f, 280)], Duration = .3f, Lifetime = new(.8f, 1.7f), Shape = ParticleShape.Sphere, ShapeSize = new(1.3f, .2f, 1.3f), Direction = Vector3.UnitY, Spread = .60f, Speed = new(2.5f, 9.5f), Gravity = new(0, -9.8f, 0), Stretch = .010f, Size = new(.007f, .026f), Opacity = new(.95f, .95f, .85f, .4f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };

    // Before the head of one that hurries the water stands up and falls over to both sides.
    private static readonly ParticleEffect Wave = new() { Capacity = 90, Rate = 150, Duration = .3f, Lifetime = new(.30f, .75f), Shape = ParticleShape.Box, ShapeSize = new(1.1f, .12f, .7f), Direction = Vector3.UnitY, Spread = .75f, Speed = new(.8f, 3.4f), Gravity = new(0, -9.8f, 0), Drag = .4f, Stretch = .014f, Size = new(.010f, .034f), Opacity = new(.9f, .9f, .75f, .2f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };

    private sealed class State { public float Over = -9, Wet, Hurried, Due; public int Blows; public float Seconds, Blend; public Vector3 Eye; public bool Held; public Orca.Aim Was; public uint Count; public readonly List<(ParticleEmitter Water, Vector3 On, bool Rides)> Now = []; }
    private static readonly ConditionalWeakTable<Orca, State> _all = [];
    /// <summary>How wet the skin of this one is, from 0 to 1, the time that moves the water on it, and from where and how far between two ticks one looks.</summary>
    public static (float Wet, float Seconds, Vector3 Eye, float Blend) Of(Orca orca) => _all.TryGetValue(orca, out var state) ? (state.Wet, state.Seconds, state.Eye, state.Blend) : (1, 0, default, 1);

    private static void Draw(Scene scene, Orca orca, Matrix4x4 at, Sight sight)
    {
        var s = _all.GetOrCreateValue(orca); float now = sight.Seconds, over = at.M42 + .88f - orca.Swell, step = Math.Clamp(now - s.Seconds, 0, .1f); if (s.Seconds > now || now - s.Seconds > 2) { s.Now.Clear(); (s.Over, s.Blows, s.Hurried) = (over, orca.Blows, now); } (s.Seconds, s.Eye, s.Blend) = (now, sight.Eye, sight.Blend);
        bool up = over > .02f; s.Wet = up ? MathF.Max(.3f, s.Wet - step * .22f) : 1;
        if (up && s.Over <= .02f) Begin(Strings, new(0, .72f, .35f), true);
        // Its breath stands over the sea in the cold. It comes out of the hole on the head, wherever the head is.
        var hole = OrcaBody.Blow + new Vector3(0, .06f, 0); if (orca.Blows != s.Blows) { (s.Blows, s.Due) = (orca.Blows, now + .3f); }
        // It waits until the hole is out of the water, but not for long.
        if (s.Due > 0 && (Vector3.Transform(hole, at).Y > orca.Swell + .04f || now > s.Due)) { s.Due = 0; Begin(Breath, hole, true); Begin(Mist, hole, true); }
        if (orca.Bow > .25f && now - s.Hurried > .28f) { s.Hurried = now; var head = Vector3.Transform(new(0, 0, -3.0f), at) with { Y = orca.Swell + .05f }; s.Now.Add((new(Wave, orca.Id[^1] + s.Count++ * 977, head, now), default, false)); }
        if (orca.Biting && !s.Held) { Burst(new(0, 0, -2.6f)); Begin(Chin, new(0, -.1f, -2.5f), true); } if (s.Was == Orca.Aim.Strike && orca.Now == Orca.Aim.Dive && over > -2) Burst(new(0, 0, -1.5f));
        (s.Over, s.Held, s.Was) = (over, orca.Biting, orca.Now);
        for (int i = s.Now.Count - 1; i >= 0; i--) { var (water, on, rides) = s.Now[i]; if (water.Finished(now)) { s.Now.RemoveAt(i); continue; } if (rides) { var place = Vector3.Transform(on, at); water.Position = place with { Y = MathF.Max(place.Y, orca.Swell + .02f) }; } water.Advance(now); water.Draw(scene); }
        void Begin(ParticleEffect effect, Vector3 on, bool rides) => s.Now.Add((new(effect, (uint)orca.Id.Length * 131 + orca.Id[^1] + s.Count++ * 977, Vector3.Transform(on, at) with { Y = MathF.Max(Vector3.Transform(on, at).Y, orca.Swell + .02f) }, now), on, rides));
        void Burst(Vector3 on) { var place = Vector3.Transform(on, at) with { Y = orca.Swell + .05f }; foreach (var effect in new[] { Crown, Thrown }) s.Now.Add((new(effect, orca.Id[^1] + s.Count++ * 977, place, now), on, false)); }
    }

    [ModuleInitializer]
    internal static void Set() => Orca.Wash = Draw;
}
