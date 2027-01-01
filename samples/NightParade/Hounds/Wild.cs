using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What lives far from people. A hind stands on her own bones. A wolf stands on those of a dog and a serow on those of a hind, but each has another shape, another coat and another weight. A goat lives with people, and stands on the bones of a serow.</summary>
internal enum Kin { Hind, Wolf, Serow, Boar, Shoat, Goat }

/// <summary>The skins of the wolf and the serow. They are made beside the game while one is still far away.</summary>
internal static class Pelts
{
    private static readonly string[][] Names = [["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"]];
    private static readonly Stock[] All = [.. Enum.GetValues<Kin>().Select(k => new Stock(Names[(int)k].Length, i => Grow(k, i)))]; internal static Stock Of(Kin kin) => All[(int)kin]; public static Stock.Poses Own(Kin kin) => Of(kin).Own();
    /// <summary>How large it is against the animal whose bones it has. A wolf of these mountains was small, and still a third larger than the dog.</summary>
    public static float Size(Kin kin) => kin switch { Kin.Wolf => 1.34f, Kin.Serow => .97f, Kin.Boar => 1.16f, Kin.Shoat => .44f, Kin.Goat => .83f, _ => 1 };
    /// <summary>Close, across a clearing, or so far off that the body of its shadow is enough: an edge of that one is less than two points of the picture then.</summary>
    public static int Level(Vector3 at, Vector3 eye, float close, float plain) { float far = Vector3.Distance(at, eye); return far < close ? 0 : far < plain ? 1 : 2; }
    public static int Shade(Kin kin) => Names[(int)kin].Length - 1;

    public static void Ahead(Kin kin) => All[(int)kin].Ready();
    /// <summary>Whether it can be drawn. In the studio one waits for it.</summary>
    public static bool Ready(Kin kin) => All[(int)kin].Ready(waits: true);

    private static SkinnedModel Grow(Kin kin, int level)
    {
        string name = Names[(int)kin][level];
        SkinnedModel Painted(string who, Frame? frame = null) => DogCoat.Grow(Kept.Load(who + name), DogLook.Skin, frame);
        if (kin == Kin.Wolf) return Painted("wolf-"); if (kin == Kin.Hind) return Painted("hind-", HindBody.Frame); if (kin == Kin.Serow) return Painted("serow-", HindBody.Short); if (kin == Kin.Goat) return Painted("goat-", HindBody.Short);
        if (kin == Kin.Boar) return Painted("boar-", BoarBody.Frame);
        // Her young wear the same body with stripes, a short face and no tusks yet.
        var part = Kept.Load("boar-" + name)[0]; var points = part.Mesh.Vertices.ToArray().Select(v => v with { Position = v.Color.Z is > 3.5f / 16 and < 4.5f / 16 ? BoarBody.Young(BoarBody.Nape) : BoarBody.Young(v.Position), Color = v.Color.Z > .05f ? v.Color : BoarBody.Striped(v.Color, v.Position) }).ToArray();
        return DogCoat.Grow([new("body", new Mesh(points, part.Mesh.Indices), [.. part.Palette], [.. part.Palette.Select(_ => Matrix4x4.Identity)], [.. part.Influences])], DogLook.Skin, BoarBody.Frame);
    }
}

/// <summary>One of them: where it stands, where it goes and how it holds itself.</summary>
internal sealed class Creature(Kin kin, int seed = 0)
{
    public readonly Kin Is = kin; public Vector3 Feet, Before, Ahead = new(0, 0, -1); public float Pace; public Vector3? Watch;
    /// <summary>What a wolf does, as a dog does it, and for how many ticks.</summary>
    public string? Act; public int Since;
    /// <summary>What a hind or a serow does: it grazes, listens, or runs with its tail up.</summary>
    public float Graze, Alert, Flight;
    /// <summary>How much she stems herself against the ground that does not hold her.</summary>
    public float Skid; /// <summary>How wet its coat is.</summary>
    public float Wet;
    /// <summary>How far it has fallen on its side, from 0 to 1.</summary>
    public float Fallen; private float _fallen;
    private readonly DogMotion? _dog = kin == Kin.Wolf ? new(seed + 7) : null; private readonly HindMotion? _hind = kin == Kin.Wolf ? null : new(); private readonly float _size = Pelts.Size(kin) * (1 + .05f * ((seed * 7 % 5) - 2)); private float _went; private int _steps; private bool _swerves;
    public float Size => _size;

    public void Place(Vector3 at, Vector3 ahead) { Feet = Before = Ground.On(at); Ahead = Unit(Flat(ahead)); Pace = 0; }
    public void Do(string? act) { if (Act != act) (Act, Since) = (act, 0); }

