using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>What a foe was hit with.</summary>
internal enum Tool { Blade, Arrow, Fire, Dog, Charm, Ink }

internal sealed partial class Hunter
{
    /// <summary>What everything but the blade has done to somebody: an arrow, burning oil, the dog, a paper with a name. The newest at the end.</summary>
    public readonly List<Landed> Others = [];
    /// <summary>All that a body has felt, by whatever it was. The blows come first.</summary>
    public IEnumerable<Landed> Felt => Others.Count == 0 ? Blows : Blows.Concat(Others);
    /// <summary>What this one has felt last, or null.</summary>
    public Landed? Latest(Foe foe)
    {
        Landed? last = null; foreach (var b in Blows) if (b.Who == foe) last = b; foreach (var b in Others) if (b.Who == foe && (last is not { } l || b.Tick >= l.Tick)) last = b; return last;
    }

    /// <summary>Something else than the blade has met a foe. The body gives way to it, and what stands on the skin flies off. Call it after <see cref="Foe.Wound"/>.</summary>
    /// <param name="way">Where it pushes, or where it pulls.</param>
    /// <param name="heavy">Whether it has the weight of a heavy cut.</param>
    internal void Touches(Foe foe, int part, Vector3 at, Vector3 way, float force, bool heavy, Tool by)
    {
        if (part < 0 || part >= foe.Body.Length) return; if (Others.Count >= 8) Others.RemoveAt(0); var coat = by is Tool.Charm || by == Tool.Fire && foe.Wears(part) is not (Coat.Paper or Coat.Straw or Coat.Ice) ? Coat.None : foe.Wears(part);
        Others.Add(new(game.Tick, at, Unit(way), force, heavy, foe.Dry, coat, foe, foe.Hard(part), part, Give.On(foe, part, at)) { By = by });
        if (by is Tool.Arrow or Tool.Dog or Tool.Ink) game.Cue(Give.Meets(foe, part), at, heavy ? 1.1f : .6f);
    }
    /// <summary>The dog has its teeth in somebody and pulls: the lowest part that it can reach gives way towards it.</summary>
    internal void Teeth(Foe foe, Vector3 dog, bool first)
    {
        int part = -1; float best = 99; var nose = dog + new Vector3(0, .42f, 0); for (int i = 0; i < foe.Body.Length; i++) { var (_, _, d) = Closest(foe.Body[i].A, foe.Body[i].B, nose, nose); if (d - foe.Body[i].Radius < best && Length(foe.Body[i].B - foe.Body[i].A) + foe.Body[i].Radius > .05f) (best, part) = (d - foe.Body[i].Radius, i); }
        if (part < 0) return; var (s, _, _) = Closest(foe.Body[part].A, foe.Body[part].B, nose, nose); var on = Mix(foe.Body[part].A, foe.Body[part].B, s); Touches(foe, part, on + Scale(Unit(nose - on), foe.Body[part].Radius), Flat(dog - foe.Feet), first ? 6 : 3.2f, first, Tool.Dog);
    }
}

