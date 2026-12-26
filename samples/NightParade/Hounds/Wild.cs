using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What lives far from people. A hind stands on her own bones. A wolf stands on those of a dog and a serow on those of a hind, but each has another shape, another coat and another weight.</summary>
internal enum Kin { Hind, Wolf, Serow, Boar, Shoat }

/// <summary>The skins of the wolf and the serow. They are made beside the game while one is still far away.</summary>
internal static class Pelts
{
    private static readonly string[][] Names = [["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"], ["near", "middle", "far", "shade"]];
    private static readonly Dictionary<(Kin, int), Task<SkinnedModel>> All = [];
    /// <summary>How large it is against the animal whose bones it has. A wolf of these mountains was small, and still a third larger than the dog.</summary>
    public static float Size(Kin kin) => kin switch { Kin.Wolf => 1.34f, Kin.Serow => .97f, Kin.Boar => 1.16f, Kin.Shoat => .44f, _ => 1 };
    public static int Shade(Kin kin) => Names[(int)kin].Length - 1;

    public static void Ahead(Kin kin) { for (int i = 0; i < Names[(int)kin].Length; i++) Of(kin, i); }
    private static Task<SkinnedModel> Of(Kin kin, int level)
    {
        lock (All) return All.TryGetValue((kin, level), out var made) ? made : All[(kin, level)] = OperatingSystem.IsBrowser() ? Task.FromResult(Grow(kin, level)) : Backstage.Run(() => Grow(kin, level));
    }
    /// <summary>A model, or nothing as long as it is not ready. In the studio one waits for it.</summary>
    public static SkinnedModel? Get(Kin kin, int level) { Ahead(kin); var made = Of(kin, level); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); return made.IsCompleted ? made.Result : null; }

    private static SkinnedModel Grow(Kin kin, int level)
    {
        string name = Names[(int)kin][level];
        if (kin == Kin.Wolf)
        {
            var detail = DogBody.Levels.First(l => l.Name == name).Detail; var frame = new Frame(DogBody.Rest, DogBody.At, p => DogBody.Stand(p) * (p.Y > .40f && p.Z < -.10f ? 1.15f : 1), p => Gaunt(DogBody.Mould(p)));
            return DogCoat.Grow([.. Kept.Load("dog-" + name).Select(p => Recast(p, (part, v) => part == "body" ? v with { Color = Grey(v, part), Position = Gaunt(v.Position) } : part is "hairs" or "locks" or "plush" ? v with { Color = Grey(v, part) } : v with { Color = Grey(v, part) with { W = v.Color.W * Rough(v.Position) } }, kind => kind is > 6.5f and < 8.5f))], detail.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, frame, DogLook.Lock, DogLook.Plush);
        }
        if (kin is Kin.Boar or Kin.Shoat)
        {
            var thick = BoarBody.Levels.First(l => l.Name == name).Detail; var pelt = Kept.Load("boar-" + name); if (kin == Kin.Shoat) pelt = [.. pelt.Select(p => Recast(p, (part, v) => part == "body" && v.Color.Z > .05f ? v with { Position = BoarBody.Young(v.Position) } : v with { Color = BoarBody.Striped(v.Color, v.Position), Position = BoarBody.Young(v.Position) }, _ => false))];
            return DogCoat.Grow(pelt, thick.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, BoarBody.Frame);
        }
        var fine = HindBody.Levels.First(l => l.Name == name).Detail; if (kin == Kin.Hind) return DogCoat.Grow(Kept.Load("hind-" + name), fine.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, HindBody.Frame);
        var cast = Kept.Load("hind-" + name).Select(p => Recast(p, (part, v) => v with { Color = Smoke(v, part == "body") with { W = part is "body" or "hairs" ? v.Color.W : v.Color.W * Shaggy(v.Position) } }, _ => false)).ToArray();
        for (int i = 0; i < cast.Length; i++) if (cast[i].Name == "body") cast[i] = Recast(Horned(cast[i]), (_, v) => v with { Position = Stout(v.Position) + Shrink(v.Position) }, _ => false);
        return DogCoat.Grow(cast, fine.Shells + 2, DogLook.Skin, DogLook.Fur, DogLook.Hair, new(HindBody.Frame.Rest, b => HindBody.At(b) * Matrix4x4.CreateTranslation(Shrunk(b)), _ => .30f, p => Stout(p) + Shrink(p)));
    }

    /// <summary>The same part with other colors, and without what is not grown on it, like the collar of the dog.</summary>
    private static SkinPart Recast(SkinPart part, Func<string, Vertex, Vertex> change, Func<float, bool> gone)
    {
        var from = part.Mesh.Vertices.ToArray(); var points = from.Select(v => change(part.Name, v)).ToArray(); var faces = part.Mesh.Indices.ToArray();
        if (part.Name == "body") { var kept = new List<uint>(faces.Length); for (int i = 0; i < faces.Length; i += 3) if (!gone(from[faces[i]].Color.Z * 16)) kept.AddRange([faces[i], faces[i + 1], faces[i + 2]]); faces = [.. kept]; }
        return new(part.Name, new Mesh(points, faces), [.. part.Palette], [.. part.Palette.Select(_ => Matrix4x4.Identity)], [.. part.Influences]);
    }
    private static float Soft(float a, float b, float x) => Grain.Smooth(a, b, x);

    // ---- The wolf: a longer jaw, a narrow body, a thick neck, and the color of the wood in winter

    /// <summary>The lids stay around the eye, which nothing here moves.</summary>
    private static readonly Vector3 Eye = DogBody.Mould(DogBody.EyeAt) is var e ? e with { X = MathF.Abs(e.X) } : e;
    private static Vector3 Gaunt(Vector3 p)
    {
        // What makes a dog look like a child, the short nose and the high brow, a wolf does not have. DogBody.Mould has pushed the nose in before.
        if (p.Z < -.424f && p.Y > .56f) { float far = -.424f - p.Z, on = Soft(0, .022f, far) * Soft(.013f, .026f, Vector3.Distance(p with { X = MathF.Abs(p.X) }, Eye)); return new(p.X * (1 - .08f * on), .653f + (p.Y - .653f) * (1 - .13f * on), -.424f - far * (1 + .56f * on)); }
        // The ears are smaller against the head, and the flanks are drawn in.
        if (p.Y > .705f && p.Z is < -.30f and > -.42f) return p with { Y = .705f + (p.Y - .705f) * .80f };
        float flank = Soft(.05f, .16f, p.Z) * Soft(.34f, .24f, p.Z) * Soft(.44f, .36f, p.Y) * Soft(.26f, .30f, p.Y); return p with { X = p.X * (p.Y > .30f ? .90f : 1), Y = p.Y + .035f * flank };
    }
    private static float Rough(Vector3 p) => p.Z < -.12f && p.Y > .36f && p.Z > -.36f ? 1.45f : p.Z > .28f && p.Y > .4f ? 1.10f : 1.05f;
    private static Vector4 Grey(Vertex v, string part)
    {
        var (c, p) = (v.Color, v.Position); float back = Soft(.42f, .52f, p.Y) * Soft(-.36f, -.24f, p.Z); 
        // On the dog the pale side of the belly reaches high up. Here only the belly itself, the throat and the inside of the legs are pale.
        float side = Soft(.33f, .39f, p.Y) * (p.Z > -.33f ? 1 : 0), cloud = Grain.Cloud(p * 13) - .5f; if (p.Z < -.33f && p.Y > .60f)
        {
            // No mask with a border: smoke from the crown down over the bridge of the nose, pale only at the lips and in the cheeks.
            float high = Soft(.640f, .705f, p.Y + cloud * .018f), bridge = Soft(.655f, .672f, p.Y) * Soft(-.40f, -.43f, p.Z) * .75f; return c with { X = Math.Clamp(.16f + .74f * MathF.Max(high, bridge) + .16f * cloud, 0, 1), Y = part == "plush" ? c.Y : Math.Clamp(.45f * high, 0, 1) };
        }
        return c with { X = Math.Clamp(MathF.Max(c.X * .85f + .10f, side * (.62f + .5f * cloud + .25f * back)), 0, 1), Y = Math.Clamp(c.Y + .55f * back, 0, 1) };
    }

    // ---- The serow: neither goat nor deer. Short, shaggy and dark, with a pale beard and two small horns

    /// <summary>Its neck is not much more than half as long as that of a hind. The points and the bones both move down along it.</summary>
    private const float Shorter = .46f; private static readonly Vector3 Up = HindBody.Nape - HindBody.Withers;
    private static Vector3 Shrink(Vector3 p) => p.Z > -.27f || p.Y < .66f ? default : Up * -Shorter * Math.Clamp(Vector3.Dot(p - HindBody.Withers, Up) / Up.LengthSquared(), 0, 1);
    private static bool OnSkull(int bone) => bone is >= HindBody.Skull and < HindBody.Tail;
    private static Vector3 Shrunk(int bone) => bone == HindBody.Throat ? Shrink(HindBody.Bend) : OnSkull(bone) ? Up * -Shorter : default;
    /// <summary>The bones of a hind as those of a serow.</summary>
    public static void Shorten(Bone[] from, Bone[] to)
    {
        Quaternion Turned(int b) => from[b].Rotation * Quaternion.Conjugate(HindBody.Bind[b].Turn); var low = Vector3.Transform(Shrunk(HindBody.Throat), Turned(HindBody.Neck)); var high = low + Vector3.Transform(Shrunk(HindBody.Skull) - Shrunk(HindBody.Throat), Turned(HindBody.Throat));
        for (int b = 0; b < from.Length; b++) to[b] = b == HindBody.Throat ? from[b] with { Translation = from[b].Translation + low } : OnSkull(b) ? from[b] with { Translation = from[b].Translation + high } : from[b];
    }

    private static Vector3 Stout(Vector3 p)
    {
        bool head = p.Y > 1.02f && p.Z < -.50f; float body = Soft(.44f, .56f, p.Y) * (head ? 0 : 1); var to = p; to.X *= 1 + .30f * body;
        if (p.Y < .50f) { float side = MathF.Sign(p.X), middle = .073f * side; to.X = middle + (p.X - middle) * 1.35f; }
        // The neck is short and goes forward rather than up. The head comes with it.
        if (head) to.X *= 1.14f;
        // Ears like small leaves instead of spoons.
        if (p.Y > 1.165f && MathF.Abs(p.X) > .040f) { var root = HindBody.EarAt with { X = HindBody.EarAt.X * MathF.Sign(p.X) }; to = root + (p - root) * .74f; to.X += .010f * MathF.Sign(p.X); }
        return to;
    }
    private static float Shaggy(Vector3 p) => p.Y > 1.02f && p.Z < -.50f ? p.Z > -.60f && p.Y < 1.10f ? 3.2f : 1.5f : p.Y < .42f ? 1.7f : p.Z < -.30f && p.Y > .70f ? 2.5f : 2.7f;
    private static Vector4 Smoke(Vertex v, bool skin)
    {
        var (c, p) = (v.Color, v.Position); if (skin && c.Z * 16 is > .5f and < 5.5f) return c;
        bool head = p.Y > 1.02f && p.Z < -.50f; float cloud = Grain.Cloud(p * 11) - .5f;
        // The beard runs from the cheeks down over the throat. The back is darker than the sides, and the legs are nearly black.
        float beard = head ? Soft(1.112f, 1.085f, p.Y + cloud * .03f) * Soft(-.655f, -.60f, p.Z) : Soft(.80f, .92f, p.Y) * Soft(-.40f, -.47f, p.Z + cloud * .06f);
        float dark = Math.Clamp(.72f + .5f * cloud + .28f * Soft(.62f, .74f, p.Y) + (p.Y < .46f ? .3f : 0), 0, 1) * (1 - .85f * beard); return c with { X = dark, Y = Math.Clamp(.25f + .5f * Soft(.70f, .76f, p.Y) + (p.Y < .40f ? .5f : 0) - beard, 0, 1) };
    }
    /// <summary>Two horns as long as a finger, bent back a little, with rings where they begin.</summary>
    private static SkinPart Horned(SkinPart body)
    {
        var points = body.Mesh.Vertices.ToArray().ToList(); var faces = body.Mesh.Indices.ToArray().ToList(); var weights = body.Influences.ToList(); int skull = body.Palette.ToList().IndexOf(HindBody.Skull); if (skull < 0) return body; const int round = 9, high = 14;
        for (int s = -1; s < 2; s += 2)
        {
            uint first = (uint)points.Count;
            for (int r = 0; r <= high; r++) for (int k = 0; k < round; k++)
            {
                float t = r / (float)high, a = k * MathF.Tau / round, wide = (.0155f * MathF.Pow(1 - t, .7f) + .0012f) * (1 + .09f * MathF.Sin(r * 2.6f) * (1 - t)); var way = new Vector3(s * .10f, 1, .30f + .55f * t); var at = new Vector3(s * .024f, 1.176f, -.572f) + new Vector3(s * .012f * t, .118f * t, .030f * t + .030f * t * t);
                var up = Vector3.Normalize(way); var x = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitZ)); var y = Vector3.Cross(x, up); var n = x * MathF.Cos(a) + y * MathF.Sin(a); points.Add(new(at + n * wide, n, new(0, 0, 6 / 16f, 1), new(k, t))); weights.Add(new(skull, skull, skull, skull, Vector4.UnitX));
            }
            for (int r = 0; r < high; r++) for (int k = 0; k < round; k++) { uint a = first + (uint)(r * round + k), b = first + (uint)(r * round + (k + 1) % round), c = a + round, d = b + round; faces.AddRange([a, b, d, a, d, c]); }
        }
        return new("body", new Mesh([.. points], [.. faces]), [.. body.Palette], [.. body.Palette.Select(_ => Matrix4x4.Identity)], [.. weights]);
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
    /// <summary>Turn on the spot toward something.</summary>
    public void Face(Vector3 at, float turn = .03f) { if (Far(at, Feet) > .2f) Ahead = Exact.Turn(Ahead, Unit(Flat(at - Feet)), turn); }

    /// <summary>Last of all in a tick: the body follows, and leaves its prints.</summary>
    public void Settle(ProjectGame w, bool heard = true)
    {
        Since++; float yaw = MathF.Atan2(Ahead.X, -Ahead.Z), k = _size; Vector3 Floor(Vector3 p) => Scale(Ground.On(Scale(p, k)), 1 / k); var feet = Scale(Feet, 1 / k); var watch = Watch is { } it ? Scale(it, 1 / k) : (Vector3?)null;
        _dog?.Tick(new(feet, yaw, Act, Since, watch), Floor); _hind?.Tick(new(feet, yaw, Graze, Alert, Flight, watch), Floor);
        float went = Far(Before, Feet); _went += went; if (went < 1 && Is == Kin.Wolf && _went > .52f) { _went = 0; Snowed.Of(w).Paw(w, Feet + Scale(Right(Ahead), _steps++ % 2 == 0 ? -.03f : .03f), Ahead, .105f, .75f); }
        if (_hind == null) return; foreach (var (at, right) in _hind.Landed) { var on = Ground.On(at * k); if (Snowed.Lies(w, on)) Snowed.Of(w).Paw(w, on, Ahead, .075f, .85f); if (heard && Far(on, w.Hunter.Feet) < 45) w.Cue("foot-dirt", on, Flight > .5f ? .8f : .3f); }
    }
    public void Begin() => (Before, _fallen) = (Feet, Fallen);
    public Vector3 Head => Is == Kin.Wolf ? Scale(_dog!.Point(DogBody.Skull), _size) : Scale(_hind!.Point(HindBody.Skull), _size);

    // ---- For the eye alone

    private readonly SkinPose?[] _poses = new SkinPose?[4]; private Bone[]? _short, _shortBefore;
    public void Draw(Canvas canvas, float reach = 120, bool eyes = false)
    {
        if (!canvas.Sees(Feet + new Vector3(0, .6f, 0), 1.3f, reach)) return; float blend = canvas.Blend, k = _size;
        var (from, to) = _dog != null ? (_dog.PlaceBefore, _dog.Place) : (_hind!.PlaceBefore, _hind.Place); var (before, bones) = _dog != null ? (_dog.Before, _dog.Bones) : (_hind!.Before, _hind.Bones);
        if (Is == Kin.Serow) { Pelts.Shorten(before, _shortBefore ??= new Bone[before.Length]); Pelts.Shorten(bones, _short ??= new Bone[bones.Length]); (before, bones) = (_shortBefore, _short); }
        if (Is is Kin.Boar or Kin.Shoat) { BoarBody.Take(before, _shortBefore ??= new Bone[before.Length]); BoarBody.Take(bones, _short ??= new Bone[bones.Length]); (before, bones) = (_shortBefore, _short); }
        var at = Vector3.Lerp(from.At, to.At, blend) * k; float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; float far = Vector3.Distance(at, canvas.Eye); int shade = Pelts.Shade(Is), level = Is == Kin.Wolf ? far < 7 ? 0 : far < 22 ? 1 : 2 : far < 9 ? 0 : far < 24 ? 1 : 2;
        float side = float.Lerp(_fallen, Fallen, blend); var stand = (side > 0 ? Matrix4x4.CreateRotationZ(1.48f * side) * Matrix4x4.CreateTranslation(0, .17f * side, 0) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * (Is == Kin.Serow ? Matrix4x4.CreateScale(k * 1.02f, k * .87f, k) : Matrix4x4.CreateScale(k)) * Matrix4x4.CreateTranslation(at); string id = Is switch { Kin.Wolf => "wolf", Kin.Serow => "serow", Kin.Boar => "boar", Kin.Shoat => "shoat", _ => "deer" };
        Add(level, false); Add(shade, true); if (!eyes || _dog == null || far < 5) return;
        // Two eyes give back whatever light there is. They shut now and then.
        float t = canvas.Time + seed * 1.7f; if (t % 5.3f < .13f) return; for (int s = 0; s < 2; s++) { var eye = Vector3.Transform(Vector3.Lerp(before[DogBody.Eye + s].Translation, bones[DogBody.Eye + s].Translation, blend), stand); var look = Vector3.Normalize(canvas.Eye - eye); eye += look * .035f; if (Vector3.Dot(look, Vector3.Normalize(Head - Feet with { Y = Head.Y })) > .1f) canvas.Glow(eye, .0095f + .00026f * far); }
        void Add(int model, bool shadow)
        {
            if (Pelts.Get(Is, model) is not { } skin) return; var pose = _poses[model] ??= skin.CreatePose(SkinningMode.Gpu); pose.Blend(before, bones, blend); var scene = canvas.Scene; int first = scene.Batches.Count;
            pose.AddTo(scene, stand, new(Is switch { Kin.Wolf => 6, Kin.Serow => 7, Kin.Boar => 8, Kin.Shoat => 9, _ => 1 }, 0, 0, _dog?.Bristle ?? 0)); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? id + "-shade" : id, Layers = shadow ? scene.Batches[i].Layers : scene.Batches[i].Layers | DogSight.Own, Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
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
                for (; done <= canvas.Time * 60; done++) { float turn = pace * done / 60 / 2f; var at = pace == 0 ? default : new Vector3(-MathF.Cos(turn), 0, -MathF.Sin(turn)) * 2f / k; c._dog?.Tick(new(at, turn, c.Act, done), p => p with { Y = 0 }); c._hind?.Tick(new(at, turn, c.Graze, c.Alert, c.Flight, null), p => p with { Y = 0 }); c.Feet = at * k; }
                c.Draw(canvas);
            });
        }
        One("wolf", Kin.Wolf, 0, c => c.Act = "wolf"); One("wolf-walk", Kin.Wolf, 1.5f, c => c.Act = "wolf"); One("wolf-howl", Kin.Wolf, 0, c => c.Act = "howl"); One("wolf-run", Kin.Wolf, 7, c => c.Act = "wolf"); One("serow", Kin.Serow, 0, c => c.Alert = 1); One("boar", Kin.Boar, 0, c => c.Alert = 1); One("boar-graze", Kin.Boar, 0, c => c.Graze = 1); One("boar-walk", Kin.Boar, 1.1f, _ => { }); One("boar-run", Kin.Boar, 6, c => c.Alert = 1); One("shoat", Kin.Shoat, 0, _ => { }); One("serow-walk", Kin.Serow, 1.2f, _ => { });
    }
}
