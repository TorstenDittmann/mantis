using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Seals that sleep on the floes beside the lead. All at once they lift their heads, slide to the edge and are gone.</summary>
internal sealed class Basking
{
    private sealed class Sleeper(Seal seal, Floe floe, Vector3 on, Vector3 off, int late) { public readonly Seal Seal = seal; public readonly Floe Floe = floe; public Vector3 On = on; public readonly Vector3 Off = off; public readonly int Late = late; public float Pace, Fall; public bool Wet; }
    private readonly List<Sleeper> _all = []; private int _since = -1; private readonly Sea _sea;

    /// <param name="along">Where on the way through the ice they lie.</param>
    public Basking(World world, Sea sea, float along, int many)
    {
        _sea = sea; var near = sea.Floes.Where(f => !f.Held && f.Radius > 3.2f).Select(f => (Floe: f, Way: South.Find(f.At.X, f.At.Z))).Where(f => f.Way.Along > 5.25f && f.Way.Far - f.Way.Half < 12).OrderBy(f => MathF.Abs(f.Way.Along - along)).Take((many + 1) / 2).ToList();
        for (int i = 0; i < many && near.Count > 0; i++)
        {
            // On the side of the water where the boat comes, a good metre from the edge.
            var floe = near[i % near.Count].Floe; var lead = floe.In(South.At(along - .45f)) with { Y = 0 }; lead = Scale(lead, 1 / MathF.Max(.1f, Length(lead))); var side = new Vector3(-lead.Z, 0, lead.X); float edge = Edge(floe, lead);
            var on = Scale(lead, MathF.Max(0, edge - 1.9f)) + Scale(side, i < near.Count ? -.9f : 1.3f); on.Y = floe.Thick / 2 + .05f; var seal = new Seal($"floe-seal-{i}", floe.Out(on), i * 1.7f); world.Bring(seal); _all.Add(new(seal, floe, on, lead, 20 + i * 23));
        }
    }
    private static float Edge(Floe floe, Vector3 way)
    {
        float far = 99; for (int i = 0; i < floe.Rim.Length; i++) { Vector2 a = floe.Rim[i], b = floe.Rim[(i + 1) % floe.Rim.Length], d = b - a; float cross = way.X * d.Y - way.Z * d.X; if (MathF.Abs(cross) < 1e-4f) continue; float t = (a.X * d.Y - a.Y * d.X) / cross; if (t > 0) far = MathF.Min(far, t); }
        return far;
    }

    /// <summary>They have heard something that nobody else hears.</summary>
    public void Flee() { if (_since < 0) _since = 0; }

    public void Tick(World world)
    {
        if (_since >= 0) _since++;
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            var it = _all[i]; if (_since > it.Late)
            {
                it.Pace = MathF.Min(3.4f, it.Pace + 2.6f * World.Dt); it.On += Scale(it.Off, it.Pace * World.Dt); float over = Length(it.On with { Y = 0 }) - Edge(it.Floe, it.Off); if (over > -.3f) { it.Fall += 7 * World.Dt; it.On.Y -= it.Fall * World.Dt; }
                var way = Rotate(it.Off, it.Floe.Turn); it.Seal.Look(way, .10);
            }
            else if (_since >= 0) it.Seal.Look(world.Hero.Feet - it.Seal.Feet, .05);
            var at = it.Floe.Out(it.On); if (!it.Wet && at.Y < _sea.Height(at) - .25f) { it.Wet = true; world.Say("splash", at, Vector3.UnitY, .7f, it.Seal.Id, "seal"); _sea.Water.Ripples!.Splash(new(at.X, at.Z), 1.6f, .30f); }
            it.Seal.Step(at, it.Pace); if (it.Wet && at.Y < -2.2f) { world.Beings.Remove(it.Seal); _all.RemoveAt(i); }
        }
    }
}
