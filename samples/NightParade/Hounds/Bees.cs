using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The humming tree. An old pear in bloom, and in its trunk so much honey that it runs down the bark. Wet leaves at its foot, lit, make a smoke that goes up past the hole: the hum sinks while it lasts, and it takes its time. Whoever reaches in early is stung.
/// Whoever reaches in at the right moment hears the hum stop altogether, and then has to stand quite still. One comb they let go. For the second they come along, as far as the smoke, or as far as one can run.
/// Points are metres from the trunk, Z towards whoever comes from the road.
/// Facts: "astray.bees" how it ended: one or two; "bees.honey" is the day on which the dog has something to do with your hand.
/// </summary>
internal sealed class Bees
{
    private static readonly ConditionalWeakTable<ProjectGame, Bees> Games = []; public static Bees Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);

    public const float Level = 8.55f; private static Vector3? _front; private static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Bees, Astray.Bees.Length - 6) - Astray.Bees.To)); public static Vector3 Middle => Astray.Bees.To with { Y = Level };
    internal static Vector3 Beside => World(Heap.X + .2f, 0, Heap.Z + .75f); public static Vector3 World(float x, float y, float z) { var f = Front; return Middle + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); }
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Bees.To.X, dz = z - Astray.Bees.To.Z, d = dx * dx + dz * dz; if (d > 49) return land; float t = Math.Clamp((7 - MathF.Sqrt(d)) / 4, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) => Far(p, Astray.Bees.To) < 1.8f || Far(p, World(Heap.X, 0, Heap.Z)) < .7f;
    public static IEnumerable<Pillar> Solids() { yield return new(Middle, 1.12f, 5, Pillar.Post); }
    public static PlacedPlant Crown => new(Astray.Bees.To.X, Astray.Bees.To.Z) { Height = Level - .10f, Scale = Big, Turn = MathF.Atan2(Front.X, Front.Z) - Side, Tint = new(1.10f, 1.02f, .92f), Rank = 0 };
    /// <summary>Which side of the tree the hole is on, between two roots.</summary>
    private const float Big = 1.25f, Side = .62f; private const int Fine = 25;
    /// <summary>How far out the bark is around the hole.</summary>
    private static readonly Lazy<float[,]> Skin = new(() =>
    {
        var all = new float[Fine, Fine]; for (int i = 0; i < Fine; i++) for (int k = 0; k < Fine; k++)
        {
            float x = -.6f + 1.2f * i / (Fine - 1), y = .30f + 1.7f * k / (Fine - 1), low = -1.3f, high = 1.3f; var at = default(Vector3); for (int n = 0; n < 12; n++) { float a = (low + high) / 2; var p = Broadleaf.Eldest.Bark(MathF.PI - a - Side, (y + .10f) / Big) * Big; at = Vector3.Transform(p, Matrix4x4.CreateRotationY(-Side)); if (at.X < x) low = a; else high = a; } all[i, k] = at.Z;
        }
        return all;
    });
    private static float Out(float x, float y) { float a = Math.Clamp((x + .6f) / 1.2f, 0, .999f) * (Fine - 1), b = Math.Clamp((y - .30f) / 1.7f, 0, .999f) * (Fine - 1); int i = (int)a, k = (int)b; var s = Skin.Value; return Mix(Mix(s[i, k], s[i + 1, k], a - i), Mix(s[i, k + 1], s[i + 1, k + 1], a - i), b - k); }
    private static readonly Vector3 Hole = new(.0f, 1.28f, 1.02f), Heap = new(.55f, 0, 1.75f);

    internal enum Does { Hums, Holds, Angry, Over }
    public Does Now { get; private set; } private int _since, _lit = -1, _combs; private Vector3 _stood; private float _look;
    /// <summary>From 0, when all of them are about, to 1, when they sleep on the combs.</summary>
    public float Calm { get; private set; } public Vector3 Swarm { get; private set; } public Vector3 SwarmBefore { get; private set; } internal bool Smokes => _lit is >= 0 and < Burns; private const int Burns = 60 * 58;
    private void Do(Does does) { (Now, _since) = (does, 0); }

    public static void Tick(ProjectGame w) { if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Middle); if (far > 95) { if (Games.TryGetValue(w, out _)) Games.Remove(w); return; } Of(w).Lives(w, w.Hunter, far); }
    private void Lives(ProjectGame w, Blade.Hunter h, float far)
    {
        _since++; SwarmBefore = Swarm; if (_lit >= 0) _lit++; if (_lit > Burns) _lit = -1; if (_combs == 0 && w.Fact("astray.bees") != "") _combs = w.Fact("astray.bees") == "two" ? 2 : 1; var hole = World(Hole.X, Hole.Y, Hole.Z); bool quiet = Tale.Quiet.Here(w);
        // The smoke needs twenty seconds, and the leaves are gone after a minute. One hears both.
        float calm = Smokes ? Math.Clamp((_lit - 200) / 1000f, 0, 1) * Math.Clamp((Burns - _lit) / 500f, 0, 1) : 0; Calm += (calm - Calm) * .02f; if (Smokes && _lit % 170 == 40 && far < 20) w.Cue("hiss", World(Heap.X, .1f, Heap.Z), .5f);
        if (Now is Does.Hums or Does.Over && w.Tick % 76 == 0 && far < 34 && !quiet) w.Cue("bees", hole, (.95f - .72f * Calm) * (h.Feet.Y > 0 ? 1 : 1));
        switch (Now)
        {
            case Does.Holds:
                // Nothing at all is to be heard. Whoever moves now is what they have been waiting for.
                if (_since == 1) (_stood, _look) = (h.Feet, (float)h.Yaw); if (_since == 74) w.Tell("The humming stops.", 170); if (_since > 40 && _since % 60 == 0) w.Cue("ear-hum", h.Eyes, .05f);
                if (_since > 34 && (Far(h.Feet, _stood) > .16f || MathF.Abs((float)h.Yaw - _look) > .5f) || w.Rival != null) { Wake(w, h); break; }
                if (_since < 60 * 5) break; w.Cue("bees", hole, .3f); w.Cue("wet-drag", hole, .25f); Comb(w, h); break;
            case Does.Angry:
                var to = h.Eyes - new Vector3(0, .15f, 0) - Swarm; float near = Length(to); if (near > .1f) Swarm += Scale(Unit(to), MathF.Min(near, _since < 40 ? .02f : .066f)); if (_since % 40 == 0) w.Cue("bees-angry", Swarm, 1);
                bool smoke = Smokes && Calm > .25f && Far(h.Feet, World(Heap.X, 0, Heap.Z)) < 1.5f; if (near < 1.1f && !smoke && _since % 34 == 0) { h.Health = MathF.Max(1, h.Health - 6); h.Shake = MathF.Max(h.Shake, .16f); w.Cue("sting", h.Eyes, .6f); if (_since % 136 == 0) w.Cue("yelp", w.Dog.Feet, .35f); }
                if (smoke && _since > 60) { w.Once("In the smoke they lose you.", 200); Do(Does.Over); } else if (_since > 60 * 17 || Far(h.Feet, Middle) > 48) { w.Once("They turn back, all at the same moment.", 220); Do(Does.Over); } break;
            case Does.Over: Swarm += Scale(hole - Swarm, .03f); if (_since > 160) Do(Does.Hums); break;
        }
        if (_licks > 0 && --_licks % 130 == 60) { w.Cue("lick", w.Dog.Feet + new Vector3(0, .5f, 0), .8f); if (_licks < 400) w.Once("The dog cleans your hand, one finger after the other. He does not leave out the glove.", 330); }
    }
    private int _licks;
    private void Wake(ProjectGame w, Blade.Hunter h) { w.Cue("bees-angry", World(Hole.X, Hole.Y, Hole.Z), 1.2f); w.Cue("gasp", h.Eyes, .8f); w.Cue("bark", w.Dog.Feet, .8f); h.Health = MathF.Max(1, h.Health - 9); h.Shake = .4f; Swarm = SwarmBefore = World(Hole.X, Hole.Y, Hole.Z + .1f); Do(Does.Angry); }
    private void Comb(ProjectGame w, Blade.Hunter h)
    {
        _combs++; w.Facts["astray.bees"] = _combs > 1 ? "two" : "one"; w.Facts["bees.honey"] = Astray.Day(w); h.Health = 100;
        if (_combs == 1) { w.Tell("A comb as long as your hand. It is warm, and it runs down to the elbow.", 330); _licks = 620; Do(Does.Hums); } else { w.Charms++; w.Tell("Something is grown into the wax: a charm. They had not finished with it.", 330); Wake(w, h); }
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Tale.Quiet.Here(w) || Far(w.Hunter.Feet, Middle) > 6 || !Games.TryGetValue(w, out var n) || n.Now != Does.Hums) yield break;
        if (!n.Smokes && n._combs < 2) yield return new("bees.light", World(Heap.X, .22f, Heap.Z), "Light the wet leaves", g => { var t = Of(g); t._lit = 0; g.Cue("strike", World(Heap.X, .2f, Heap.Z), .7f); g.Once("They only smoke. It goes up along the bark.", 240); }) { Reach = 2.5f };
        if (n._combs < 2 && n._since > 90) yield return new("bees.reach", World(Hole.X, Hole.Y, Hole.Z + .1f), n._combs == 0 ? "Reach into the tree" : "Reach in once more", g => { var t = Of(g); g.Cue("cloth", g.Hunter.Eyes, .5f); if (t.Calm < .72f) t.Wake(g, g.Hunter); else t.Do(Does.Holds); }) { Reach = 2.0f };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 8100 + row); private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Look Bark = new("cedar", new Wear(.6f, .4f, .2f) { Uneven = 1, Tint = new(.30f, .31f, .34f, 1) }), Pale = new("cedar", new Wear(.2f, .2f) { Uneven = .6f, Tint = new(.86f, .66f, .42f, 1) }), Dark = new("castiron", default) { Plain = new(new(.035f, .016f, .008f, 1), 0, 1) }, Wax = new("lacquer", default) { Plain = new(new(.80f, .42f, .07f, 1), 0, .45f, new(.030f, .011f, .001f)) }, Honey = new("lacquer", default) { Plain = new(new(.86f, .38f, .03f, 1), 0, .12f, new(.050f, .017f, .001f)) },
        Petal = new("washi", new Wear(.05f, 0) { Uneven = .5f, Both = true, Tint = new(1.0f, .78f, .76f, .85f) }), Wet = new("washi", new Wear(.1f, .3f) { Uneven = .8f, Both = true, Tint = new(.24f, .13f, .08f, .9f) }), Body = new("lacquer", default) { Plain = new(new(.62f, .32f, .035f, 1), 0, .7f, new(.012f, .005f, .0004f)) }, Band = new("lacquer", default) { Plain = new(new(.03f, .018f, .02f, 1), 0, .7f) }, Wing = new("washi", new Wear(0, 0) { Both = true, Tint = new(.80f, .86f, .95f, .9f) });
    /// <summary>The hole with its thick lip, three combs, what has run out of them, and the marks of whoever comes for it otherwise.</summary>
    private static Vector3 On(float x, float y) => V(Hole.X + x, Hole.Y + y, Out(Hole.X + x, Hole.Y + y) + .012f);
    /// <summary>Three combs, one before the other, with the open cells darker than their rims. The left one goes first.</summary>
    private static readonly House[] Combs = [.. Enumerable.Range(0, 3).Select(k => new House("bees-comb" + k, (m, _, _) => { float x0 = -.115f + .115f * k, w = .105f, l = k == 1 ? .60f : .46f, z = k == 1 ? .055f : .025f; m.Sheet(Wax, (u, v) => { float y = .31f - l * v, wide = w * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(v, 5)), .5f); return On(x0 + (u - .5f) * 2 * wide, y) + V(0, 0, z + .030f * (1 - 4 * (u - .5f) * (u - .5f))); }, 12, 26, Vector3.UnitZ, (u, v) => new(u, v), (u, v) => { int row = (int)(v * 13); float a = (u * 5 + .5f * (row % 2)) % 1 - .5f, b = v * 13 % 1 - .5f; bool cell = a * a + b * b < .13f; float full = Dice(row * 9 + (int)(u * 5 + .5f * (row % 2)) + k * 200, 2); var deep = Vector3.Lerp(V(1.05f, 1.35f, 2.6f), V(.86f, .62f, .40f), MathF.Pow(v, .7f)); return new(deep * (cell ? full > .45f ? .55f : 1.25f : 1), 1); }); }, 2.2f) { Casts = 0b0011, Joined = 0 })];
    private static readonly House Mouth = new("bees-mouth", (m, _, _) =>
    {
        // All of it lies on the bark as it is.
        Vector3 Lip(float a) => On(MathF.Cos(a) * .27f, MathF.Sin(a) * .40f); float Thick(float a) => .095f + .022f * MathF.Sin(a * 3 + 1) + .012f * MathF.Sin(a * 7);
        m.Tube(Bark, [.. Enumerable.Range(0, 25).Select(i => Lip(i * MathF.Tau / 24))], t => Thick(t * MathF.Tau), V(1.05f, 1.02f, 1.0f), 8, null, 4); m.Sheet(Dark, (u, v) => On(MathF.Cos(u * MathF.Tau) * .28f * v, MathF.Sin(u * MathF.Tau) * .41f * v) + V(0, 0, .004f), 20, 2, Vector3.UnitZ, (u, v) => new(u, v));
        for (int i = 0; i < 5; i++) { float a = 4.05f + .32f * i, l = .12f + .55f * Dice(i, 3); var top = Lip(a); float x = top.X; m.Tube(Honey, [top + V(0, .07f, .055f), top + V(0, .0f, Thick(a) + .004f), top + V(.01f, -.09f, Thick(a) * .85f), On(x + .02f, top.Y - Hole.Y - .09f - l) + V(0, 0, .055f)], t => .013f + .015f * t * t, null, 7, null, i, true); }
        // Five claws have been over the lip, on both sides.
        for (int k = 0; k < 2; k++) for (int i = 0; i < 5; i++) { float a = (k == 0 ? 2.45f : .15f) + i * .115f, f = Thick(a); var at = Lip(a); var out_ = V(MathF.Cos(a), MathF.Sin(a) * .8f, 0); m.Tube(Pale, [at - out_ * f * .7f + V(0, 0, f * .72f), at + V(0, -.02f, f * 1.0f), at + out_ * f * .75f + V(0, -.05f, f * .70f), at + out_ * f * 1.02f + V(0, -.08f, f * .1f)], t => .012f * MathF.Sin(MathF.PI * (.12f + .8f * t)) + .004f, Vector3.One * (1.0f + .25f * Dice(k * 5 + i, 6)), 5, null, i, true); }
    }, 2.6f) { Casts = 0b0011, Joined = 0 };
    private static readonly House Leaves_ = new("bees-leaves", (m, _, _) => { for (int i = 0; i < 34; i++) { float a = i * 2.4f, r = .34f * MathF.Sqrt((i + .5f) / 34), y = .20f * (1 - r * r / .13f) + .012f; var at = Heap + V(MathF.Sin(a) * r, y, MathF.Cos(a) * r); float t = Dice(i, 7) * 6, l = .12f + .07f * Dice(i, 8); var on = V(MathF.Sin(t), .3f * (Dice(i, 9) - .5f), MathF.Cos(t)); var side = V(on.Z, .2f, -on.X); m.Sheet(Wet, (u, v) => at + on * (l * (v - .5f)) + side * ((u - .5f) * l * .8f * MathF.Sin(MathF.PI * (.04f + .92f * v))) + V(0, .03f * MathF.Abs(u - .5f), 0), 2, 5, Vector3.UnitY, (u, v) => new(u * .3f, v * .3f), (_, _) => new(Vector3.Lerp(V(1.5f, 1.1f, .8f), V(.7f, .75f, 1.0f), Dice(i, 10)), 1)); } }, 1f) { Casts = 0b0011, Joined = 0 };
    /// <summary>Blossom that heavy feet have trodden into the ground, in patches as large as a plate.</summary>
    private static readonly House Trodden = new("bees-blossom", (m, _, _) => { for (int i = 0; i < 22; i++) { float a = i * 2.4f, r = .42f * MathF.Sqrt((i + .5f) / 22), t = Dice(i, 11) * 6, l = .07f + .06f * Dice(i, 12); var at = V(MathF.Sin(a) * r, .014f + .010f * Dice(i, 13), MathF.Cos(a) * r * .7f); m.Sheet(Petal, (u, v) => { float b = u * MathF.Tau; return at + V(MathF.Sin(b + t) * v * l, .012f * v * MathF.Sin(b * 2 + i), MathF.Cos(b + t) * v * l * .7f); }, 7, 1, Vector3.UnitY, (u, v) => new(u * .2f, v * .2f), (_, v) => new(Vector3.Lerp(V(.62f, .50f, .52f), V(1.1f, 1, 1), Dice(i, 14)) * (.8f + .3f * v), 1)); } }, .6f) { Casts = 0b0011, Joined = 0 };
    private static readonly House Bee = new("bee", (m, _, _) => { m.Stone(Body, default, V(.030f, .028f, .046f), 0, 0, null, 9); m.Stone(Band, V(0, .001f, .012f), V(.032f, .030f, .012f), 0, 0, null, 6); foreach (int s in (int[])[-1, 1]) m.Sheet(Wing, (u, v) => V(s * (.006f + .040f * v), .014f + .018f * v, -.004f + (u - .5f) * .028f * MathF.Sin(MathF.PI * (.15f + .8f * v))), 1, 2, Vector3.UnitY, (u, v) => new(u, v)); }, .1f) { Casts = 0b0011, Joined = 0 };
    private static readonly Lazy<Instance[]> Way = new(() => { var l = Astray.Bees; var all = new List<Instance>(); int k = 0; for (float s = 4; s < l.Length + .1f; s += 2.6f + 2.2f * Dice(k, 15), k++) { var on = Astray.On(l, s); var p = Ground.On(Astray.Point(l, MathF.Min(s, l.Length - 1.8f)) + Scale(Right(on), k % 2 == 0 ? -.28f : .28f)); all.Add(new(Matrix4x4.CreateScale(.7f + .5f * s / l.Length) * Matrix4x4.CreateRotationY(MathF.Atan2(on.X, on.Z) + .5f * Dice(k, 16)) * Wayside.Tilt(p) * Matrix4x4.CreateTranslation(p), Vector4.One)); } return [.. all]; });

    private const int Many = 74; private readonly Instance[] _bees = new Instance[Many];
    private static readonly PuffField Smoke = new(40, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.6f });
    public static IEnumerable<Action> Parts() { yield return () => { while (Mouth.Ahead()) { } }; yield return () => { foreach (var h in (House[])[.. Combs, Leaves_, Trodden, Bee]) while (h.Ahead()) { } _ = Way.Value; }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Far(canvas.Eye, Middle) < 110) Trodden.Many(canvas, [.. Way.Value.Where(i => Vector3.DistanceSquared(i.Model.Translation, canvas.Eye) < 34 * 34)], "bees-way"); var place = Matrix4x4.CreateRotationY(MathF.Atan2(Front.X, Front.Z)) * Matrix4x4.CreateTranslation(Middle);
        if (canvas.Sees(Middle, 3, 60)) { Mouth.Draw(canvas, place); int gone = w.Fact("astray.bees") switch { "one" => 1, "two" => 2, _ => 0 }; for (int k = 0; k < 3; k++) if (k != 0 && gone > 0 && (k == 2 || gone == 1) || gone == 0) Combs[k].Draw(canvas, place); if (Far(canvas.Eye, Middle) < 26) Leaves_.Draw(canvas, place); } if (!Games.TryGetValue(w, out var n) || Far(canvas.Eye, Middle) > 55 || Tale.Quiet.Here(w)) return;
        // Around the hole they come and go in long bows. Angry, they are a ball that rolls through the air.
        float t = canvas.Time, calm = n.Calm; bool angry = n.Now is Does.Angry or Does.Over; var ball = canvas.Between(n.SwarmBefore, n.Swarm); int many = angry ? Many : n.Now == Does.Holds ? 9 : (int)(46 - 34 * calm); var hole = World(Hole.X, Hole.Y, Hole.Z);
        int seen = 0; for (int i = 0; i < many; i++)
        {
            Vector3 At(float s) { float a = s * (1.1f + 1.3f * Dice(i, 17)) + i * 2.4f, b = s * (.7f + 1.1f * Dice(i, 18)) + i * 1.7f; if (angry && (i & 7) != 0) { float r = .34f + .42f * Dice(i, 19); return ball + V(MathF.Sin(a * 3) * r, MathF.Sin(b * 3.4f) * r * .7f, MathF.Cos(a * 2.6f) * r); } float o = (.20f + 1.25f * Dice(i, 20)) * (1 - .55f * calm) * (.55f + .45f * MathF.Sin(b * .6f)); return hole + Vector3.TransformNormal(V(MathF.Sin(a) * o, MathF.Sin(b) * o * .6f + .1f, MathF.Abs(MathF.Cos(a)) * o * .9f + .06f), place); }
            float slow = angry ? 1 : n.Now == Does.Holds ? .12f : 1 - .6f * calm; var at = At(t * slow); var on = At(t * slow + .03f) - at; float yaw = MathF.Atan2(on.X, on.Z); if (Vector3.DistanceSquared(at, canvas.Eye) > .45f) n._bees[seen++] = new(Matrix4x4.CreateScale(.72f, .72f + .3f * MathF.Sin(t * 90 + i), .72f) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at), Vector4.One);
        }
        Bee.Many(canvas, n._bees[..seen], "bees"); if (!n.Smokes) return; Smoke.Clear(); float burn = Math.Clamp(n._lit / 260f, 0, 1) * Math.Clamp((Burns - n._lit) / 400f, 0, 1); var from = World(Heap.X, .16f, Heap.Z); var up = World(-.35f, 2.9f, Hole.Z + .30f) - from;
        for (int i = 0; i < 40; i++) { float age = (t * .16f + i / 40f) % 1, a = i * 2.4f + t * .4f, wide = .06f + .38f * age; Smoke.Add(new Puff(from + up * age + V(MathF.Sin(a) * wide * .5f, 0, MathF.Cos(a) * wide * .5f), .10f + .42f * age, Vector3.Lerp(V(.80f, .82f, .86f), V(.60f, .66f, .80f), age), .46f * burn * Easing.Smooth(MathF.Min(1, age * 7)) * Easing.Smooth(MathF.Min(1, (1 - age) * 1.6f)), Dice(i, 21), 0, .25f + .6f * age, t, .3f)); } Smoke.Draw(canvas.Scene);
    }

    /// <summary>For looks: "close" before it, "smoke" with the leaves lit, "still" with a hand in it, "angry".</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; if (!words.Any(x => x is "close" or "smoke" or "still" or "angry")) return Astray.Stage(w, Astray.Bees, words); var n = Of(w); var at = Ground.On(World(.0f, 0, 2.45f)); if (words.Contains("smoke") || words.Contains("still")) (n._lit, n.Calm) = (1500, .95f); if (words.Contains("still")) n.Do(Does.Holds); if (words.Contains("angry")) { n.Swarm = n.SwarmBefore = World(0, 1.5f, 1); n.Do(Does.Angry); } var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
