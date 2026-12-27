using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// Four things that somebody has silenced, covered or let go out, because one of the great ones does not like them. Whoever puts one right is helped in the fight: see <see cref="Favour"/>.
/// The mouth of the kiln is stopped with moss, a cloth hangs over the mirror of the shrine, the bell under the eaves has no tongue, and the incense at the grave is cold.
/// They can be put right before the fight and in the middle of it.
/// </summary>
internal static class Repairs
{
    /// <summary>How long the kiln roars and the incense burns, in ticks. After as long again somebody has stopped the kiln once more, and new sticks can be lit.</summary>
    public const int Roars = 1000, Burns = 7200;
    private static long Since(ProjectGame w, string fact) => long.TryParse(w.Fact(fact), out long at) ? w.Tick - at : long.MaxValue;
    private static bool Again(ProjectGame w, string fact, int lasts) => Since(w, fact) is var t && (t < 0 || t > 2L * lasts);

    /// <summary>The kiln roars, and nobody hears what somebody thinks.</summary>
    public static bool Loud(ProjectGame w) => !Favour.None && Since(w, "kiln.open") is >= 0 and < Roars;
    /// <summary>The mirror in the shrine shows whoever looks into it.</summary>
    public static bool Bare(ProjectGame w) => !Favour.None && w.Fact("orchard.mirror") != "";
    /// <summary>The bell has its tongue again, and rings in every wind.</summary>
    public static bool Rings(ProjectGame w) => !Favour.None && w.Fact("wind.tongue") != "";
    /// <summary>Incense burns at the grave.</summary>
    public static bool Smokes(ProjectGame w) => !Favour.None && Since(w, "roots.incense") is >= 0 and < Burns;

    public static Vector3 Mouth => field == default ? field = Charcoal.On(2.66f, -.50f, .36f) : field;
    public static Vector3 Mirror => Shrine.On(0, 3.42f, 1.12f);
    /// <summary>The loop of the bell at the right front corner of the hall, and the end of the cord that hangs down from it.</summary>
    private static Vector3 Loop => LongHall.Cover(0, 1, .035f) - new Vector3(0, .95f, 0);
    public static Vector3 Bell => LongWind.Home.On(Loop.X, Loop.Y, Loop.Z);
    public static Vector3 Cord => LongWind.Home.On(Loop.X, 1.30f, Loop.Z);
    public static Vector3 Dish => Roots.Bed(0, 2.62f);

    // ---------------------------------------------------------------- the hands

    /// <summary>One of the seven kneels, or has not risen yet. Then the hands are for it.</summary>
    private static bool Knelt(ProjectGame w) => w.Running != null && w.Rival == null;
    public static IEnumerable<Handle> AtKiln(ProjectGame w)
    {
        if (Favour.None || Knelt(w) || Exact.Far(w.Hunter.Feet, Charcoal.Fire) > 9 || !Again(w, "kiln.open", Roars)) yield break;
        yield return new("kiln.open", Mouth, "Pull the moss out of the kiln", g => { g.Facts["kiln.open"] = g.Tick.ToString(); g.Cue("moss-out", Mouth, 1); g.Cue("kiln-roars", Mouth, 1); g.Once("The fire in the kiln takes a breath, and roars.", 240); }) { Reach = 2.8f, Fights = true };
    }
    public static IEnumerable<Handle> AtShrine(ProjectGame w)
    {
        if (Favour.None || Knelt(w) || w.Fact("orchard.mirror") != "" || Exact.Far(w.Hunter.Feet, Mirror) > 6) yield break;
        yield return new("orchard.mirror", Mirror, "Take the cloth off the mirror", g => { g.Facts["orchard.mirror"] = "1"; g.Cue("mirror-cloth", Mirror, 1); g.Once("On the cloth is the print of a very large hand.", 260); }) { Reach = 2.4f, Fights = true };
    }
    public static IEnumerable<Handle> AtHall(ProjectGame w)
    {
        if (Favour.None || Knelt(w) || w.Fact("wind.tongue") != "" || Exact.Far(w.Hunter.Feet, Cord) > 6) yield break;
        yield return new("wind.tongue", Cord, "Pull the tongue up into the bell", g => { g.Facts["wind.tongue"] = "1"; g.Cue("cloth", Cord, .6f); g.Cue("eaves-bell", Bell, 1); g.Once("The bell rings. It has not done that for a long time.", 260); }) { Reach = 2.4f, Fights = true };
    }
    public static IEnumerable<Handle> AtGrave(ProjectGame w)
    {
        if (Favour.None || Knelt(w) || w.Fact("roots.grave") == "closed" || Exact.Far(w.Hunter.Feet, Dish) > 6 || !Again(w, "roots.incense", Burns)) yield break;
        yield return new("roots.incense", Dish + new Vector3(0, .15f, 0), "Light the incense", g => { g.Facts["roots.incense"] = g.Tick.ToString(); g.Cue("incense", Dish, 1); g.Once("The smoke stands straight up. The roots beside it draw back a little.", 260); }) { Reach = 2.4f, Fights = true };
    }

