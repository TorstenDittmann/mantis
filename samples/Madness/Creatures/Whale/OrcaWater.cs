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
    private static readonly Vector3 White = new(.80f, .86f, .91f);
    private static readonly ParticleEffect Breath = new() { Capacity = 150, Rate = 90, Bursts = [new(0, 50)], Duration = .8f, Lifetime = new(1.3f, 3.1f), Shape = ParticleShape.Sphere, ShapeSize = new(.12f, .05f, .12f), Direction = Vector3.UnitY, Spread = .20f, Speed = new(3, 10.5f), Gravity = new(0, -.8f, 0), Drag = 2.0f, Size = new(.40f, 1.0f), SizeCurve = new(.35f, 1, 2.1f, 3.2f), Opacity = new(.7f, .38f, .12f, 0), Erosion = .85f, StartColor = White, EndColor = new(.86f, .90f, .94f), Look = ParticleLook.Puff };
    private static readonly ParticleEffect Mist = new() { Capacity = 90, Bursts = [new(0, 50), new(.18f, 40)], Duration = .4f, Lifetime = new(.8f, 1.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.08f, .04f, .08f), Direction = Vector3.UnitY, Spread = .24f, Speed = new(3, 8), Gravity = new(0, -9.8f, 0), Drag = .5f, Size = new(.012f, .040f), Opacity = new(.9f, .9f, .8f, .3f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };
    // Along the back and off the edge of the fin: first sheets of it, then strings of drops.
    private static readonly ParticleEffect Strings = new() { Capacity = 260, Rate = 120, Bursts = [new(0, 60)], Duration = 1.9f, Lifetime = new(.35f, .75f), Shape = ParticleShape.Box, ShapeSize = new(.9f, .35f, 2.6f), Direction = -Vector3.UnitY, Spread = .6f, Speed = new(.2f, 1.3f), Gravity = new(0, -9.8f, 0), Stretch = .05f, Size = new(.014f, .045f), Opacity = new(.9f, .9f, .8f, .4f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };
    private static readonly ParticleEffect Chin = Strings with { Rate = 90, Bursts = [new(0, 90)], Duration = 4.5f, ShapeSize = new(.9f, .5f, .9f) };
    // It is heavy water and no steam: a thin haze that falls back at once, and most of it single drops, so that one sees the head behind it and can hit it.
    private static readonly ParticleEffect Crown = new() { Capacity = 60, Bursts = [new(0, 36), new(.1f, 24)], Duration = .3f, Lifetime = new(.45f, 1.05f), Shape = ParticleShape.Sphere, ShapeSize = new(1.5f, .15f, 1.5f), Direction = Vector3.UnitY, Spread = .55f, Speed = new(2, 7.5f), Gravity = new(0, -9.8f, 0), Drag = .3f, Size = new(.30f, .75f), SizeCurve = new(.4f, 1, 1.7f, 2.4f), Opacity = new(.55f, .40f, .16f, 0), Erosion = 1, Billows = 4, StartColor = White, EndColor = White, Look = ParticleLook.Puff };
    private static readonly ParticleEffect Thrown = new() { Capacity = 640, Bursts = [new(0, 400), new(.08f, 240)], Duration = .3f, Lifetime = new(.8f, 1.7f), Shape = ParticleShape.Sphere, ShapeSize = new(1.3f, .2f, 1.3f), Direction = Vector3.UnitY, Spread = .60f, Speed = new(2.5f, 9.5f), Gravity = new(0, -9.8f, 0), Stretch = .024f, Size = new(.02f, .09f), Opacity = new(.95f, .95f, .85f, .4f), StartColor = White, EndColor = White, Look = ParticleLook.Lit };

    private sealed class State { public float Y = -9, Blown = -9, Wet; public float Seconds; public Vector3 Eye; public bool Held; public Orca.Aim Was; public uint Count; public readonly List<(ParticleEmitter Water, Vector3 On, bool Rides)> Now = []; }
    private static readonly ConditionalWeakTable<Orca, State> _all = [];
    /// <summary>How wet the skin of this one is, from 0 to 1, and the time that moves the water on it.</summary>
    public static (float Wet, float Seconds, Vector3 Eye) Of(Orca orca) => _all.TryGetValue(orca, out var state) ? (state.Wet, state.Seconds, state.Eye) : default;

    private static void Draw(Scene scene, Orca orca, Matrix4x4 at, Sight sight)
    {
        var s = _all.GetOrCreateValue(orca); float now = sight.Seconds, y = at.M42, step = Math.Clamp(now - s.Seconds, 0, .1f); if (s.Seconds > now || now - s.Seconds > 2) { s.Now.Clear(); (s.Y, s.Blown) = (y, now - 9); } (s.Seconds, s.Eye) = (now, sight.Eye);
        bool up = y > -.95f; s.Wet = up ? MathF.Max(.25f, s.Wet - step * .28f) : 1;
        if (up && s.Y <= -.95f) Begin(Strings, new(0, 1.0f, .5f), true);
        if (y > -.55f && now - s.Blown > 4.3f && orca.Now is Orca.Aim.Circle or Orca.Aim.Shadow && y > -.55f && now - s.Blown > 4.3f) { s.Blown = now; Begin(Breath, new(0, .72f, -1.95f), true); Begin(Mist, new(0, .72f, -1.95f), true); }
        if (orca.Biting && !s.Held) { Burst(new(0, 0, -2.6f)); Begin(Chin, new(0, -.1f, -2.5f), true); } if (s.Was == Orca.Aim.Strike && orca.Now == Orca.Aim.Dive && y > -3) Burst(new(0, 0, -1.5f));
        (s.Y, s.Held, s.Was) = (y, orca.Biting, orca.Now);
        for (int i = s.Now.Count - 1; i >= 0; i--) { var (water, on, rides) = s.Now[i]; if (water.Finished(now)) { s.Now.RemoveAt(i); continue; } if (rides) water.Position = Vector3.Transform(on, at); water.Advance(now); water.Draw(scene); }
        void Begin(ParticleEffect effect, Vector3 on, bool rides) => s.Now.Add((new(effect, (uint)orca.Id.Length * 131 + orca.Id[^1] + s.Count++ * 977, Vector3.Transform(on, at), now), on, rides));
        void Burst(Vector3 on) { var place = Vector3.Transform(on, at) with { Y = .05f }; foreach (var effect in new[] { Crown, Thrown }) s.Now.Add((new(effect, orca.Id[^1] + s.Count++ * 977, place, now), on, false)); }
    }

    [ModuleInitializer]
    internal static void Set() => Orca.Wash = Draw;
}