    /// <summary>Toward a place, round whatever stands in the way. False when it is there.</summary>
    public bool Walk(Vector3 to, float pace, float turn = .05f)
    {
        var way = Flat(to - Feet); float far = Length(way); if (far < .25f) { Halt(); return false; } Pace = Mix(Pace, pace, pace > 4 ? .10f : .05f); Ahead = Exact.Turn(Ahead, Unit(way), turn); var was = Feet; Feet = Ground.On(Ground.Walk(Feet, Scale(Ahead, MathF.Min(far, Pace / 60)), .28f));
        if (Far(was, Feet) < Pace / 60 * .5f) { if (Pace > .3f) Ahead = Exact.Turn(Ahead, Scale(Right(Ahead), _swerves ? 1 : -1), .09f); } else if (Dot(Unit(way), Ahead) > .95f) _swerves = Dot(Right(Ahead), way) > 0; return true;
    }
    public void Halt() { Pace = Mix(Pace, 0, .14f); if (Pace < .05f) { Pace = 0; return; } Feet = Ground.On(Ground.Walk(Feet, Scale(Ahead, Pace / 60), .28f)); }
    /// <summary>On along a line, whatever way she looks, a little slower in every tick. False when something stood in the way.</summary>
    public bool Slide(Vector3 line, float loses)
    {
        Pace *= 1 - loses; if (Pace < .12f) { Pace = 0; return true; } var was = Feet; Feet = Ground.On(Ground.Walk(Feet, Scale(line, Pace / 60), .28f)); return Far(was, Feet) > Pace / 60 * .5f;
    }
    /// <summary>Turn on the spot toward something.</summary>
    public void Face(Vector3 at, float turn = .03f) { if (Far(at, Feet) > .2f) Ahead = Exact.Turn(Ahead, Unit(Flat(at - Feet)), turn); }

    /// <summary>Last of all in a tick: the body follows, and leaves its prints.</summary>
    public void Settle(ProjectGame w, bool heard = true)
    {
        Since++; float yaw = MathF.Atan2(Ahead.X, -Ahead.Z), k = _size; Vector3 Floor(Vector3 p) => Scale(Ground.On(Scale(p, k)), 1 / k); var feet = Scale(Feet, 1 / k); var watch = Watch is { } it ? Scale(it, 1 / k) : (Vector3?)null;
        _dog?.Tick(new(feet, yaw, Act, Since, watch), Floor); _hind?.Tick(new(feet, yaw, Graze, Alert, Flight, watch, Skid), Floor);
        float went = Far(Before, Feet); _went += went; if (went < 1 && Is == Kin.Wolf && _went > .52f) { _went = 0; Snowed.Of(w).Paw(w, Feet + Scale(Right(Ahead), _steps++ % 2 == 0 ? -.03f : .03f), Ahead, .105f, .75f); }
        if (_hind == null) return; foreach (var (at, right) in _hind.Landed) { var on = Ground.On(at * k); if (Snowed.Lies(w, on)) Snowed.Of(w).Paw(w, on, Ahead, .075f, .85f); if (heard && Far(on, w.Hunter.Feet) < 45) w.Cue("foot-dirt", on, Flight > .5f ? .8f : .3f); }
    }
    public void Begin() => (Before, _fallen) = (Feet, Fallen);
    public Vector3 Head => Is == Kin.Wolf ? Scale(_dog!.Point(DogBody.Skull), _size) : Scale(_hind!.Point(HindBody.Skull), _size);

    // ---- For the eye alone