    // ---------------------------------------------------------------- what one sees

    private static float Dice(int k) => Maker.Dice(k, 2917);
    private static readonly Look Moss = new("loam", new Wear(.2f, .1f) { Uneven = 1, Relief = 1.5f, Tint = new(.60f, 1.35f, .28f, 1) });
    private static readonly House Stopper = new("kiln-moss", (m, _, _) => { for (int i = 0; i < 15; i++) { float a = i * 2.4f, r = .36f * Sqrt(i / 15f); m.Stone(Moss, new(-.02f - .05f * Dice(i), Cos(a) * r, Sin(a) * r * 1.1f), new Vector3(.17f, .15f, .19f) * (.8f + .4f * Dice(i + 20)), i, .9f, null, 8); } }, .5f);
    private static readonly House Pulled = new("kiln-moss-out", (m, _, _) => { for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .34f * Sqrt(i / 9f); m.Stone(Moss, new(Cos(a) * r, .04f, Sin(a) * r), new Vector3(.17f, .10f, .17f) * (.7f + .5f * Dice(i + 40)), i, .9f, null, 8); } }, .5f);
    // Inside, behind the mouth, everything glows.
    private static readonly Mesh Inside = Glowing(); private static Mesh Glowing() { var m = new Maker(); m.Sheet(Looks.Ember, (u, v) => { float a = u * Tau; return new(.02f * (1 - v), Cos(a) * v * .30f, Sin(a) * v * .32f); }, 20, 4, -Vector3.UnitX, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v, (_, v) => new(new Vector3(1.6f - .7f * v), 1)); return m.Done()[0]; }
    private static ParticleEmitter[]? _kiln;
    public static void Kiln(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Mouth) > 70) return; long t = Since(w, "kiln.open"); bool loud = t is >= 0 and < Roars; if (!loud) { Stopper.Draw(canvas, Matrix4x4.CreateTranslation(Mouth)); return; }
        Pulled.Draw(canvas, Matrix4x4.CreateTranslation(Charcoal.On(2.25f, .10f))); canvas.Scene.Batches.Add(new(Inside, [new(Matrix4x4.CreateTranslation(Mouth + new Vector3(.02f, 0, 0)), Vector4.One)]) { Passes = RenderPass.Color });
        float now = t + canvas.Blend, strong = Min(1, now / 40) * Min(1, (Roars - now) / 240); _kiln ??= [new(EffectLibrary.Flames(.34f) with { Direction = Vector3.Normalize(new(-1, .55f, 0)) }, 61, Mouth, 0), new(EffectLibrary.Embers(.34f) with { Direction = Vector3.Normalize(new(-1, .8f, 0)) }, 62, Mouth, 0)]; foreach (var one in _kiln) { one.Advance(canvas.Time); if (strong > .3f) one.Draw(canvas.Scene); }
        canvas.Lights.Add(LocalLight.Point(Mouth + new Vector3(-.55f, .15f, 0), new Vector3(1, .42f, .12f) * (3.2f * strong * (1 + .10f * Sin(canvas.Time * 17) + .07f * Sin(canvas.Time * 31))), 15) with { Scatter = .3f, Falloff = 1.4f, Shadows = true, Near = 10 });
    }

    // The cloth over the mirror, with the hand of whoever has hung it there. And the same cloth on the boards.
    private static void Cloth(Maker m, Func<float, float, Vector3> at, Vector3 out_)
    {
        m.Sheet(Looks.Linen, at, 22, 26, out_, (u, v) => new(u * .5f, v * .95f), (_, _) => new(.92f, .86f, .74f, 1));
        // A palm and five long fingers, in soot. It lies a hair above the weave.
        void Print(float u, float v, float wide, float high, float lean) => m.Sheet(Looks.Dark, (a, b) => { float w = a * Tau, x = Cos(w) * b * wide, y = Sin(w) * b * high; var p = at(u + x + y * lean, v + y); return p + out_ * .004f; }, 14, 3, out_, (a, b) => new(a, b), (_, _) => new(.10f, .08f, .07f, 1));
        Print(.50f, .74f, .17f, .062f, 0); for (int i = 0; i < 4; i++) Print(.34f + .105f * i, .60f - (i is 1 or 2 ? .035f : 0), .040f, .085f, .25f * (1.5f - i)); Print(.76f, .73f, .045f, .055f, -1.6f);
    }
    private static readonly House Hung = new("mirror-cloth", (m, _, _) => Cloth(m, (u, v) =>
    {
        // Up behind the disc, over its rim, and down before it.
        float x = (u - .5f) * .50f, rim = .195f - .25f * x * x * 3, fold = .010f * Sin(u * 23) * Smooth_(Abs(v - .32f) * 2.4f); if (v < .28f) return new(x, rim - (.28f - v) * .9f, .045f + fold); if (v < .36f) { float a = (v - .28f) / .08f * PI; return new(x, rim + .012f * Sin(a), .045f * Cos(a)); }
        return new(x * (1 + .10f * (v - .36f)), rim - (v - .36f) * .72f, -.045f - .02f * (v - .36f) + fold);
    }, -Vector3.UnitZ), .4f);
    private static readonly House Down = new("mirror-cloth-down", (m, _, _) => Cloth(m, (u, v) => { float x = (u - .5f) * .55f, z = (v - .5f) * .80f; return new(x + .05f * Sin(v * 7), .016f + .022f * (1 + Sin(u * 9 + v * 5) * Cos(v * 11 - u * 4)), z + .05f * Sin(u * 6)); }, Vector3.UnitY), .5f);
    private static float Smooth_(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    public static void Shows(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Mirror) > 40) return; if (w.Fact("orchard.mirror") == "") Hung.Draw(canvas, Matrix4x4.CreateTranslation(Mirror)); else Down.Draw(canvas, Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(Shrine.On(.75f, 2.55f)));
    }

    // A tongue of iron with a strip of paper below it that the wind can hold.
    private static readonly House Tongue = new("bell-tongue", (m, _, _) =>
    {
        m.Turned(Looks.Iron, new(0, -.05f, 0), [new(0, 0), new(.022f, .004f), new(.030f, .020f), new(.018f, .040f), new(.007f, .055f), new(0, .056f)], null, 14); m.Tube(Looks.Rope, [new(0, -.05f, 0), new(0, -.20f, 0)], _ => .004f, null, 5);
        m.Sheet(Looks.Paper, (u, v) => new((u - .5f) * .11f, -.20f - v * .52f, .018f * Sin(v * 8)), 3, 16, Vector3.UnitZ, (u, v) => new(u * .2f, v), null);
        m.Sheet(Looks.Paper, (u, v) => new((u - .5f) * .11f, -.20f - v * .52f, .018f * Sin(v * 8) - .002f), 3, 16, -Vector3.UnitZ, (u, v) => new(u * .2f, v), null);
    }, .5f);
    private static readonly House Line = new("bell-cord", (m, _, _) => m.Tube(Looks.Rope, [Vector3.Zero, new(0, -1, 0)], _ => .010f, null, 6), .5f);
    public static void Hangs(Canvas canvas, ProjectGame w)
    {
        var bell = Bell; if (Vector3.Distance(canvas.Eye, bell) > 70) return; bool up = w.Fact("wind.tongue") != ""; float t = canvas.Time, long_ = up ? .04f : bell.Y - Cord.Y - .35f; var wind = LongWind.Blows(w); float swing = up ? .20f + .16f * Sin(t * 5.1f) + .07f * Sin(t * 8.3f) : .025f + .02f * Sin(t * 1.3f);
        var lean = Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(wind, Vector3.UnitY)), swing); var from = Matrix4x4.CreateTranslation(bell + new Vector3(0, .02f, 0)); Line.Draw(canvas, Matrix4x4.CreateScale(1, long_, 1) * lean * from, moves: true); Tongue.Draw(canvas, Matrix4x4.CreateScale(1.7f) * Matrix4x4.CreateTranslation(0, -long_, 0) * lean * from, moves: true);
    }

    // A dish of ash with old stubs. Round it nothing grows: a ring of pale earth, as wide as an arm is long.
    private static readonly House Cold = new("incense-cold", (m, fine, _) =>
    {
        Things.Put(fine, default, 0, q => Things.Incense(q, false), scale: 1.7f); m.Sheet(Looks.Ash, (u, v) => { float a = u * Tau, r = v * (.50f + .05f * Sin(a * 5) + .04f * Sin(a * 9)); var p = Roots.Bed(Cos(a) * r, 2.62f + Sin(a) * r) - Dish; return p + new Vector3(0, .055f * (1 - v * v * v * v) - .015f, 0); }, 40, 8, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v, (_, v) => new(new Vector3(1.25f - .45f * v), 1));
    }, .7f), Sticks = new("incense-lit", (m, _, _) => Things.Incense(m), .3f);
    private static ParticleEmitter? _smoke;
    public static void Burning(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Dish) > 30) return; Cold.Draw(canvas, Matrix4x4.CreateTranslation(Dish)); if (Since(w, "roots.incense") is not (>= 0 and < Burns)) return;
        Sticks.Draw(canvas, Matrix4x4.CreateScale(1.7f) * Matrix4x4.CreateTranslation(Dish + new Vector3(0, .004f, 0))); _smoke ??= new(EffectLibrary.Smoke(.07f, .60f).Layers[0].Effect with { Speed = new(.35f, .5f), Direction = Vector3.UnitY }, 77, Dish + new Vector3(0, .40f, 0), 0); _smoke.Advance(canvas.Time); _smoke.Draw(canvas.Scene);
        canvas.Lights.Add(LocalLight.Point(Dish + new Vector3(0, .45f, 0), new Vector3(1, .46f, .16f) * (.55f + .04f * Sin(canvas.Time * 3)), 4.5f, false) with { Scatter = .25f });
    }
}