/// <summary>Oil that burns on a body, wherever it goes, until it has burnt out. Only the picture knows it: what it costs is paid at once.</summary>
internal static class Ablaze
{
    /// <summary>For how many ticks one sees it.</summary>
    public const float Lasts = 84;
    private static float A(int i, float k) { float x = MathF.Abs(MathF.Sin(i * 12.9898f + k * 78.233f) * 43758.547f); return x - MathF.Floor(x); }
    /// <summary>Fire that runs along something on the floor, from the place where it caught to both ends.</summary>
    public static void Along(Canvas canvas, IReadOnlyList<Vector3> line, int from, float t)
    {
        if (t is < 0 or > 130 || line.Count == 0) return; var cards = new List<Instance>(); float left = MathF.Min(1, (130 - t) / 50), time = canvas.Time; from = Math.Clamp(from, 0, line.Count - 1);
        for (int i = 0; i < line.Count; i++)
        {
            float since = t - Math.Abs(i - from) * 1.5f; if (since < 0) continue; var seen = Vector3.Normalize((canvas.Eye - line[i]) with { Y = 0 } + new Vector3(0, 0, .0001f)); var across = Vector3.Cross(Vector3.UnitY, seen);
            for (int k = 0; k < 2; k++) { float tall = (.14f + .26f * A(i, k + 1)) * MathF.Min(1, since / 8) * left * (.75f + .3f * MathF.Sin(time * 8 + i * 2 + k)), lean = .25f * MathF.Sin(time * 5 + i); if (tall < .02f) continue; var p = line[i] + across * ((A(i, k + 3) - .5f) * .16f) + seen * .05f; cards.Add(new(new(across.X * tall * .7f, 0, across.Z * tall * .7f, 0, across.X * lean * tall, tall, across.Z * lean * tall, 0, seen.X, 0, seen.Z, 0, p.X, p.Y - .01f, p.Z, 1), new(1.6f, i * .37f + k, 0, 0))); }
        }
        if (cards.Count > 0) canvas.Scene.Batches.Add(new(Yokai.LanternLook.Flame, [.. cards]) { Passes = RenderPass.Transparent });
        canvas.Lights.Add(LocalLight.Point(line[from] + new Vector3(0, .4f, 0), new Vector3(1, .46f, .14f) * (.9f * left * Skies.Candle.Flicker(time)), 7, shadows: false) with { Scatter = .4f });
    }
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        foreach (var b in game.Hunter.Others)
        {
            if (b.By != Tool.Fire || b.Who is not { } foe || b.Part >= foe.Body.Length) continue; float t = game.Tick - b.Tick + canvas.Turns; if (t is < 0 or >= Lasts) continue;
            float left = MathF.Min(1, (Lasts - t) / 34), burst = MathF.Exp(-t / 9), time = canvas.Time; var ahead = Unit(Flat(foe.Ahead)); var side = Right(ahead); var on = b.Part < foe.Before.Length ? canvas.Between(foe.Before[b.Part].A, foe.Body[b.Part].A) : foe.Body[b.Part].A; var bone = foe.Body[b.Part]; on += side * (b.On.X * .45f) + new Vector3(0, b.On.Y, 0) + ahead * (b.On.Z * .45f); if (foe.Health <= 0) on.Y = MathF.Max(Ground.Height(on.X, on.Z) + .12f, on.Y - .020f * t);
            if (Give.Tilt(canvas, game, foe) is { } gives) on = Vector3.Transform(on, gives); var seen = Vector3.Normalize((canvas.Eye - on) with { Y = 0 } + new Vector3(0, 0, .0001f)); var across = Vector3.Cross(Vector3.UnitY, seen); var cards = new List<Instance>(); float tall_ = Math.Clamp((foe.Head.Y - foe.Feet.Y) / 1.5f, .7f, 1.9f);
            void Flame(Vector3 p, float tall, float turn, float lean) => cards.Add(new(new(across.X * tall * .7f, 0, across.Z * tall * .7f, 0, across.X * lean * tall, tall, across.Z * lean * tall, 0, seen.X, 0, seen.Z, 0, p.X, p.Y - .01f, p.Z, 1), new(1.6f, turn, 0, 0)));
            // It runs down and to the sides from where it broke, and licks upward everywhere. The far ones go out first.
            float runs = 1 - MathF.Exp(-t / 7);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f + A(i, 1), far = (.05f + .24f * A(i, 2)) * runs * tall_, dies = Math.Clamp(1.35f - t / Lasts * (.7f + A(i, 4)), 0, 1), tall = (.13f + .17f * A(i, 5)) * tall_ * left * dies * (1 + 1.1f * burst) * (.8f + .3f * MathF.Sin(time * 9 + i * 2)); if (tall < .02f) continue;
                Flame(on + across * (MathF.Sin(a) * far) + new Vector3(0, MathF.Cos(a) * far - .10f * runs * tall_ * A(i, 6), 0) + seen * (bone.Radius * .8f + .05f * A(i, 7)), tall, i * .37f, .25f * MathF.Sin(time * 5 + i) - .2f * Vector3.Dot(b.Way, across) * burst);
            }
            // And drops of it fly on with the throw.
            for (int i = 0; i < 12 && t < 34; i++) { float s = t / 60, quick = 1 + 2.4f * A(i, 8); var go = b.Way * quick * .6f + across * ((A(i, 9) - .5f) * 2.6f * quick) + new Vector3(0, .8f + 1.8f * A(i, 10), 0); var p = on + go * s - new Vector3(0, 4.9f * s * s, 0) + seen * .1f; if (p.Y > Ground.Height(p.X, p.Z)) Flame(p, (.05f + .07f * A(i, 11)) * (1 - t / 34), i * .61f, .4f * MathF.Sin(i * 3f)); }
            if (cards.Count > 0) canvas.Scene.Batches.Add(new(Yokai.LanternLook.Flame, [.. cards]) { Passes = RenderPass.Transparent });
            canvas.Lights.Add(LocalLight.Point(on + seen * .25f + new Vector3(0, .15f, 0), new Vector3(1, .46f, .14f) * ((.5f + 1.6f * burst) * left * Skies.Candle.Flicker(time)), 9, shadows: false) with { Scatter = .4f });
        }
    }
}