    private readonly Stock.Poses _poses = Pelts.Own(kin); private Bone[]? _short, _shortBefore;
    /// <summary>The bones as they are drawn, now and a tick ago: whoever has another trunk than a hind wears it here.</summary>
    private (Bone[] Before, Bone[] Now) Shape()
    {
        var (before, bones) = _dog != null ? (_dog.Before, _dog.Bones) : (_hind!.Before, _hind.Bones);
        if (Is is Kin.Serow or Kin.Goat) { float Reach(float down) => Is == Kin.Goat ? .75f * down : 0; HindBody.Shorten(before, _shortBefore ??= new Bone[before.Length], Reach(_hind!.GrazedBefore)); HindBody.Shorten(bones, _short ??= new Bone[bones.Length], Reach(_hind.Grazed)); (before, bones) = (_shortBefore, _short); }
        if (Is is Kin.Boar or Kin.Shoat) { BoarBody.Take(before, _shortBefore ??= new Bone[before.Length]); BoarBody.Take(bones, _short ??= new Bone[bones.Length]); (before, bones) = (_shortBefore, _short); }
        return (before, bones);
    }
    private Matrix4x4 Stand(float blend)
    {
        var (from, to) = _dog != null ? (_dog.PlaceBefore, _dog.Place) : (_hind!.PlaceBefore, _hind.Place); float k = _size; var at = Vector3.Lerp(from.At, to.At, blend) * k; float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        float side = float.Lerp(_fallen, Fallen, blend); return (side > 0 ? Matrix4x4.CreateRotationZ(1.48f * side) * Matrix4x4.CreateTranslation(0, .17f * side, 0) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * (Is == Kin.Serow ? Matrix4x4.CreateScale(k * 1.02f, k * .87f, k) : Is == Kin.Goat ? Matrix4x4.CreateScale(k, k * .93f, k) : Matrix4x4.CreateScale(k)) * Matrix4x4.CreateTranslation(at);
    }
    /// <summary>Where the neck bends, as the picture shows it: a rope is tied here.</summary>
    public Vector3 Collar(float blend)
    {
        var (before, bones) = Shape(); int at = Is == Kin.Wolf ? DogBody.Neck : HindBody.Throat; return Vector3.Transform(Vector3.Lerp(before[at].Translation, bones[at].Translation, blend), Stand(blend));
    }
    public void Draw(Canvas canvas, float reach = 120, bool eyes = false, float shades = 32)
    {
        if (!canvas.Sees(Feet + new Vector3(0, .6f, 0), 1.3f, reach)) return; float blend = canvas.Blend, k = _size;
        var (from, to) = _dog != null ? (_dog.PlaceBefore, _dog.Place) : (_hind!.PlaceBefore, _hind.Place); var (before, bones) = Shape();
        var at = Vector3.Lerp(from.At, to.At, blend) * k; float far = Vector3.Distance(at, canvas.Eye); int shade = Pelts.Shade(Is), level = Is == Kin.Wolf ? far < 5 ? 0 : far < 12 ? 1 : far < 26 ? 2 : shade : far < 6 ? 0 : far < 12 ? 1 : far < 26 ? 2 : shade;
        var stand = Stand(blend); string id = Is switch { Kin.Wolf => "wolf", Kin.Serow => "serow", Kin.Boar => "boar", Kin.Shoat => "shoat", Kin.Goat => "goat", _ => "deer" };
        Add(level, false); if (far < (Is == Kin.Shoat ? 18 : shades)) Add(shade, true); if (!eyes || _dog == null || far < 5) return;
        // Two eyes give back whatever light there is. They shut now and then.
        float t = canvas.Time + seed * 1.7f; if (t % 5.3f < .13f) return; for (int s = 0; s < 2; s++) { var eye = Vector3.Transform(Vector3.Lerp(before[DogBody.Eye + s].Translation, bones[DogBody.Eye + s].Translation, blend), stand); var look = Vector3.Normalize(canvas.Eye - eye); eye += look * .035f; if (Vector3.Dot(look, Vector3.Normalize(Head - Feet with { Y = Head.Y })) > .1f) canvas.Glow(eye, .0095f + .00026f * far); }
        void Add(int model, bool shadow)
        {
            if (!Pelts.Ready(Is)) return; var pose = _poses[model]; pose.Blend(before, bones, blend); var scene = canvas.Scene; int first = scene.Batches.Count;
            pose.AddTo(scene, stand, new(Is switch { Kin.Wolf => 6, Kin.Serow => 7, Kin.Boar => 8, Kin.Shoat => 9, Kin.Goat => 12, _ => 1 }, Wet, 0, _dog?.Bristle ?? 0)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? id + "-shade" : id, Layers = shadow ? scene.Batches[i].Layers : scene.Batches[i].Layers | DogSight.Own, Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }

    public static void Shows()
    {
        void One(string name, Kin kin, float pace, Action<Creature> does)
        {
            Creature? c = null; int done = 0;
            Show.Add(name, canvas =>
            {
                c ??= new(kin); does(c); float k = c._size;
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 2f; var at = pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 2f / k; c._dog?.Tick(new(at, turn, c.Act, done), p => p with { Y = 0 }); c._hind?.Tick(new(at, turn, c.Graze, c.Alert, c.Flight, null, c.Skid), p => p with { Y = 0 }); c.Feet = at * k; }
                c.Draw(canvas);
            });
        }
        One("wolf", Kin.Wolf, 0, c => c.Act = "wolf"); One("wolf-walk", Kin.Wolf, 1.5f, c => c.Act = "wolf"); One("wolf-howl", Kin.Wolf, 0, c => c.Act = "howl"); One("wolf-run", Kin.Wolf, 7, c => c.Act = "wolf"); One("serow", Kin.Serow, 0, c => c.Alert = 1); One("boar-skid", Kin.Boar, 0, c => c.Skid = 1); One("boar", Kin.Boar, 0, c => c.Alert = 1); One("boar-graze", Kin.Boar, 0, c => c.Graze = 1); One("boar-walk", Kin.Boar, 1.1f, _ => { }); One("boar-run", Kin.Boar, 6, c => c.Alert = 1); One("shoat", Kin.Shoat, 0, _ => { }); One("serow-walk", Kin.Serow, 1.2f, _ => { }); One("goat", Kin.Goat, 0, _ => { }); One("goat-walk", Kin.Goat, 1.1f, _ => { }); One("goat-graze", Kin.Goat, 0, c => c.Graze = 1);
    }
}
