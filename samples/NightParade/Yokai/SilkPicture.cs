using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Yokai;

using Bone = Mantis.Rendering.Bone;

/// <summary>What moves at the house of <see cref="Silk"/>: threads, the reel and two hands, a shadow on the paper, what is pulled in, the bundles, and the girls. She herself is never seen whole. It decides nothing.</summary>
internal sealed class SilkPicture
{
    private static readonly ConditionalWeakTable<ProjectGame, SilkPicture> All = [];
    public static void Draw(ProjectGame w, Canvas canvas) => All.GetValue(w, _ => new()).Show_(w, canvas);

    // ---------------------------------------------------------------- made ahead

    private static Task? _coming; private static IEnumerator<House>? _parts; private static int _pictures;
    private static IEnumerable<(string Id, Folk.Likeness.Kind Dressed, bool Sits)> Girls_ => Girl.SelectMany(g => (IEnumerable<(string, Folk.Likeness.Kind, bool)>)[(g, Folk.Likeness.Kind.Within, false), (g, Folk.Likeness.Kind.Within, true)]);
    /// <summary>Begin with it.</summary>
    public static void Early() => _coming ??= Backstage.Run(() => { foreach (var h in SilkHouse.All) while (h.Ahead()) { } _ = Panes[0].Value; _ = Panes[1].Value; _ = Lady.Parts.Count; foreach (var piece in Folk.People.Ahead([.. Girls_])) piece(); });
    /// <summary>All of it is made while one is still far away: beside the game on a computer, and one house in every few pictures in a browser.</summary>
    public static bool Stands(Canvas canvas)
    {
        float far = Vector3.Distance(canvas.Eye, SilkHouse.Home.At); if (far > 420) return false;
        if (OperatingSystem.IsBrowser()) { _parts ??= SilkHouse.All.GetEnumerator(); if (++_pictures % 4 == 0 && _parts.Current?.Ahead() != true && _parts.MoveNext()) _parts.Current!.Ahead(); return far < 200; }
        Early();
        if (_coming!.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null || far < 90) _coming.Wait(); return _coming.IsCompleted;
    }

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static ShaderMaterial Screen => field ??= Paper_(null);
    private static ShaderMaterial Rent => field ??= Paper_(false);
    private static ShaderMaterial Paper_(bool? depth) => Files.Surface("yokai_silkscreen").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f) { Translucency = new(.1f) }, new MaterialState { Blend = MaterialBlend.Opaque, DepthWrite = depth, Cull = MaterialCull.None });
    private static readonly Lazy<(string Name, Mesh Mesh)[]>[] Panes = [new(() => [.. SilkHouse.Panes(Screen, Screen, false)]), new(() => [.. SilkHouse.Panes(Screen, Rent, true)])];
    private static SkinnedModel? _lady; internal static SkinnedModel Lady => _lady ??= Drowned.Build("yokai_silkhand", new PbrMaterial(Vector4.One, 0, .45f) { Scatter = new(.12f, .045f, .028f), ScatterDepth = .0022f, Translucency = new(.02f) });
    // Bright enough to be found by whoever looks down, in the light of a lantern as well as in that of the sun.
    private static readonly Mesh Line = Solid.Cylinder(1, 1, 5).With(new PbrMaterial(new(.92f, .90f, .84f, 1), 0, .24f, new(.018f, .017f, .015f)));
    private static readonly Look Sleeve_ = new("canvas", new Wear(.08f, 0) { Uneven = .5f, Both = true, Tint = new(.19f, .125f, .185f, .3f), Thin = new(.10f, .05f, .09f) }), Lining = new("canvas", new Wear(0, 0) { Both = true, Tint = new(.62f, .075f, .055f, .3f), Thin = new(.3f, .03f, .02f) });
    /// <summary>A sleeve as it hangs from a forearm: the cuff is at zero, the arm goes along Z, and below it is the long pocket.</summary>
    private static readonly House Sleeve = new("silk-sleeve", (m, _, _) =>
    {
        void Bag(Look look, float less) => m.Sheet(look, (u, v) => { float a = u * Tau, z = -.02f + v * .52f, c = Cos(a), s = Sin(a), down = s < 0 ? Pow(-s, .8f) : 0, w = .078f - less + .03f * v; float hang = (.33f - .10f * v) * Clay.Smooth(0, .10f, v + .05f); return new(c * w * (1 - .55f * down) + .010f * Sin(z * 19 + a * 2) * down, s >= 0 ? s * (.068f - less) : -down * (hang - less) - .015f * Sin(z * 23) * down, z + .020f * down * Sin(a * 3)); }, 40, 26, Vector3.UnitY, (u, v) => new(u * .8f, v * .52f), (u, v) => new(Vector3.One * (.82f + .18f * Maker.Wave(u * 9, v * 5, 4300)), 1), (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), Sin(a), 0)) < 0 ? -n : n; });
        Bag(Sleeve_, 0); Bag(Lining, .006f);
    }, .6f) { Casts = 0b0001 };
    private static readonly House Shoulder = new("silk-shoulder", (m, _, _) => m.Tube(Sleeve_, [new(0, 0, 0), new(0, 0, .05f), new(0, -.01f, .16f), new(0, -.02f, .30f), new(0, -.02f, .44f)], t => .070f + .055f * t, null, 26, (t, a) => 1 + .05f * Sin(a * 4 + t * 7) + .03f * Sin(t * 22 + a), 0, true), .6f) { Casts = 0b0001 };
    // Whoever looks down for a thread sees a leg: an old tabi, a sandal of straw, a gaiter.
    private static readonly House Leg = new("silk-leg", (m, _, _) =>
    {
        Things.Put(m, new(0, .004f, -.045f), PI / 2, q => Things.Sandal(q, .27f));
        m.Sheet(Looks.Indigo, (u, v) => { float a = u * Tau, t = v * 1.5f, c = Cos(a), s = Sin(a); if (t < .75f) { float k = t / .75f, z = float.Lerp(-.165f, .015f, k), high = float.Lerp(.030f, .085f, Clay.Smooth(0, 1, k)), w = .040f * Sqrt(Clay.Smooth(-.12f, .35f, k)) * (1 - .12f * k); return new(c * w, .020f + Max(0, s) * high, z); } float up = (t - .75f) / .75f; return new(c * .043f, .06f + up * .05f + .03f * Max(0, s) * (1 - up), .015f + .03f * up + s * .05f * (1 - up * .3f)); }, 24, 26, Vector3.UnitY, (u, v) => new(u * .2f, v * .35f), (_, _) => new(.55f, .50f, .52f, 1), (u, v, n) => n.Y < -.2f ? -n : n);
        m.Tube(Looks.Indigo, [new(0, .07f, .042f), new(0, .17f, .045f), new(0, .22f, .052f), new(0, .30f, .056f), new(0, .34f, .058f)], t => .043f + .022f * Sin(Min(1, t * 1.25f) * PI * .62f), new(.50f, .45f, .46f), 18, (t, a) => 1 + .03f * Sin(t * 40), 0, true); foreach (float y in (float[])[.12f, .27f]) m.Lash(Looks.Rope, new(0, y, .047f + .02f * y), Vector3.UnitY, .050f + .03f * Min(y, .3f), .0032f, 3, false);
    }, .6f) { Casts = 0 };

    // Over them hangs a coat, so that one looks down along cloth and sees the feet come out from under it.
    private static readonly House Coat = new("silk-coat", (m, _, _) =>
    {
        Vector3 At(float u, float v) { float a = u * Tau, c = Cos(a), s = Sin(a), down = v * v * (3 - 2 * v), y = 1.10f - .80f * v, top = Sqrt(Min(1, v * 9)), w = (.14f + .10f * down) * top, d = (.105f + .115f * down) * top, fold = 1 + .055f * v * Sin(a * 7 + 1.5f * Sin(a * 2)) + .02f * v * Sin(a * 17); return new(c * w * fold, y + .012f * v * Sin(a * 3), .17f - .13f * v + s * d * fold); }
        m.Sheet(Looks.Indigo, At, 60, 30, Vector3.UnitY, (u, v) => new(u * 1.2f, v * .84f), (u, v) => new(new Vector3(.62f, .56f, .56f) * (.85f + .15f * Maker.Wave(u * 9, v * 4, 4360)), 1), (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), 0, Sin(a))) < 0 ? -n : n; });
        // The two halves lie one over the other in front, and a cord goes round them.
        m.Tube(Looks.Indigo, [.. Enumerable.Range(0, 15).Select(i => { float v = i / 14f; var p = At(.75f + .035f * v - .02f, v); return p + new Vector3(0, 0, -.006f); })], _ => .009f, new(.40f, .36f, .38f), 6); m.Tube(Looks.Hemp, [.. Enumerable.Range(0, 33).Select(i => At(i / 32f, .30f) * new Vector3(1.03f, 1, 1) + new Vector3(0, 0, -.004f))], _ => .010f, new(.50f, .44f, .36f), 6);
    }, .8f) { Casts = 0 };

    // ---------------------------------------------------------------- what this game shows

    private static readonly string[] Girl = ["suzu/silk", "nami/silk", "umi/silk"];
    private float _lamp = 1, _seen = -1, _phase, _quick; private readonly float[] _face = new float[9]; private readonly bool[] _faced = new bool[9]; private readonly List<Instance> _lines = [];
    private readonly Bone[][] _bones = new Bone[2][]; private readonly SkinPose?[] _poses = new SkinPose?[2]; private readonly Vector3[] _steps = new Vector3[2], _from = new Vector3[2]; private readonly float[] _lifts = [1, 1];

    private void Show_(ProjectGame w, Canvas canvas)
    {
        var home = SilkHouse.Home; float far = Vector3.Distance(canvas.Eye, home.At); if (far > 230 || !Stands(canvas)) return; var n = Silk.Of(w); var place = home.Place; float dt = Math.Clamp(canvas.Time - _seen, 0, .1f), t = n.Ticks + canvas.Blend; if (_seen < 0) dt = 3; _seen = canvas.Time;
        bool lit = n.Mood is Reeling.Reels or Reeling.Pulls or Reeling.Busy; _lamp = Math.Clamp(_lamp + (lit ? 1 : -1) * dt * (lit ? .6f : 3.5f), 0, 1); float glow = Homestead.Glow(canvas), flicker = 1 + .05f * Sin(canvas.Time * 9) * Sin(canvas.Time * 3.1f) + .03f * Sin(canvas.Time * 23);
        // The reel turns by itself, quicker when a thread is tight.
        float quick = n.Mood == Reeling.Reels ? 1 + 2.6f * float.Lerp(n.TautBefore, n.Taut, canvas.Blend) : n.Mood == Reeling.Pulls ? t < Silk.Strains ? 1.5f : 14 : 0; _quick += (quick - _quick) * (1 - Exp(-Min(dt, .1f) * 6)); _phase += Min(dt, .1f) * _quick * 2.6f;
        bool owned = CountToTen.Owned(w); if (owned) _lamp = CountPicture.Light(w, canvas); Paper(canvas, n, w, place, glow); if (far > 75) { (n.Mood == Reeling.Gone ? SilkHouse.Hangs : SilkHouse.Leans).Draw(canvas, place); return; }
        bool up = SilkHouse.Up(canvas.Eye); if (!up) (n.Mood == Reeling.Gone ? SilkHouse.Hangs : SilkHouse.Leans).Draw(canvas, place); if (owned) { for (int i = 0; i < 3 && !up; i++) if (i != 0) SilkHouse.Things_[i].Draw(canvas, Matrix4x4.CreateRotationY(i == 1 ? .5f : -.30f) * Matrix4x4.CreateTranslation(Silk.In(Silk.Yard(Silk.Weights[i].At.X, Silk.Weights[i].At.Z))) * place); return; } SilkHouse.Middle(n.Torn).Draw(canvas, place);
        if (!up) Step(canvas, w, place); if (!up) Reel(canvas, n, w, place); Weights(canvas, n, w, t); if (far < 45) Threads(canvas, n, w, t); if (far < 28 && (up || Silk.Within(Silk.In(canvas.Eye)))) Loft(canvas, n, w, place); Outside(canvas, w);
        if (_lamp > .02f)
        {
            var warm = new Vector3(1, .52f, .22f) * _lamp * flicker; bool hers = n.Mood == Reeling.Busy; var lamp = hers ? new Vector3(4.5f, 1.15f, -.2f) : new(1.05f, F + .55f, .95f); canvas.Lights.Add(LocalLight.Point(Silk.To(lamp), warm * .85f, 11, far < 16) with { Scatter = .25f, Falloff = 1.35f });
            // What comes through the paper falls on the boards, the hands and the step.
            if (far < 40) canvas.Lights.Add(LocalLight.Point(Silk.To(hers ? new(2.1f, 1.3f, -.2f) : new(.9f, 1.75f, 3.05f)), warm * .15f, 7) with { Scatter = .12f, Falloff = 1.3f }); if (far < 22 && canvas.Eye.Y > Silk.To(new(0, 2.6f, 0)).Y) canvas.Lights.Add(LocalLight.Point(Silk.To(new(HoleX, SilkHouse.Loft - .3f, -2.85f)), warm * .75f, 9) with { Falloff = 1.2f });
        }
    }
    private const float F = SilkHouse.F, HoleX = -3.1f;

    private void Paper(Canvas canvas, Silk n, ProjectGame w, in Matrix4x4 place, float glow)
    {
        bool busy = n.Mood == Reeling.Busy; float show = _lamp * glow * 1.5f; foreach (var (name, mesh) in Panes[n.Torn && !CountToTen.Owned(w) ? 1 : 0].Value)
        {
            if (CountToTen.Owned(w)) { if (name is "low-left" or "low-right" or "over" or "her2") continue; canvas.Scene.Batches.Add(new(mesh, [new(place, new(show * (name.StartsWith("window") ? .4f : name.StartsWith("front") ? .12f : .6f), 0, 0, 0))]) { StaticTransforms = true, Id = $"home-silk-pane-{name}o", Passes = RenderPass.Color, Layers = Shades.Fine }); continue; }
            bool her = name.StartsWith("her"), front = name.StartsWith("front"), window = name.StartsWith("window"); float bright = window ? .55f : front || her ? busy ? 1.1f : .42f : busy ? .22f : 1; float does = n.Mood == Reeling.Reels || n.Mood == Reeling.Pulls && !her ? window || front || her ? 0 : 1 : busy && (her || front) ? 2 : 0;
            float extra = window && w.Fact("silk.left") != "" && n.Mood != Reeling.Gone ? 1.5f : 1; canvas.Scene.Batches.Add(new(mesh, [new(place, new(show * bright * extra, _phase, does, Min(3, _quick * .4f)))]) { StaticTransforms = true, Id = $"home-silk-pane-{name}{(n.Torn ? "t" : "")}", Passes = name == "torn" ? RenderPass.Transparent : RenderPass.Color, Layers = Shades.Fine });
        }
    }

    private void Step(Canvas canvas, ProjectGame w, in Matrix4x4 place)
    {
        var at = Silk.To(new(.9f, .268f, 5.04f)); if (!canvas.Sees(at, 2, 40)) return; bool turned = w.Fact("silk") == "opened"; var row = Matrix4x4.CreateRotationY(turned ? PI : 0) * Matrix4x4.CreateTranslation(turned ? -.03f : .03f, 0, 0);
        for (int i = 0; i < 9; i++) { var p = SilkHouse.Pairs(i); bool stone = i < 4; var foot = new Vector3(.9f + p.X - (stone ? 0 : .02f), stone ? .272f : 0, 5.04f + (stone ? -.06f : 0) + p.Z); if (!stone) foot.Y = Silk.In(Silk.Yard(foot.X, foot.Z, .062f)).Y; if (_pairs[i] is not { } pair) { int k = i; _pairs[i] = pair = new House("silk-pair" + i, (m, _, _) => { m.Spare = true; foreach (int s in (int[])[-1, 1]) Things.Put(m, new(s * .056f, 0, .014f * (Maker.Dice(k + s, 4310) - .5f)), PI / 2 + .12f * (Maker.Dice(k * 2 + s, 4311) - .5f), q => Things.Sandal(q, .205f * (.94f + .1f * Maker.Dice(k, 4312)))); }, .4f) { Casts = 0b0001 }; } pair.Draw(canvas, Matrix4x4.CreateRotationY((turned ? PI : 0) + .10f * (Maker.Dice(i, 4313) - .5f)) * Matrix4x4.CreateTranslation(foot) * place); }
        if (Silk.Nights(w) > 0) SilkHouse.Tenth.Draw(canvas, Matrix4x4.CreateRotationY(turned ? PI : 0) * Matrix4x4.CreateTranslation(1.38f, .272f, 4.98f) * place); _ = row;
    }
    private static readonly House?[] _pairs = new House?[9];

    // ---------------------------------------------------------------- the reel and the hands

    private static readonly Vector3 Reels = new(1.0f, F - .012f, 2.38f);
    private void Reel(Canvas canvas, Silk n, ProjectGame w, in Matrix4x4 place)
    {
        float hit = n.Mood == Reeling.Pulls ? Math.Clamp((n.Ticks + canvas.Blend - Silk.Strains - 34) / (Silk.Flies - 34), 0, 1) : n.Torn ? 1 : 0; bool stands = hit <= 0 && n.Mood is Reeling.Reels or Reeling.Pulls && hit <= 0; var at = Silk.To(Reels); if (!canvas.Sees(at, 1, 45)) return;
        // Where the post has been it lies on its side.
        var set = Matrix4x4.CreateRotationX(1.45f * hit) * Matrix4x4.CreateRotationY(.7f * hit) * Matrix4x4.CreateTranslation(Reels + new Vector3(1.1f * hit, .16f * hit + .35f * 4 * hit * (1 - hit), .45f * hit)); SilkHouse.Stand.Draw(canvas, set * place, moves: true); var axle = Matrix4x4.CreateRotationX(_phase) * Matrix4x4.CreateTranslation(0, .37f, 0) * set * place; SilkHouse.Wheel.Draw(canvas, axle, moves: true);
        if (!stands || _lamp < .3f) return; Pot(canvas, n);
        // She sits in the dark behind the low window. Her frame looks along -Z, out of the house.
        var her = Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(.9f, F, SilkHouse.Screen) * place; float draws = n.Mood == Reeling.Pulls ? Clay.Smooth(0, 20, n.Ticks) : 0;
        // Her left hand turns the crank. It is drawn in a mirror.
        var pin = new Vector3(-(-.10f - .285f), .37f - .012f - .10f * Cos(_phase), -(Reels.Z - SilkHouse.Screen) - .10f * -Sin(_phase)); var (on, hand, curl) = Limbs.Around(pin, new(-1, 0, 0), new(0, .92f, -.30f), .0125f); Arm(canvas, 0, on - Vector3.Transform(Limbs.Palm, hand) * .9f, hand, curl, new(.17f, .30f, .26f), Matrix4x4.CreateScale(-1, 1, 1) * her, .55f);
        // The right one lets the silk run between two fingers, from the pot to the reel.
        float runs = Sin(_phase * .23f), dips = Pow(Max(0, Sin(canvas.Time * .37f)), 10); var wrist = new Vector3(.30f + .035f * runs, .335f - .10f * dips + .008f * Sin(canvas.Time * 2.1f) + .10f * draws, -.36f - .06f * dips + .10f * draws); var feels = Limbs.Facing(new(-.30f + .5f * dips, -.30f - .35f * dips, -.90f), new(.32f, .90f, -.18f)); Arm(canvas, 1, wrist, feels, Pinch, new(.16f, .32f, .27f), her, .1f);
    }
    private static readonly float[] Pinch = [.45f, .30f, .35f, .30f, .42f, .62f, .40f, .50f, .66f, .42f, .60f, .60f, .36f, .72f, .52f, .30f, .10f];
    private void Arm(Canvas canvas, int which, Vector3 wrist, Quaternion turn, float[] curl, Vector3 shoulder, in Matrix4x4 at, float lifted)
    {
        const float size = .9f; var bones = _bones[which] ??= [.. Lady.Bones]; Drowned.Bend(bones, wrist, turn, shoulder, curl, size, lifted); var pose = _poses[which] ??= Lady.CreatePose(SkinningMode.Gpu); pose.SetLocal(bones); pose.AddTo(canvas.Scene, at, Vector4.One);
        var elbow = bones[0].Translation + Vector3.Transform(-Vector3.UnitZ, bones[0].Rotation) * Drowned.Upper * size; var z = Vector3.Normalize(elbow - wrist); var up = Vector3.Normalize(Vector3.UnitY - z * z.Y); var x = Vector3.Cross(up, z); var cuff = wrist + z * .085f; Sleeve.Draw(canvas, new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, cuff.X, cuff.Y, cuff.Z, 1) * at, moves: true, copy: which);
        // And the wide part of the same sleeve, from the elbow back into the dark.
        var back = Vector3.Normalize(bones[0].Translation - elbow); var over = Vector3.Normalize(Vector3.UnitY - back * back.Y); var side = Vector3.Cross(over, back); var from = elbow - back * .06f; Shoulder.Draw(canvas, new Matrix4x4(side.X, side.Y, side.Z, 0, over.X, over.Y, over.Z, 0, back.X, back.Y, back.Z, 0, from.X, from.Y, from.Z, 1) * at, moves: true, copy: which);
    }
    /// <summary>Steam from the pot, and the silk that comes out of it.</summary>
    private void Pot(Canvas canvas, Silk n)
    {
        var pot = Reels + new Vector3(-.62f, .13f, .05f); float runs = Sin(_phase * .23f); var fingers = new Vector3(.60f - .035f * runs, F + .30f, SilkHouse.Screen + .455f); var top = Reels + new Vector3(.02f + .05f * runs, .53f, .02f); _lines.Clear(); for (int i = 0; i < 3; i++) Between(canvas, Silk.To(pot + new Vector3(.03f * (i - 1), 0, .02f * i)), Silk.To(fingers), .0007f); Between(canvas, Silk.To(fingers), Silk.To(top), .0010f); Flush(canvas, "silk-runs");
        var at = Silk.To(pot); Puffs.Clear(); for (int i = 0; i < 12; i++) { float age = (canvas.Time * .55f + Maker.Dice(i, 4350)) % 1, a = Maker.Dice(i, 4351) * Tau; Puffs.Add(new Puff(at + new Vector3(Cos(a) * .07f * (1 + age) + .05f * age * Sin(canvas.Time * .7f), .05f + .50f * age, Sin(a) * .07f * (1 + age)), .035f + .13f * age, new(.86f, .84f, .80f), .13f * Clay.Smooth(0, .2f, age) * Clay.Smooth(1, .35f, age), Maker.Dice(i, 4352), 0, .3f + .6f * age, canvas.Time - age, .2f)); } Puffs.Draw(canvas.Scene);
    }
    private static readonly PuffField Puffs = new(24, new PuffStyle { Erosion = .5f, Translucency = .85f, Billows = 1.5f, Strokes = 1 });

    // ---------------------------------------------------------------- threads

    // A thread is thinner than a pixel from two metres on, so it grows with the distance, and is seen as a line and not as a row of dots.
    private void Between(Canvas canvas, Vector3 a, Vector3 b, float r, float strong = 1)
    {
        var way = b - a; float l = way.Length(); if (l < .002f) return; var mid = (a + b) / 2; float d = Vector3.Distance(mid, canvas.Eye), thick = Max(r, d * .0012f); strong *= Max(.42f, Pow(r / thick, .45f)); _lines.Add(new(Matrix4x4.CreateScale(thick, l * 1.02f, thick) * Canvas.Upright(way / l) * Matrix4x4.CreateTranslation(mid), new(strong, strong, strong, 1)));
    }
    private void Flush(Canvas canvas, string id) { if (_lines.Count > 0) canvas.Scene.Batches.Add(new(Line, [.. _lines]) { Id = id, Passes = RenderPass.Color, Layers = Shades.Fine }); _lines.Clear(); }

    /// <summary>One thread from her window over the edge of the boards to a point, as far as it has been let out.</summary>
    private void Run(Canvas canvas, int i, Vector3 to, float taut, float along = 1)
    {
        float own = Maker.Dice(i, 4320) - .5f, two = Maker.Dice(i, 4321) - .5f; var from = Silk.To(Silk.Mouth + new Vector3(.18f * own, -.10f + .10f * two, 0)); var end = Silk.In(to); Span<Vector3> path = stackalloc Vector3[27]; float slack = 1 - taut;
        var lip = new Vector3(float.Lerp(Silk.Mouth.X + .2f * own, end.X, .55f) + .25f * two * slack, F + .010f, 4.55f); bool over = end.Z > 4.6f && end.Y < F + .25f; int first = over ? 12 : 26; var a = over ? Silk.To(lip) : to;
        for (int k = 0; k <= first; k++) { float s = k / (float)first; var p = Vector3.Lerp(from, a, s); p.Y -= slack * (.16f + .05f * two) * 4 * s * (1 - s); p += Silk.To(new(.05f * slack * Sin(s * 7 + i * 2) * Sin(s * PI), 0, 0)) - Silk.To(default); var q = Silk.In(p); if (q.Y < F + .010f && q.Z < 4.56f) p.Y += F + .010f - q.Y; path[k] = p; }
        if (over) for (int k = 13; k <= 26; k++) { float s = (k - 12) / 14f; var p = Vector3.Lerp(a, to, s) + (Silk.To(new(slack * (.10f * Sin(s * 5 + i * 1.9f) + .04f * Sin(s * 13 + i)) * Sin(s * PI), 0, 0)) - Silk.To(default)); float land = Ground.Floor(p + new Vector3(0, .3f, 0)) + .068f, line = p.Y; p.Y = float.Lerp(Max(land, float.Lerp(line, land, Min(1, s * 5))), Max(land, line), taut); path[k] = p; }
        // Silk has no corners.
        for (int round = 0; round < 3; round++) { var last = path[0]; for (int k = 1; k < 26; k++) { var here = path[k]; path[k] = here * .5f + (last + path[k + 1]) * .25f; last = here; } }
        if (over) for (int k = 12; k < 26; k++) { float land = Ground.Floor(path[k] + new Vector3(0, .3f, 0)) + .018f; if (path[k].Y < land) path[k].Y = land; }
        path[26] = to; int n = (int)(along * 26); for (int k = 0; k < n; k++) Between(canvas, path[k], path[k + 1], .0011f, 1 + .5f * taut); if (n < 26) Between(canvas, path[n], Vector3.Lerp(path[n], path[n + 1], along * 26 - n), .0011f);
    }

    private void Threads(Canvas canvas, Silk n, ProjectGame w, float t)
    {
        var h = w.Hunter; float taut = float.Lerp(n.TautBefore, n.Taut, canvas.Blend), now = canvas.Turns; var feet = canvas.Between(h.FeetBefore, h.Feet); double yaw = double.Lerp(h.YawBefore, h.Yaw, canvas.Blend); var ahead = new Vector3(-(float)Math.Sin(yaw), 0, -(float)Math.Cos(yaw)); var right = Exact.Right(ahead); _lines.Clear();
        var eye = feet + new Vector3(0, float.Lerp(h.EyeBefore, h.Eye, canvas.Blend), 0); bool legs = (n.Threads > 0 || h.Pitch < -.55) && !h.Seated && canvas.Eye.Y - feet.Y < 2.2f && w.Hunter.Deck == null && Vector3.Distance(canvas.Eye, eye) < .8f; Legs(canvas, feet, ahead, right, legs, h.Crouched);
        if (n.Threads > 0)
        {
            // They go twice round the right ankle, one over the other.
            var ankle = h.Seated ? feet + ahead * .42f + right * .10f + new Vector3(0, .09f, 0) : _steps[1] + ahead * -.045f + new Vector3(0, .12f, 0); for (int i = 0; i < n.Threads; i++)
            {
                float since = now - n.Laid[i], along = Easing.Smooth(Math.Clamp(since / 70, 0, 1)); float y = -.035f + .013f * i, a0 = i * 1.3f; var knot = ankle + new Vector3(Cos(a0) * .055f, y, Sin(a0) * .055f); Run(canvas, i, knot, taut, along); if (since < 60) continue; float wound = Math.Clamp((since - 60) / 50, 0, 1); int parts = (int)(20 * wound);
                for (int k = 0; k < parts; k++) { float a = a0 + k * Tau / 10, b = a0 + (k + 1) * Tau / 10; Vector3 On(float q, int j) => ankle + new Vector3(Cos(q) * .056f, y + .010f * Sin(q + i) + .0022f * j / 10f, Sin(q) * .062f); Between(canvas, On(a, k), On(b, k + 1), .0011f, 1.2f); }
            }
        }
        if (n.Held > 0) { var hand = eye + right * .20f + ahead * .42f - new Vector3(0, .34f, 0); for (int i = 0; i < n.Held; i++) Run(canvas, i, hand + new Vector3(.01f * (i % 3), -.008f * i, 0), taut * .7f); }
        if (n.On >= 0)
        {
            var thing = Silk.Weights[n.On]; bool goes = n.Mood == Reeling.Pulls; var at = Thing(n, t, out _); var hold = goes ? Vector3.Transform(new Vector3(0, thing.High, 0), at) : Silk.Yard(thing.At.X, thing.At.Z, thing.High); float r = n.On switch { 0 => .05f, 1 => .13f, _ => .31f };
            for (int i = 0; i < n.With; i++) { Run(canvas, i, hold + new Vector3(0, .02f * (i - 2), 0), taut, 1); if (n.On == 1) for (int k = 0; k < 12; k++) { float a = k * Tau / 12, b = a + Tau / 12, y = thing.High + .022f * (i - 2); Between(canvas, Vector3.Transform(new Vector3(Cos(a) * r, y, Sin(a) * r), at), Vector3.Transform(new Vector3(Cos(b) * r, y, Sin(b) * r), at), .0011f); } }
        }
        // What was cut goes home by itself, and quickly.
        float gone = now - n.Parted; if (gone is >= 0 and < 34) for (int i = 0; i < n.PartedWere; i++) { float s = 1 - Easing.InQuad(gone / 34); Run(canvas, i, Vector3.Lerp(Silk.To(Silk.Mouth), n.PartedAt + new Vector3(0, .08f + .5f * Sin(gone / 34 * PI) * Maker.Dice(i, 4322), 0), s), .5f); }
        Flush(canvas, "silk-threads");
    }

    /// <summary>Two legs under the eyes. A foot stays where it is until the body has gone on, and then it is set down before it.</summary>
    private void Legs(Canvas canvas, Vector3 feet, Vector3 ahead, Vector3 right, bool show, bool low)
    {
        float dt = Math.Clamp(canvas.Time - _walked, 0, .1f); _walked = canvas.Time; float turn = Atan2(-ahead.X, -ahead.Z); for (int i = 0; i < 2; i++)
        {
            var rest = feet + right * ((i * 2 - 1) * .115f) + ahead * (i == 1 ? .17f : .10f); float off = Exact.Far(_steps[i], rest); if (off > 1.2f) { _steps[i] = rest; _lifts[i] = 1; }
            if (_lifts[i] >= 1 && off > (_lifts[1 - i] < 1 ? .55f : .16f)) { _lifts[i] = 0; _from[i] = _steps[i]; }
            if (_lifts[i] < 1) { _lifts[i] = Min(1, _lifts[i] + dt * 4.2f); float s = Easing.Smooth(_lifts[i]); _steps[i] = Vector3.Lerp(_from[i], rest + ahead * .08f * (1 - _lifts[i]), s); }
            _steps[i].Y = Ground.Floor(_steps[i] with { Y = feet.Y + .3f }) + (feet.Y < Silk.To(new(0, .25f, 0)).Y ? .030f : .002f) + (_lifts[i] < 1 ? .07f * Sin(_lifts[i] * PI) : 0); if (show && !low) Leg.Draw(canvas, Matrix4x4.CreateRotationY(turn + (i * 2 - 1) * -.10f) * Matrix4x4.CreateTranslation(_steps[i]), RenderPass.Color, true, i);
        }
        if (show && !low) Coat.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(feet), RenderPass.Color, true);
    }
    private float _walked;

    // ---------------------------------------------------------------- what she pulls in

    private static Matrix4x4 Thing(Silk n, float t, out float gone)
    {
        int k = n.On; var stands = Silk.Weights[k].At; var foot = Silk.In(Silk.Yard(stands.X, stands.Z)); gone = 0; float turn = k == 0 ? .1f : k == 1 ? .5f : -.30f; if (n.Mood != Reeling.Pulls) return Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot) * SilkHouse.Home.Place;
        // First it only leans and trembles. Then it lies down on its way and goes in with the top first.
        float way = Silk.Way(t); gone = way; var at = Silk.Path(k, way); var to = Silk.Path(k, Min(1, way + .05f)) - Silk.Path(k, Max(0, way - .05f)); float strain = Clay.Smooth(0, Silk.Strains, t), tilt = k == 2 ? 0 : .16f * strain + 1.25f * Clay.Smooth(0, .16f, way), shake = way <= 0 ? .008f * strain * Sin(t * 1.9f) : .03f * Sin(t * 1.3f); var dir = Vector3.Normalize(new Vector3(to.X, 0, to.Z)); var axis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, dir)); float rolls = k == 2 ? way * 24 : 0;
        at.Y = float.Lerp(foot.Y, at.Y, Min(1, way * 4)) + (way > 0 ? .10f * Abs(Sin(way * 13)) * (1 - way) : 0); return (k == 2 ? Matrix4x4.CreateTranslation(0, -.30f, 0) * Matrix4x4.CreateRotationX(-rolls) * Matrix4x4.CreateTranslation(0, .30f, 0) * Matrix4x4.CreateRotationY(Atan2(-dir.X, -dir.Z)) : Matrix4x4.CreateRotationY(turn)) * Matrix4x4.CreateFromAxisAngle(axis, tilt + shake) * Matrix4x4.CreateTranslation(at) * SilkHouse.Home.Place;
    }
    private void Weights(Canvas canvas, Silk n, ProjectGame w, float t)
    {
        for (int i = 0; i < 3; i++)
        {
            if (n.Took == i) { Left(canvas, n, i); continue; } bool goes = n.On == i && n.Mood == Reeling.Pulls; if (goes) { var at = Lands(n, i, t, Thing(n, t, out _)); SilkHouse.Things_[i].Draw(canvas, at, moves: true); continue; }
            var stands = Silk.Weights[i].At; if (w.Fact("silk") != "" && i == 1) { } var foot = Silk.In(Silk.Yard(stands.X, stands.Z)); SilkHouse.Things_[i].Draw(canvas, Matrix4x4.CreateRotationY(i == 0 ? .1f : i == 1 ? .5f : -.30f) * Matrix4x4.CreateTranslation(foot) * SilkHouse.Home.Place);
        }
    }
    /// <summary>On the last part of its way it turns into the place where it stays.</summary>
    private static Matrix4x4 Lands(Silk n, int i, float t, Matrix4x4 at)
    {
        float s = Clay.Smooth(.72f, 1, Silk.Way(t)); if (s <= 0) return at; var to = Lies(i, 0); return Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(at), Quaternion.CreateFromRotationMatrix(to), s)) * Matrix4x4.CreateTranslation(Vector3.Lerp(at.Translation, to.Translation, s));
    }
    private static Matrix4x4 Lies(int i, float jerk) => (i == 2 ? Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(2.15f + jerk, F, -1.0f) : Matrix4x4.CreateRotationZ(-1.50f) * Matrix4x4.CreateRotationY(.35f + jerk) * Matrix4x4.CreateTranslation(.95f + jerk, F + .15f, -1.15f)) * SilkHouse.Home.Place;
    /// <summary>One end of it still looks out of her room, and moves while she is at work.</summary>
    private static void Left(Canvas canvas, Silk n, int i)
    {
        float works = n.Mood == Reeling.Busy ? 1 : 0, t = canvas.Time, jerk = works * .05f * Pow(Max(0, Sin(t * 2.3f)), 6) * Sin(t * 31); SilkHouse.Things_[i].Draw(canvas, Lies(i, jerk), moves: true);
    }

    // ---------------------------------------------------------------- the loft

    private static bool Upstairs(ProjectGame w) { var p = Silk.In(w.Hunter.Feet); return Silk.Within(p) && Silk.Aloft(p); }
    private readonly float[] _turned = new float[9], _shook = new float[9]; private float _lofted;
    private void Loft(Canvas canvas, Silk n, ProjectGame w, in Matrix4x4 place)
    {
        string state = Silk.State(w); int girl = 0; float dt = Math.Clamp(canvas.Time - _lofted, 0, .1f); _lofted = canvas.Time; bool within = Upstairs(w) || w.Fact("silk") == ""; for (int i = 0; i < 9; i++)
        {
            int own = Silk.Breathes(i) ? girl++ : -1; var b = Silk.Bundles[i]; var at = new Vector3(b.X, SilkHouse.Loft + .09f + .10f * Maker.Dice(i, 4330), b.Y); if (n.Works == i && !_faced[i]) { var to = Silk.In(canvas.Eye) - at; _face[i] = Atan2(to.X, to.Z); _faced[i] = true; } if (!_faced[i]) _face[i] = _turned[i] = Atan2(-b.X * .2f, b.Y > 0 ? -1 : 1); _turned[i] += MathF.IEEERemainder(_face[i] - _turned[i], Tau) * (1 - Exp(-dt * 2.2f)); _shook[i] += ((n.Works == i ? 1 : 0) - _shook[i]) * (1 - Exp(-dt * 5));
            float open = state[i] == 'o' ? 1 : float.Lerp(n.OpenBefore[i], n.Open[i], canvas.Blend); var turn = Matrix4x4.CreateRotationY(_turned[i]); if (!canvas.Sees(Silk.To(at + new Vector3(0, 1, 0)), 1.3f, 26)) continue;
            // Three of them breathe, slowly, and not together.
            float breath = own >= 0 && state[i] == 'w' ? 1 + (1 - open) * .022f * Easing.Smooth(.5f + .5f * Sin(canvas.Time * 1.55f + i * 2.1f)) : 1, sway = .010f * Sin(canvas.Time * .6f + i * 1.7f) + _shook[i] * .012f * Sin(canvas.Time * 5); var hangs = Matrix4x4.CreateScale(breath, 1, breath) * Matrix4x4.CreateTranslation(0, -SilkHouse.Tall, 0) * Matrix4x4.CreateRotationX(sway) * Matrix4x4.CreateRotationZ(sway * .7f) * Matrix4x4.CreateTranslation(0, SilkHouse.Tall, 0) * turn * Matrix4x4.CreateTranslation(at) * place;
            // It opens in steps that the eye does not see, since the next one is laid over the last.
            float stage = open * (SilkHouse.Stages - 1); int k = Math.Min(SilkHouse.Stages - 1, (int)(stage + .5f)); if (state[i] == 'c') SilkHouse.Cut.Draw(canvas, hangs, moves: true, copy: i); else SilkHouse.Whites[k].Draw(canvas, hangs, moves: true, copy: i);
            if (i is 3 or 8 && open > .5f) SilkHouse.Robe.Draw(canvas, turn * Matrix4x4.CreateTranslation(at with { Y = SilkHouse.Loft }) * place, copy: i);
            if (own < 0 || !within || k < 1 && state[i] != 'c') continue; var ahead = Vector3.Normalize(Vector3.TransformNormal(new(0, 0, 1), turn * place)); var foot = Silk.To(at with { Y = SilkHouse.Loft + .012f }); if (state[i] == 'c') { Folk.People.Draw(canvas, new(Girl[own], foot + ahead * .30f, ahead, null, true, Asleep: true, Bow: .42f, Still: .8f, Within: true, Barefoot: true)); Stain(canvas, foot + ahead * .55f, i); continue; }
            float since = state[i] == 'o' ? canvas.Turns - n.Freed[i] : -1, steps = since < 0 ? 0 : Easing.Smooth(Math.Clamp((since - 30) / 80, 0, 1)); Folk.People.Draw(canvas, new(Girl[own], foot + ahead * (.62f * steps), ahead, since > 60 ? canvas.Eye : null, since > 125, Asleep: since < 25, Bow: since < 0 ? .10f : .16f * (1 - steps), Still: since < 0 ? 1 : 0, Within: true, Barefoot: true, Glides: since < 0));
        }
    }
    private static readonly House Spot = new("silk-spot", (m, _, _) => m.Sheet(new Look("ash", default) { Plain = new(new(.055f, .004f, .003f, 1), 0, .16f) }, (u, v) => { float a = u * Tau, r = v * (.17f + .05f * Maker.Wave(Cos(a) * 2, Sin(a) * 2 + 3, 4340)); return new(Cos(a) * r, .003f, Sin(a) * r * 1.3f); }, 36, 4, Vector3.UnitY, (u, v) => new(u, v)), .5f) { Casts = 0 };
    private static void Stain(Canvas canvas, Vector3 at, int i) => Spot.Draw(canvas, Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(at), RenderPass.Color, copy: i);

    // ---------------------------------------------------------------- afterwards

    /// <summary>They wait at the gap in the fence until it gets light, and then they go home, one behind the other.</summary>
    private static void Outside(Canvas canvas, ProjectGame w)
    {
        if (w.Fact("silk") == "" || w.Fact("silk.walked") != "" || Upstairs(w)) return; string s = Silk.State(w); int k = 0, own = 0; bool walks = w.Fact("silk.walk") != ""; for (int i = 0; i < 9; i++)
        {
            if (!Silk.Breathes(i)) continue; int who = own++; if (s[i] != 'o') continue; float gone = walks ? Max(0, (w.Hour - 5.4f) * 150 + canvas.Blend / 60 - 1.6f * k) * .95f : 0; var from = new Vector3(3.0f + .75f * k, 0, 11.7f + .25f * (k % 2)); var at = Silk.Yard(from.X + gone, from.Z + .8f * Easing.Smooth(Min(1, gone / 3)), 0); var on = Silk.Yard(from.X + gone + .5f, from.Z + .8f * Easing.Smooth(Min(1, (gone + .5f) / 3)), 0); k++;
            var ahead = gone > 0 ? Vector3.Normalize(Exact.Flat(on - at)) : Vector3.Normalize(Exact.Flat(Silk.To(default) - at)); Folk.People.Draw(canvas, new(Girl[who], at, ahead, gone > 0 ? null : canvas.Eye, Within: true));
        }
    }
}
