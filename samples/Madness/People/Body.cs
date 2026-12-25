using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a body needs to know about its man at one tick.</summary>
/// <param name="Look">Where he looks, in the world.</param>
/// <param name="Wind">What reaches him of the wind, in metres per second.</param>
/// <param name="Stroke">Through one pull of the oar, for "row".</param>
/// <param name="Gun">"rifle", "revolver" or null, while he fights with it.</param>
internal readonly record struct Bearing(Vector3 Feet, float Yaw, float Speed, string? Act, int Since, Vector3? Look, Vector3 Wind, float Nerve, float Stroke, string? Gun, int Kick, int Loads, Line? Says, int SaysSince, float Frost, bool Cold);

/// <summary>
/// How one man moves and what his face does. It is only for the picture: nothing in the game reads it. <see cref="Tick"/> follows him, and <see cref="Pose"/>
/// finds his bones between two ticks.
/// </summary>
internal sealed class Body
{
    /// <param name="Loop">It repeats. Otherwise it stays as it ends.</param>
    /// <param name="Upper">Only his arms and back do it, so he can walk meanwhile.</param>
    /// <param name="Fade">Seconds to change into it.</param>
    /// <param name="Gaze">How far his head may turn away from the clip to look at something.</param>
    /// <param name="Face">What his face does with it.</param>
    /// <param name="Stop">He is frozen stiff at this share of the clip.</param>
    private sealed record Move(string Clip, bool Loop = true, bool Upper = false, float Fade = .3f, float Gaze = 1, string? Face = null, float? Stop = null);
    private static readonly Dictionary<string, Move> Moves = new()
    {
        ["row"] = new("row", Gaze: .6f, Face: "effort"), ["overboard"] = new("overboard", Gaze: .5f, Face: "fear"), ["haul"] = new("haul", Gaze: .4f, Face: "effort"), ["drill"] = new("drill", Gaze: .25f, Face: "effort"), ["saw"] = new("saw", Gaze: .3f), ["cut"] = new("cut", Upper: true, Gaze: .4f),
        ["lift"] = new("lift", false, Gaze: .5f, Face: "effort"), ["pass"] = new("pass", Gaze: .5f), ["hold"] = new("hold", Upper: true), ["torch"] = new("torch", Upper: true), ["shine"] = new("torch", Upper: true), ["point"] = new("point", Upper: true), ["kneel"] = new("kneel", Gaze: .6f), ["warm"] = new("warm", Gaze: .7f),
        ["talk"] = new("talk", Upper: true), ["fold"] = new("fold"), ["no"] = new("no"), ["sit"] = new("sit"), ["lie"] = new("lie", Gaze: 0, Fade: .8f, Face: "sleep"), ["cover"] = new("cover", Gaze: 0, Fade: .2f, Face: "dread"), ["brace"] = new("brace", Gaze: .5f, Face: "effort"), ["shout"] = new("shout", Upper: true, Fade: .2f, Gaze: .8f, Face: "shout"),
        ["crawl"] = new("crawl", Gaze: .5f, Face: "effort"), ["grabbed"] = new("grabbed", Gaze: 0, Fade: .12f, Face: "scream"), ["hurt"] = new("hurt", Gaze: .7f, Fade: .45f, Face: "pain"), ["dead"] = new("dies", false, Gaze: 0, Fade: .15f, Face: "dead"), ["fall"] = new("dies", false, Gaze: 0, Fade: .12f, Face: "pain"), ["still"] = new("dead", Gaze: 0, Fade: 0, Face: "dead"),
        ["photograph"] = new("photograph", Gaze: .3f), ["write"] = new("write", Gaze: .1f), ["drink"] = new("drink", Upper: true, Gaze: .4f), ["smoke"] = new("smoke", Upper: true, Gaze: .8f), ["pray"] = new("pray", Gaze: 0, Face: "sleep"), ["wave"] = new("wave", Upper: true, Face: "smile"), ["pant"] = new("pant", Gaze: .3f, Face: "breath"),
        ["frozen"] = new("dread", Gaze: 1, Fade: .5f, Face: "stare"), ["raised"] = new("rise", false, Gaze: .3f, Fade: .2f, Face: "pain"), ["flinch"] = new("flinch", false, Gaze: .3f, Fade: .08f, Face: "pain"), ["take"] = new("take", false, Gaze: .6f), ["crouch"] = new("crouch"),
        // Found in the snow, stiff as they were when the cold or something else came.
        ["stiff-sit"] = new("sit", Gaze: 0, Fade: 0, Face: "dead", Stop: .3f), ["stiff-cover"] = new("cover", Gaze: 0, Fade: 0, Face: "dead", Stop: .5f), ["stiff-crawl"] = new("crawl", Gaze: 0, Fade: 0, Face: "dead", Stop: .35f), ["stiff-lie"] = new("lie", Gaze: 0, Fade: 0, Face: "dead", Stop: 0), ["stiff-fold"] = new("dead", Gaze: 0, Fade: 0, Face: "dead", Stop: 0),
        // In the second seat of a plane. Reach says where the wheel is.
        ["fly"] = new("fly", Gaze: .9f), ["fly-flinch"] = new("fly-flinch", false, Gaze: .4f, Fade: .08f, Face: "fear"), ["fly-point"] = new("fly-point", false, Gaze: .7f, Fade: .15f, Face: "stare"), ["fly-grab"] = new("fly-grab", false, Gaze: .9f, Fade: .12f, Face: "scream"),
        // Lake at the dissecting table. All but the first and the looks run once and stay at their end.
        ["lake-cut"] = new("lake-cut", Gaze: 0, Fade: .5f, Face: "work"), ["lake-lamp"] = new("lake-lamp", false, Gaze: .3f, Fade: .35f, Face: "work"), ["lake-tug"] = new("lake-tug", false, Gaze: 0, Fade: .35f, Face: "effort"), ["lake-marvel"] = new("lake-marvel", Gaze: 0, Fade: .7f, Face: "wonder"),
        ["lake-look"] = new("lake-look", Gaze: .9f, Fade: .6f), ["lake-wipe"] = new("lake-wipe", false, Gaze: 0, Fade: .35f, Face: "tired"), ["lake-still"] = new("lake-still", false, Gaze: 0, Fade: .4f, Face: "alarm"),
        ["aim"] = new("aim", Upper: true, Fade: .22f, Gaze: .35f, Face: "aim"), ["shoot"] = new("shoot", false, Upper: true, Fade: .04f, Gaze: .35f, Face: "aim"), ["load"] = new("load", false, Upper: true, Fade: .2f, Gaze: .3f, Face: "aim"), ["ready"] = new("ready", Upper: true),
        ["aim-revolver"] = new("aimp", Upper: true, Fade: .22f, Gaze: .35f, Face: "aim"), ["shoot-revolver"] = new("shootp", false, Upper: true, Fade: .04f, Gaze: .35f, Face: "aim"), ["load-revolver"] = new("loadp", false, Upper: true, Fade: .2f, Gaze: .3f, Face: "aim"),
    };
    public static IEnumerable<string> Acts => Moves.Keys;

    /// <summary>Metres that one cycle of each gait covers. Art/people/acts.py makes the clips for these speeds.</summary>
    private static readonly float WalkStride = 1.4f * Clip("walk").Duration, TrudgeStride = .95f * Clip("trudge").Duration, RunStride = 3.2f * Clip("run").Duration;
    private static readonly Dictionary<string, MotionClip> Clips = Wardrobe.Man.Clips.Concat(Wardrobe.Work.Clips).ToDictionary(c => c.Name);
    private static MotionClip Clip(string name) => Wardrobe.Man.Clips.First(c => c.Name == name);

    private static readonly int Neck = Wardrobe.Bone("neck_01"), Head = Wardrobe.Bone(Wardrobe.Rest.Any(b => b.Name == "Head") ? "Head" : "head"), EyeL = Wardrobe.Bone("eye_l"), EyeR = Wardrobe.Bone("eye_r"), HandR = Wardrobe.Bone("hand_r"), HandL = Wardrobe.Bone("hand_l"), Chest = Wardrobe.Bone("spine_03"), Pelvis = Wardrobe.Bone("pelvis");
    // From the waist up, a little more with each bone of the back.
    private static readonly float[] Above = Upwards();
    private static float[] Upwards()
    {
        var all = new float[Wardrobe.Rest.Length]; for (int i = 0; i < all.Length; i++) { string name = Wardrobe.Rest[i].Name; int up = Wardrobe.Rest[i].Parent; all[i] = name switch { "spine_01" => .35f, "spine_02" => .7f, "spine_03" => 1, _ => up < 0 ? 0 : name.StartsWith("spine") ? 1 : all[up] >= 1 ? 1 : 0 }; } return all;
    }

    private static readonly Dictionary<string, FaceShape> Faces = Expressions();
    private static (string, float)[] Both(string name, float weight) => [($"{name}Left", weight), ($"{name}Right", weight)];
    private static Dictionary<string, FaceShape> Expressions() => new()
    {
        ["blink"] = new(Both("eyeBlink", 1)), ["cold"] = new([.. Both("eyeSquint", .45f), .. Both("browDown", .25f), .. Both("cheekSquint", .25f), .. Both("mouthPress", .3f)]), ["wind"] = new([.. Both("eyeSquint", .9f), .. Both("eyeBlink", .25f), .. Both("browDown", .55f), .. Both("cheekSquint", .5f), .. Both("mouthPress", .5f), .. Both("noseSneer", .2f)]),
        ["effort"] = new([.. Both("browDown", .65f), .. Both("eyeSquint", .55f), .. Both("noseSneer", .3f), .. Both("mouthPress", .4f), .. Both("mouthStretch", .3f), .. Both("cheekSquint", .3f)]), ["pain"] = new([.. Both("browDown", .5f), ("browInnerUp", .5f), .. Both("eyeSquint", .85f), .. Both("eyeBlink", .25f), .. Both("mouthStretch", .6f), .. Both("noseSneer", .45f), ("jawOpen", .16f)]),
        ["fear"] = new([("browInnerUp", .85f), .. Both("browOuterUp", .35f), .. Both("eyeWide", .75f), .. Both("mouthStretch", .45f), ("jawOpen", .16f)]), ["dread"] = new([("browInnerUp", .8f), .. Both("eyeBlink", .9f), .. Both("eyeSquint", .8f), .. Both("mouthStretch", .6f), ("jawOpen", .08f)]), ["stare"] = new([.. Both("eyeWide", .55f), ("browInnerUp", .25f), ("jawOpen", .10f)]),
        ["scream"] = new([("jawOpen", .85f), ("browInnerUp", .8f), .. Both("eyeWide", .8f), .. Both("mouthStretch", .5f), .. Both("mouthLowerDown", .6f), .. Both("mouthUpperUp", .65f), .. Both("noseSneer", .3f)]), ["shout"] = new([("jawOpen", .50f), .. Both("browDown", .4f), .. Both("eyeSquint", .3f), .. Both("mouthLowerDown", .4f), .. Both("mouthUpperUp", .3f)]), ["dead"] = new([.. Both("eyeBlink", .55f), ("jawOpen", .16f)]), ["sleep"] = new(Both("eyeBlink", 1)),
        ["breath"] = new([("jawOpen", .22f), .. Both("mouthLowerDown", .15f), ("browInnerUp", .3f)]), ["smile"] = new([.. Both("mouthSmile", .6f), .. Both("cheekSquint", .5f), .. Both("eyeSquint", .35f), .. Both("mouthDimple", .2f), ("browInnerUp", .15f)]), ["aim"] = new([("eyeBlinkLeft", .85f), ("eyeSquintLeft", .8f), ("eyeSquintRight", .25f), .. Both("browDown", .35f), .. Both("mouthPress", .4f)]),
        ["work"] = new([.. Both("browDown", .50f), .. Both("eyeSquint", .18f), .. Both("mouthPress", .35f), .. Both("eyeLookDown", .22f), ("mouthShrugLower", .25f)]), ["wonder"] = new([("browInnerUp", .55f), .. Both("browOuterUp", .45f), .. Both("eyeWide", .45f), .. Both("eyeLookDown", .2f), ("jawOpen", .09f), .. Both("mouthSmile", .10f)]),
        ["tired"] = new([.. Both("eyeBlink", .55f), .. Both("eyeSquint", .5f), .. Both("browDown", .25f), .. Both("mouthStretch", .25f), ("jawOpen", .06f)]), ["alarm"] = new([.. Both("eyeWide", .45f), ("browInnerUp", .40f), .. Both("browDown", .25f), .. Both("eyeLookDown", .35f), ("jawOpen", .07f), .. Both("mouthPress", .2f)]),
        ["whistle"] = new([("mouthPucker", .95f), ("mouthFunnel", .3f), ("jawOpen", .05f), .. Both("browOuterUp", .2f)]),
    };

    // ---- One man

    public string Id { get; }
    private readonly SkinPose?[] _poses = new SkinPose?[4]; private readonly SkinnedModel?[] _models = new SkinnedModel?[4]; private int _alone; private readonly FaceRig _rig; private readonly Mantis.Rendering.Face _face; private readonly float _own;
    private readonly Bone[] _bones = new Bone[Wardrobe.Rest.Length], _other = new Bone[Wardrobe.Rest.Length]; private readonly Matrix4x4[] _world = new Matrix4x4[Wardrobe.Rest.Length]; private readonly float[] _shape; private readonly Dictionary<string, float> _named = [];
    private readonly (Vector3 L, Vector3 R) _eyes; private readonly int _brow; private readonly int[] _load;
    // What changes from tick to tick, as it was and as it is.
    /// <summary>His feet go backwards.</summary>
    public bool Backs { get; set; }
    private record struct State(float Time, float Phase, float Speed, float Trudge, float Hug, float Dread, float Mix, float ActTime, float LastTime, float Moving, float Yaw, float Pitch, float EyeYaw, float EyePitch, float Turn, Vector3 Wind, float Frost, float Voice, Vector3 Sway, Vector3 Push, float Gale, float GripL, float GripR, float Side, float Fold, Vector3 Load, Vector3 Tug);
    private State _was, _is; private Move? _now, _last; private string? _act; private bool _fresh = true; private float _yaw; private Line? _line; private MotionClip? _mouth; private Lips? _lips; private float _mouthTime; private Bearing _at;

    public Body(string id)
    {
        Id = id; _rig = new(Wardrobe.Sketch, Faces); _own = Hash(id); _face = _rig.CreateFace(new("blink", 3.4f + 2 * _own, (int)(_own * 1000))); _shape = new float[Wardrobe.Sketch.Morphs.Count]; _brow = Wardrobe.Sketch.FindMorph("browInnerUp"); _load = Outfit.Of(id).Pack == null ? [] : [Wardrobe.Sketch.FindMorph("swing"), Wardrobe.Sketch.FindMorph("heave"), Wardrobe.Sketch.FindMorph("kick")]; var head = Stock.Core.Rig("people_own_" + Outfit.Of(id).Face);
        _eyes = (head.Bones[head.FindBone("eye_l")].Translation, head.Bones[head.FindBone("eye_r")].Translation);
    }
    private static float Hash(string id) { uint h = 2166136261; foreach (char c in id) h = (h ^ c) * 16777619; return (h >> 8 & 0xffff) / 65535f; }

    public void Tick(in Bearing at)
    {
        if (++_alone == 300) (_poses[0], _poses[1], _models[0], _models[1]) = (null, null, null, null); // Five seconds after the last look from near, that model goes.
        _at = at; if (_fresh) { _is = new() { Time = _own * 10, Phase = _own, Mix = 1 }; _yaw = at.Yaw; } _was = _is; var s = _is; s.Time += World.Dt;
        // Which clip, and since when.
        string? act = at.Act; if (at.Gun is { } gun && act == null) { act = at.Loads > 0 ? "load" : at.Kick > 0 ? "shoot" : "aim"; if (gun != "rifle") act += "-revolver"; }
        var move = act != null && Moves.TryGetValue(act, out var known) ? known : null; bool again = act != null && act == _act && act.StartsWith("shoot") && at.Kick == 14;
        if (_fresh || act != _act || again) { if (!ReferenceEquals(move, _now) || again) (_last, s.LastTime, s.Mix) = (_now, s.ActTime, _fresh || move is { Fade: 0 } ? 1 : 0); (_act, _now) = (act, move); s.ActTime = _fresh && at.Act != null ? at.Since * World.Dt : move is { Loop: true } ? _own * Clips[move.Clip].Duration : 0; }
        float fade = _now?.Fade ?? MathF.Min(.4f, (_last?.Fade ?? .3f) + .05f); s.Mix = Min(1, s.Mix + World.Dt / Max(.02f, fade)); s.ActTime += World.Dt; s.LastTime += World.Dt; if (_now?.Stop is { } stop) s.ActTime = stop * Clips[_now.Clip].Duration; if (act == "row") s.ActTime = at.Stroke * Clips["row"].Duration;
        // His legs.
        float wind = at.Wind.Length(); var ahead = new Vector3(Sin(at.Yaw), 0, -Cos(at.Yaw)); float against = wind < .1f ? 0 : -Vector3.Dot(at.Wind / wind, ahead); s.Speed += (at.Speed - s.Speed) * .16f; if (s.Speed < .01f) s.Speed = 0;
        s.Trudge += (Math.Clamp((wind - 7) / 9, 0, 1) * Math.Clamp(.45f + .75f * against, 0, 1) - s.Trudge) * .03f; float run = Smooth((s.Speed - 1.9f) / 1.1f), stride = float.Lerp(float.Lerp(WalkStride, TrudgeStride, s.Trudge), RunStride, run); float slow = Math.Clamp(s.Speed / 1.1f, .55f, 1);
        s.Phase += (Backs ? -1 : 1) * s.Speed * World.Dt / (stride * float.Lerp(slow, 1, run)); if (s.Phase < 0) { s.Phase += 64; _was.Phase += 64; } if (March is { } march) { s.Phase = march / 2 + Heel; if (Abs(s.Phase - _was.Phase) > 1) _was.Phase = s.Phase; } s.Moving = Smooth(s.Speed / .55f);
        float chill = Smooth((wind - 3) / 8), habit = Hash($"{Id}~{Floor((s.Time + _own * 47) / (13 + 8 * _own))}"); bool hugs = at.Cold && habit < .3f + .65f * chill;
        // In the cold one beats his arms around himself, one folds them, and one lets them hang, until each has enough of that.
        s.Hug += ((hugs ? 1 : 0) - s.Hug) * (_fresh ? 1 : .03f); s.Fold += ((at.Cold && !hugs && habit > .68f && s.Moving < .1f ? 1 : 0) - s.Fold) * (_fresh ? 1 : .035f); s.Dread += (Smooth((.55f - at.Nerve) / .4f) - s.Dread) * .03f; float turn = at.Yaw - _yaw; turn -= Round(turn / Tau) * Tau; _yaw = at.Yaw; s.Turn += (Math.Clamp(turn * 60, -3, 3) - s.Turn) * .1f; s.Wind = Vector3.Lerp(s.Wind, at.Wind - ahead * at.Speed, _fresh ? 1 : .08f); s.Frost = _now is { Stop: not null } or { Clip: "dead" } && at.Frost > .3f ? at.Frost + 1 : at.Frost;
        // His weight. He falls into a start and hangs back in a stop, a gust throws him and he comes back from it, and in deep snow he misses a step now and then.
        bool feet = _now == null || _now.Upper; if (!_fresh) { float gain = (s.Speed - _was.Speed) / World.Dt, gust = wind - s.Gale, stumble = Floor(s.Time / 2.6f); var across = new Vector3(ahead.Z, 0, -ahead.X); var with = wind < .1f ? default : new Vector3(Vector3.Dot(at.Wind, across), 0, Vector3.Dot(at.Wind, ahead)) / wind;
            var rest = new Vector3(-s.Turn * s.Speed * .040f, 0, Math.Clamp(gain * .030f, -.17f, .20f)) - with * Math.Clamp(wind * .0035f, 0, .09f) * (1 - s.Moving * .5f); s.Push += ((rest - s.Sway) * 62 - s.Push * 9.5f) * World.Dt; s.Push += with * Math.Clamp(gust, 0, 9) * .22f * World.Dt;
            if (stumble != Floor(_was.Time / 2.6f) && s.Trudge * s.Moving > .4f && Hash($"{Id}{stumble}") is var luck && luck < .45f) s.Push += new Vector3(luck < .22f ? 1.0f : -1.0f, -.75f, .9f) * (.6f + luck);
            if (_stumble is { } side) { s.Push += new Vector3(side < .5f ? 1.5f : -1.5f, -1.0f, 1.9f); _stumble = null; }
        if (!feet) s.Push -= s.Sway * 3; s.Sway = Vector3.Clamp(s.Sway + s.Push * World.Dt, new(-.24f, -.13f, -.22f), new(.24f, .02f, .30f)); }
        // What he carries hangs on springs: every step throws it up, and the rope goes from side to side.
        { float two = Cos(s.Phase * 2 * Tau), one = Sin(s.Phase * Tau), pace = s.Moving * (.25f + .75f * run); var pull = new Vector3(one * 34 - s.Turn * 9, two * 46, (.5f + .5f * two) * 30) * pace; s.Tug += (pull - s.Load * new Vector3(60, 150, 70) - s.Tug * new Vector3(5, 11, 6)) * World.Dt; s.Load = Vector3.Clamp(s.Load + s.Tug * World.Dt, new(-1.2f, -.6f, 0), new(1.2f, 1, 1)); }
        // Nobody stands on both legs for long. Each has a side he likes, and changes it when that leg is tired.
        float turnover = (s.Time + _own * 31) / (9 + 9 * _own), like = Hash($"{Id}:{Floor(turnover)}"); float on = feet && s.Moving < .1f ? like < .42f ? -1 : like < .84f ? 1 : 0 : 0; s.Side = _fresh ? on : s.Side + Math.Clamp((on - s.Side) * 4, -1, 1) * World.Dt * (s.Moving < .1f ? .9f : 4); if (Abs(s.Side - on) < .004f) s.Side = on;
        if (feet && wind > .1f) s.Push += new Vector3(at.Wind.X, 0, at.Wind.Z) is var blow && s.Moving < .5f ? new Vector3(Vector3.Dot(blow, new(ahead.Z, 0, -ahead.X)), 0, Vector3.Dot(blow, ahead)) * ((.5f * Sin(s.Time * 1.31f + _own * 50) + .5f * Sin(s.Time * 2.17f + _own * 90)) * .055f * World.Dt) : default;
        s.Gale += (wind - s.Gale) * (_fresh ? 1 : .012f);
        // On a wheel his hands stay until the clip takes them off.
        bool wheel = Reach != null && act?.StartsWith("fly") == true, late = _now != null && s.ActTime > Clips[_now.Clip].Duration * .78f; s.GripL += ((wheel && (act != "fly-grab" || late || Hauls) ? 1 : 0) - s.GripL) * .14f; s.GripR += ((wheel && (act is not ("fly-grab" or "fly-point") || late) ? 1 : 0) - s.GripR) * .14f;
        // His head and eyes. Eyes jump there first, and the head comes after them.
        float yaw = 0, pitch = 0; if (at.Look is { } look) { var way = look - (at.Feet + new Vector3(0, 1.66f, 0)); float flat = Sqrt(way.X * way.X + way.Z * way.Z); yaw = Atan2(way.X, -way.Z) - at.Yaw; yaw -= Round(yaw / Tau) * Tau; if (Abs(yaw) > 2.3f) yaw = 0; else pitch = Atan2(way.Y, Max(.05f, flat)); }
        float free = _now?.Gaze ?? 1; float headYaw = Math.Clamp(yaw * .85f, -1.5f, 1.5f) * free, headPitch = Math.Clamp(pitch * .75f, -.65f, .55f) * free; s.Yaw += (headYaw - s.Yaw) * .09f; s.Pitch += (headPitch - s.Pitch) * .09f;
        // Nobody holds his eyes still for long.
        float dart = Floor(s.Time * 1.7f + _own * 9), jitter = at.Look == null ? .16f : .03f; float dx = (Frac(Sin(dart * 12.9898f + _own) * 43758.5f) - .5f) * jitter, dy = (Frac(Sin(dart * 78.233f + _own) * 12543.1f) - .5f) * jitter * .6f;
        s.EyeYaw += (Math.Clamp((yaw - s.Yaw) * (free > 0 ? 1 : 0) + dx, -.52f, .52f) - s.EyeYaw) * .35f; s.EyePitch += (Math.Clamp((pitch - s.Pitch) * (free > 0 ? 1 : 0) + dy, -.35f, .35f) - s.EyePitch) * .35f;
        // His face. Words move the mouth, and the rest shows how he is.
        if (at.Says != _line) { _line = at.Says; _lips = _line == null ? null : new(_line); _mouth = _lips == null ? null : _rig.Speak(_line!.Id, _lips.Cues); } _mouthTime = at.SaysSince * World.Dt; s.Voice += ((_lips?.At(_mouthTime) ?? 0) - s.Voice) * .16f;
        string mood = Mood ?? _now?.Face ?? (at.Act == "whistle" ? "whistle" : s.Dread > .5f ? "fear" : s.Trudge > .4f ? "wind" : run > .5f ? "breath" : "cold"); _face.Express(mood, mood == "aim" ? .8f : 1, .25f); _face.Update(World.Dt);
        _is = s; if (_fresh) (_was, _fresh) = (s, false);
    }
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private static float Frac(float x) => x - Floor(x);

    // ---- His bones

    // A clip of another file counts its bones differently, so they find each other by name.
    private static readonly HashSet<MotionClip> Foreign = [.. Wardrobe.Work.Clips]; private static readonly (int From, int To)[] Same = [.. Enumerable.Range(0, Wardrobe.Work.Bones.Count).Select(i => (i, Array.FindIndex(Wardrobe.Rest, b => b.Name == Wardrobe.Work.Bones[i].Name))).Where(p => p.Item2 >= 0)];
    private Bone[]? _work;
    private void Take(MotionClip clip, float seconds, bool loop)
    {
        Wardrobe.Rest.CopyTo(_other, 0); if (!Foreign.Contains(clip)) { clip.Sample(_other, seconds, loop); return; }
        _work ??= [.. Wardrobe.Work.Bones]; clip.Sample(_work, seconds, loop); foreach (var (from, to) in Same) _other[to] = _other[to] with { Rotation = _work[from].Rotation, Translation = _work[from].Translation, Scale = _work[from].Scale };
    }
    private void Lay(MotionClip clip, float seconds, bool loop, float weight, float[]? mask = null)
    {
        if (weight <= .001f) return; Take(clip, seconds, loop); for (int i = 0; i < _bones.Length; i++) { float w = mask == null ? weight : weight * mask[i]; if (w > 0) _bones[i] = Bone.Lerp(_bones[i], _other[i], w); }
    }
    private void Lay(Move move, float seconds, float weight, float moving)
    {
        var clip = Clips[move.Clip]; float time = move.Loop ? seconds : Min(seconds, clip.Duration - .001f); if (!move.Upper || moving <= 0) { Lay(clip, time, move.Loop, weight); return; }
        // On the move his legs walk on. Standing, the whole pose counts.
        Take(clip, time, move.Loop); for (int i = 0; i < _bones.Length; i++) { float w = weight * float.Lerp(1, Above[i], moving); if (w > 0) _bones[i] = Bone.Lerp(_bones[i], _other[i], w); }
    }
    // Turn a bone and all it carries, around an axis of the rig.
    private void Spin(int bone, Quaternion by)
    {
        var up = Quaternion.Identity; for (int i = _bones[bone].Parent; i >= 0; i = _bones[i].Parent) up = Quaternion.Concatenate(up, _bones[i].Rotation); // Local first, then its parents.
        _bones[bone] = _bones[bone] with { Rotation = Quaternion.Normalize(Quaternion.Conjugate(up) * by * up * _bones[bone].Rotation) };
    }

    /// <summary>His bones between the last two ticks, in the space of the rig.</summary>
    public ReadOnlySpan<Bone> Solve(float blend)
    {
        float L(float a, float b) => a + (b - a) * blend; float time = L(_was.Time, _is.Time), speed = L(_was.Speed, _is.Speed), moving = L(_was.Moving, _is.Moving), trudge = L(_was.Trudge, _is.Trudge), dread = L(_was.Dread, _is.Dread), hug = L(_was.Hug, _is.Hug), phase = L(_was.Phase, _is.Phase), run = Smooth((speed - 1.9f) / 1.1f);
        Wardrobe.Rest.CopyTo(_bones, 0); Clips["idle"].Sample(_bones, time); Lay(Clips["hug"], time, true, hug * (1 - dread)); Lay(Clips["fold"], time, true, L(_was.Fold, _is.Fold) * (1 - dread), Above); Lay(Clips["dread"], time, true, dread);
        if (moving > 0)
        {
            float cycle = Frac(phase); var walk = Clips["walk"]; Lay(walk, cycle * walk.Duration, true, moving); var heavy = Clips["trudge"]; Lay(heavy, cycle * heavy.Duration, true, moving * trudge * (1 - run)); var fast = Clips["run"]; Lay(fast, cycle * fast.Duration, true, moving * run);
            // Cold hands stay close to the body even while he walks.
            Lay(Clips["hug"], time, true, moving * hug * .35f * (1 - run) * (1 - trudge), Above);
        }
        float mix = Smooth(_is.Mix < _was.Mix ? 0 : L(_was.Mix, _is.Mix)), act = _is.ActTime < _was.ActTime ? _is.ActTime : L(_was.ActTime, _is.ActTime), last = _is.LastTime < _was.LastTime ? _is.LastTime : L(_was.LastTime, _is.LastTime);
        if (_last != null && mix < 1) Lay(_last, last, 1 - mix, moving); if (_now != null) Lay(_now, act, _last != null && mix < 1 ? mix : mix, moving);
        Lean(Vector3.Lerp(_was.Sway, _is.Sway, blend), L(_was.Side, _is.Side));
        float yaw = L(_was.Yaw, _is.Yaw), pitch = L(_was.Pitch, _is.Pitch) - .13f * Max(0, L(_was.Voice, _is.Voice) - .3f); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -(yaw - Max(0, Abs(yaw) - 1.15f) * Math.Sign(yaw)) * .42f) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -pitch * .4f); Spin(Neck, turn); Spin(Head, turn);
        // Whoever looks behind him turns his shoulders too.
        float back = Max(0, Abs(yaw) - .75f) * Math.Sign(yaw); if (back != 0) foreach (int bone in Back) Spin(bone, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -back * .30f));
        var eye = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -L(_was.EyeYaw, _is.EyeYaw)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -L(_was.EyePitch, _is.EyePitch)); _bones[EyeL] = _bones[EyeL] with { Translation = _eyes.L }; _bones[EyeR] = _bones[EyeR] with { Translation = _eyes.R }; Look(EyeL, eye); Look(EyeR, eye);
        Wardrobe.Worlds(_bones, _world); if (Reach is { } bar) { Hold(true, bar.Left, L(_was.GripL, _is.GripL)); Hold(false, bar.Right, L(_was.GripR, _is.GripR)); } return _bones;
        // Eyes turn against the head, not against the world.
        void Look(int bone, Quaternion by) { var bind = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Bind[Head])); _bones[bone] = _bones[bone] with { Rotation = Quaternion.Normalize(Quaternion.Conjugate(bind) * by * bind * Wardrobe.Rest[bone].Rotation) }; }
    }
    private static readonly Matrix4x4[] Bind = Wardrobe.Worlds(Wardrobe.Rest);

    /// <summary>What his hands hold while he flies, in the space of the rig: a point on the bar, X along it, +Y to the back of the hand and +Z to the wrist, as Mitts has it.</summary>
    public (Matrix4x4 Left, Matrix4x4 Right)? Reach { get; set; }
    /// <summary>His left hand has hold of what it reaches for, also while he fights for it.</summary>
    public bool Hauls { get; set; }

    // The trunk goes out of the upright by some radians to his left (x) and ahead (z), or down by some metres (y). The hips give way, and the feet stay where they stand.
    private static readonly int[] Back = [Pelvis, Wardrobe.Bone("spine_01"), Wardrobe.Bone("spine_02")]; private static readonly (int Thigh, int Calf, int Foot)[] Legs = [(Wardrobe.Bone("thigh_l"), Wardrobe.Bone("calf_l"), Wardrobe.Bone("foot_l")), (Wardrobe.Bone("thigh_r"), Wardrobe.Bone("calf_r"), Wardrobe.Bone("foot_r"))];
    private float? _stumble;
    /// <summary>The ground throws him, to his left below a half and to his right above.</summary>
    public void Stumble(float side) => _stumble = side;
    private void Lean(Vector3 sway, float side)
    {
        if (sway.LengthSquared() < 1e-6f && side == 0) return; Wardrobe.Worlds(_bones, _world); Matrix4x4 left = _world[Legs[0].Foot], right = _world[Legs[1].Foot];
        if (side != 0)
        {
            // The hip goes over the leg that carries him, the other hip drops, the back bends against it, and the free foot rests ahead and turned out.
            float much = Smooth(Abs(side)) * Math.Sign(side); Spin(Pelvis, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, much * .085f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -much * .10f)); Spin(Back[1], Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -much * .075f)); Spin(Back[2], Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -much * .060f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, much * .07f));
            _bones[Pelvis] = _bones[Pelvis] with { Translation = _bones[Pelvis].Translation + Vector3.Transform(new Vector3(much * .052f, -.012f * Abs(much), 0), Quaternion.Conjugate(Turned(_bones[Pelvis].Parent))) };
            float w = Abs(much), lift = 4 * w * (1 - w) * .035f; ref var free = ref side > 0 ? ref right : ref left; free = free * Matrix4x4.CreateFromAxisAngle(Vector3.UnitY, -Math.Sign(side) * (.12f + .30f * _own) * w) with { Translation = default }; var from = side > 0 ? _world[Legs[1].Foot].Translation : _world[Legs[0].Foot].Translation; free.Translation = from + new Vector3(-Math.Sign(side) * (.015f + .05f * _own) * w, lift, (.03f + .08f * _own) * w);
        }
        var by = Quaternion.CreateFromAxisAngle(Vector3.UnitX, sway.Z * .34f) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -sway.X * .34f); foreach (int bone in Back) Spin(bone, by);
        _bones[Pelvis] = _bones[Pelvis] with { Translation = _bones[Pelvis].Translation + Vector3.Transform(new Vector3(sway.X * .30f, sway.Y - .05f * (Abs(sway.X) + Abs(sway.Z)), sway.Z * .22f), Quaternion.Conjugate(Turned(_bones[Pelvis].Parent))) };
        Limb(Legs[0].Thigh, Legs[0].Calf, Legs[0].Foot, left.Translation, Turned(left)); Limb(Legs[1].Thigh, Legs[1].Calf, Legs[1].Foot, right.Translation, Turned(right));
    }
    private static Quaternion Turned(in Matrix4x4 m) => Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m));
    private Quaternion Turned(int bone) { var q = Quaternion.Identity; for (; bone >= 0; bone = _bones[bone].Parent) q = _bones[bone].Rotation * q; return Quaternion.Normalize(q); }
    private static Quaternion Between(Vector3 a, Vector3 b) { a = Vector3.Normalize(a); b = Vector3.Normalize(b); float d = Vector3.Dot(a, b); return d < -.9999f ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI) : Quaternion.Normalize(new Quaternion(Vector3.Cross(a, b), 1 + d)); }
    // Two bones bring the third to a place. The joint between them keeps bending the way it bends.
    private void Limb(int upper, int lower, int end, Vector3 to, Quaternion turn, Vector3? elbow = null)
    {
        Wardrobe.Worlds(_bones, _world); Vector3 a = _world[upper].Translation, b = _world[lower].Translation, c = _world[end].Translation, way = to - a; float one = Vector3.Distance(a, b), two = Vector3.Distance(b, c), far = Math.Clamp(way.Length(), Abs(one - two) + .01f, (one + two) * .998f); way = Vector3.Normalize(way);
        var bend = elbow ?? b - a - Vector3.Normalize(c - a) * Vector3.Dot(b - a, Vector3.Normalize(c - a)); bend -= way * Vector3.Dot(bend, way); if (bend.LengthSquared() < 1e-8f) bend = Vector3.UnitZ - way * way.Z; bend = Vector3.Normalize(bend);
        float cos = (one * one + far * far - two * two) / (2 * one * far); var joint = a + way * (one * cos) + bend * (one * Sqrt(Max(0, 1 - cos * cos))); Set(upper, Between(b - a, joint - a) * Turned(upper)); Wardrobe.Worlds(_bones, _world);
        Set(lower, Between(_world[end].Translation - _world[lower].Translation, a + way * far - joint) * Turned(lower)); Set(end, turn); void Set(int bone, Quaternion world) => _bones[bone] = _bones[bone] with { Rotation = Quaternion.Normalize(Quaternion.Conjugate(Turned(_bones[bone].Parent)) * world) };
    }
    private void Hold(bool left, in Matrix4x4 bar, float grip)
    {
        if (grip < .01f) return; string s = left ? "_l" : "_r"; int hand = left ? HandL : HandR; Vector3 At(string bone) => Bind[Wardrobe.Bone(bone + s)].Translation; var along = Vector3.Normalize(At("middle_01") - At("hand")); var back = Vector3.Normalize(Vector3.Cross(At("pinky_01") - At("index_01"), along)); if (back.X * (left ? 1 : -1) < 0) back = -back;
        // The frame of the hand at rest goes over into the frame of the bar.
        Quaternion Frame(Vector3 z, Vector3 y) { y = Vector3.Normalize(y - z * Vector3.Dot(y, z)); var x = Vector3.Cross(y, z); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))); }
        Vector3 up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, bar)), wrist = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, bar)); var turn = Frame(wrist, up) * Quaternion.Conjugate(Frame(-along, back)) * Turned(Bind[hand]); var to = bar.Translation + wrist * .088f + up * .026f; float k = Smooth(grip);
        Limb(Wardrobe.Bone("upperarm" + s), Wardrobe.Bone("lowerarm" + s), hand, Vector3.Lerp(_world[hand].Translation, to, k), Quaternion.Slerp(Turned(hand), turn, k), new Vector3(left ? .35f : -.35f, -1, -.25f)); Wardrobe.Worlds(_bones, _world);
    }

    /// <summary>What his left and right fist must close around, in the world, or null.</summary>
    public (Vector3 Left, Vector3 Right)? Grips { get; set; }
    private static readonly int[] ArmL = [.. new[] { "upperarm_l", "lowerarm_l", "hand_l", "middle_01_l", "middle_03_l" }.Select(Wardrobe.Bone)], ArmR = [.. new[] { "upperarm_r", "lowerarm_r", "hand_r", "middle_01_r", "middle_03_r" }.Select(Wardrobe.Bone)];
    // Bend the arms until the fists are there. The hands keep the turn that the clip gave them.
    private void Grasp(in Matrix4x4 place)
    {
        if (Grips is not { } grips || !Matrix4x4.Invert(place, out var back)) return; Arm(ArmL, Vector3.Transform(grips.Left, back)); Arm(ArmR, Vector3.Transform(grips.Right, back)); Wardrobe.Worlds(_bones, _world);
        void Arm(int[] arm, Vector3 to)
        {
            Vector3 shoulder = At(arm[0]), elbow = At(arm[1]), wrist = At(arm[2]), fist = (At(arm[3]) + At(arm[4])) / 2; var goal = to - (fist - wrist); var bent = TwoBonePose.Solve(shoulder, goal, elbow - (shoulder + wrist) / 2, Vector3.Distance(shoulder, elbow), Vector3.Distance(elbow, wrist));
            var one = Arc(elbow - shoulder, bent.Joint - shoulder); var two = Arc(Vector3.Transform(wrist - elbow, one), bent.End - bent.Joint); Spin(arm[0], one); Spin(arm[1], two); Spin(arm[2], Quaternion.Conjugate(Quaternion.Normalize(two * one)));
        }
        Vector3 At(int bone) => _world[bone].Translation;
        static Quaternion Arc(Vector3 a, Vector3 b) { a = Vector3.Normalize(a); b = Vector3.Normalize(b); float d = Vector3.Dot(a, b); return d < -.9999f ? Quaternion.Identity : Quaternion.Normalize(new Quaternion(Vector3.Cross(a, b), 1 + d)); }
    }

    /// <summary>Where his rig stands in the world.</summary>
    public Matrix4x4 Place(Vector3 feet, float yaw, Vector3 lean = default)
    {
        var place = Matrix4x4.CreateScale(Outfit.Of(Id).Tall) * Matrix4x4.CreateRotationY(PI - yaw); float far = lean.Length();
        return (far < .001f ? place : place * Matrix4x4.CreateFromAxisAngle(Vector3.Cross(Vector3.UnitY, lean / far), far)) * Matrix4x4.CreateTranslation(feet);
    }
    /// <summary>A hand after <see cref="Solve"/>, in the space of the rig: what he holds goes there. Its +X is where a barrel points, +Y is up from the fist.</summary>
    public Matrix4x4 Hand(bool right = true) => _world[right ? HandR : HandL];
    /// <summary>His upper arm from the shoulder to the elbow.</summary>
    public (Vector3 Shoulder, Vector3 Elbow) Arm(bool right) => (_world[right ? TakeR.Upper : TakeL.Upper].Translation, _world[right ? TakeR.Lower : TakeL.Lower].Translation);
    private static readonly (int Upper, int Lower) TakeR = (Wardrobe.Bone("upperarm_r"), Wardrobe.Bone("lowerarm_r")), TakeL = (Wardrobe.Bone("upperarm_l"), Wardrobe.Bone("lowerarm_l"));
    public Matrix4x4 Crown => _world[Head];

    /// <summary>Every bone in the world, as he is now.</summary>
    public Matrix4x4[] Limbs(Matrix4x4 place) { Solve(1); return Array.ConvertAll(_world, b => b * place); }

    /// <summary>Somebody else counts his steps: whole numbers are heels on the ground, even ones on the right.</summary>
    public float? March { get; set; }
    /// <summary>What his face shows whatever he does, by the names of <see cref="Faces"/>, or null.</summary>
    public string? Mood { get; set; }
    // Where in the walk the right heel comes down: the foot is ahead as far as it goes.
    private static float Heel => _heel ??= Enumerable.Range(0, 48).Select(i => i / 48f).MaxBy(t => { var bones = (Bone[])Wardrobe.Rest.Clone(); var walk = Clips["walk"]; walk.Sample(bones, t * walk.Duration, true); return Wardrobe.Worlds(bones)[Wardrobe.Bone("foot_r")].Translation.Z; });
    private static float? _heel; private SkinPose? _own2;

    /// <summary>The body of somebody who looks out of it: coat and legs below the eyes, and a shadow with all of him.</summary>
    /// <param name="seen">Whether he can look down at it.</param>
    public void DrawOwn(Scene scene, in Matrix4x4 place, float blend, bool seen)
    {
        var pose = _poses[2] ?? Pose(2, Wardrobe.Cut(Id, 2)); var model = _models[2]!; Solve(blend); pose.SetLocal(_bones, stackalloc float[model.Morphs.Count]); Instance[] own = [new(place, new(Vector3.Lerp(_was.Wind, _is.Wind, blend), _is.Frost))];
        for (int i = 0; i < pose.Meshes.Count; i++) if (pose.Meshes[i].Maps is not { Translucent: true } && model.Parts[i].Name != "frame") scene.Batches.Add(new(pose.Meshes[i], own) { Id = "self-shadow", Passes = RenderPass.Shadow });
        if (!seen) return; var below = _own2 ??= Wardrobe.Below(Id).CreatePose(SkinningMode.Gpu); below.SetLocal(_bones); foreach (var mesh in below.Meshes) scene.Batches.Add(new(mesh, own) { Id = "self", Passes = RenderPass.Color });
    }

    private SkinPose Pose(int level, SkinnedModel model) { _models[level] = model; return _poses[level] = model.CreatePose(SkinningMode.Gpu); }
    /// <summary>Add him to the picture.</summary>
    /// <param name="far">Metres from the eye.</param>
    public void Draw(Scene scene, in Matrix4x4 place, float blend, float far, string? name = null)
    {
        int level = far < 1.7f ? Wardrobe.Closest : far < 2.1f ? 1 : far < 18 ? 2 : 3; bool Has(int l) => _poses[l] != null || Wardrobe.Ask(Id, l) is { } made && Pose(l, made) != null; if (far < 4) _alone = 0;
        // Whoever comes closer is made in more detail before one sees it, and until that is done he stays as he is. Whom nobody has seen yet, or only from afar, is made at once.
        if (_poses[level] == null) { int coarse = level; while (coarse < 4 && _poses[coarse] == null) coarse++; if (coarse == 4 || level < 2 && coarse == 3) Pose(level, Wardrobe.Cut(Id, level)); else if (!Has(level)) level = coarse; }
        if (far < 22 && Has(2) && far < 4 && Has(1)) Has(Wardrobe.Closest); var pose = _poses[level]!; var model = _models[level]!; Solve(blend); Grasp(place);
        if (level < 3)
        {
            for (int i = 0; i < _shape.Length; i++) _shape[i] = 0; _face.Evaluate(_shape); Span<float> screams = stackalloc float[_now?.Face == "scream" ? _shape.Length : 0]; if (screams.Length > 0) _shape.CopyTo(screams); _mouth?.SampleMorphs(_shape, Min(_mouthTime + blend * World.Dt, _mouth.Duration), false); /* Who screams does not shut his mouth between two syllables. */ for (int i = 0; i < screams.Length; i++) _shape[i] = Max(_shape[i], screams[i]); if (_brow >= 0 && _mouth != null) _shape[_brow] = Min(1, _shape[_brow] + .45f * Max(0, float.Lerp(_was.Voice, _is.Voice, blend) - .35f)); for (int i = 0; i < _load.Length; i++) _shape[_load[i]] = i switch { 0 => float.Lerp(_was.Load.X, _is.Load.X, blend), 1 => float.Lerp(_was.Load.Y, _is.Load.Y, blend), _ => float.Lerp(_was.Load.Z, _is.Load.Z, blend) }; { Span<float> few = stackalloc float[model.Morphs.Count]; for (int i = 0; i < few.Length; i++) few[i] = _shape[Wardrobe.Sketch.FindMorph(model.Morphs[i])]; pose.SetLocal(_bones, few); }
        }
        else pose.SetLocal(_bones);
        // The instance carries the wind and the frost to the shaders. Eyes, teeth and brows have plain materials, which it would tint.
        Instance[] own = [new(place, new(Vector3.Lerp(_was.Wind, _is.Wind, blend), _is.Frost))], plain = [new(place, Vector4.One)];
        // The wire of spectacles is too thin for the shadow of a lamp.
        for (int i = 0; i < pose.Meshes.Count; i++) { var mesh = pose.Meshes[i]; scene.Batches.Add(new(mesh, mesh.Shading != null ? own : plain) { Id = name ?? Id, Passes = mesh.Maps is { Translucent: true } ? RenderPass.Transparent : model.Parts[i].Name switch { "shade" => RenderPass.Shadow, "frame" or "beard" or "whiskers" or "bristles" or "lashes" or "down" => RenderPass.Color, "mane" or "fur" when level < 3 => RenderPass.Color, _ => RenderPass.Both } }); }
    }

    // ---- Under lamps: MAD_STAGE=show:man-lake, show:act-row, show:face-lake

    [ModuleInitializer]
    internal static void Turntable()
    {
        var men = new Dictionary<string, (Body Body, int Tick)>();
        void Stand(Scene scene, float tick, string id, Func<int, Bearing> how, Matrix4x4 place, float far)
        {
            if (!men.TryGetValue(id, out var man)) man = (new(id.Split('@')[0]), -1); if (man.Tick > tick) man = (new(id.Split('@')[0]), -1); while (man.Tick < (int)tick) { man.Tick++; man.Body.Tick(how(man.Tick)); } men[id] = man; man.Body.Draw(scene, place, tick - (int)tick, far);
        }
        static Bearing Calm(string? act = null, int since = 0, float speed = 0, Vector3 wind = default, Vector3? look = null, string? gun = null) => new(default, PI, speed, act, since, look, wind, 1, since / 120f % 1, gun, 0, 0, null, 0, .25f, act == null && speed == 0);
        foreach (string id in Outfit.Names.Concat(Enumerable.Range(0, 6).Select(i => $"sailor-{i}")))
        {
            Show.Add("man-" + id, (scene, tick) => Stand(scene, tick, id, t => Calm(wind: new(3, 0, 1)), Matrix4x4.Identity, 1), 2.1f);
            Show.Add("mid-" + id, (scene, tick) => Stand(scene, tick, id, t => Calm(), Matrix4x4.Identity, 9), 2.1f); Show.Add("far-" + id, (scene, tick) => Stand(scene, tick, id, t => Calm(), Matrix4x4.Identity, 40), 2.1f);
            // The same man lower, so that his face is in the middle of the picture. He follows a point that wanders.
            Show.Add("face-" + id, (scene, tick) => Stand(scene, tick, id, t => Calm("idle", t, look: new(Sin(t / 90f) * 2, 1.7f, 3)), Matrix4x4.CreateTranslation(0, -1.52f, 0), 1), .42f);
        }
        foreach (string act in Acts) Show.Add("act-" + act, (scene, tick) => Stand(scene, tick, "boudreau@" + act, t => Calm(act, t), Matrix4x4.Identity, 1), 2.1f);
        Show.Add("act-chase", (scene, tick) => Stand(scene, tick, "danforth-pack@chase", t => Calm(null, t, 4.2f, look: t % 260 is > 200 and < 246 ? new(3.9f, 1.7f, -3.1f) : new(0, 1.6f, 9)) with { Frost = 0 }, Matrix4x4.Identity, 1), 2.1f); Show.Add("act-walk", (scene, tick) => Stand(scene, tick, "atwood@walk", t => Calm(null, t, 1.4f), Matrix4x4.Identity, 1), 2.1f); Show.Add("act-run", (scene, tick) => Stand(scene, tick, "atwood@run", t => Calm(null, t, 3.4f), Matrix4x4.Identity, 1), 2.1f);
        Show.Add("act-trudge", (scene, tick) => Stand(scene, tick, "atwood@trudge", t => Calm(null, t, .95f, new(0, 0, -20)), Matrix4x4.Identity, 1), 2.1f); Show.Add("act-dread", (scene, tick) => Stand(scene, tick, "atwood@dread", t => Calm() with { Nerve = 0 }, Matrix4x4.Identity, 1), 2.1f);
        // One who lies below a tarpaulin while the wind pulls at its corner, and four who froze as they were.
        Shroud? sheet = null; int blown = 0; Body? below = null;
        Show.Add("covered", (scene, tick) =>
        {
            if (below == null) { below = new("mills"); below.Tick(Calm("still") with { Frost = .8f }); below.Tick(Calm("still") with { Frost = .8f }); sheet = new("mills", below.Limbs(below.Place(default, PI)), default, new(.12f, .115f, .075f)); }
            while (blown < (int)tick) sheet!.Tick(new(9, 0, 3), blown++); below.Draw(scene, below.Place(default, PI), 1, 3); sheet!.Draw(scene, 1, .86f, "sheet");
        }, 2.4f);
        Show.Add("stiff", (scene, tick) => { string[] how = ["stiff-sit", "stiff-cover", "stiff-crawl", "stiff-lie"], who = ["larsen", "watkins", "moulton", "fowler"]; for (int i = 0; i < 4; i++) Stand(scene, tick, $"{who[i]}@stiff", t => Calm(how[i], t) with { Frost = 1 }, Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation((i - 1.5f) * 1.5f, 0, 0), 1); }, 3f);
        string[] crew = ["dyer", "danforth", "lake", "gedney", "pabodie", "atwood", "carroll", "mctighe", "larsen", "moulton", "mills", "boudreau"];
        // One man at ten moments, a sixth of a second apart: he starts to run, stops, is hit by a gust, and goes on against the storm.
        static Bearing Weather(int t) => Calm(null, t, t < 60 ? 0 : t < 170 ? 3.3f : t < 330 ? 0 : 1, t is > 250 and < 300 ? new(-9, 0, -21) : t >= 330 ? new(4 * Sin(t / 40f), 0, -20 - 5 * Sin(t / 27f)) : new(0, 0, -2));
        Show.Add("weight", (scene, tick) => { for (int i = 0; i < 10; i++) Stand(scene, tick + i * 10, "atwood@w" + i, Weather, Matrix4x4.CreateRotationY(-PI / 2 + .35f) * Matrix4x4.CreateTranslation((i % 5 - 2) * 1.25f, 0, -(i / 5) * 2.4f), 1); }, 6f);
        Show.Add("crew", (scene, tick) => { for (int i = 0; i < crew.Length; i++) Stand(scene, tick, crew[i], t => Calm(), Matrix4x4.CreateTranslation((i % 6 - 2.5f) * 1.0f, 0, i / 6 * -1.3f), 1); }, 5f);
        // Many at once in front of a camera at +Z: six faces in two rows, and the gestures six at a time.
        string[] heads = ["dyer", "danforth", "lake", "gedney", "pabodie", "boudreau"];
        Show.Add("faces", (scene, tick) => { for (int i = 0; i < 6; i++) Stand(scene, tick, heads[i], t => Calm("idle", t, look: new(0, 1.6f, 3)), Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation((2.5f - i) * .46f, -1.2f, 0), 1); }, 1.2f);
        // A face from near: he speaks, he is afraid, he screams.
        var said = new Line("show", "danforth", "It was alive. I saw the eyes, all of them, before the light went out.");
        foreach (var (name, face, says) in ((string, string?, bool)[])[("speaks", null, true), ("afraid", "fear", false), ("screams", "scream", false)]) foreach (string id in Outfit.Names)
        {
            string key = $"{id}@{name}"; Show.Add($"{name}-{id}", (scene, tick) => { if (!men.TryGetValue(key, out var man)) men[key] = man = (new(id) { Mood = face }, -1); Stand(scene, tick, key, t => Calm("idle", t, look: new(0, 1.7f, 3)) with { Says = says ? said : null, SaysSince = t }, Matrix4x4.CreateTranslation(0, -1.52f, 0), 1); }, .42f);
        }
        // One face in six moods: he calls, sees what cannot be, gasps, aims, smiles, and it hurts.
        string[] moods = ["shout", "frozen", "pant", "aim", "wave", "hurt"]; Show.Add("moods", (scene, tick) => { for (int i = 0; i < 6; i++) Stand(scene, tick, "danforth@" + moods[i], t => Calm(moods[i], t, look: new(0, 1.6f, 3)) with { Frost = 0 }, Matrix4x4.CreateTranslation((i - 2.5f) * .9f, -1.2f, 0), 1); }, 1.2f);
        string[] all = [.. Acts]; for (int page = 0; page * 6 < all.Length; page++)
        {
            int first = page * 6; Show.Add("acts-" + page, (scene, tick) => { for (int i = first; i < Math.Min(all.Length, first + 6); i++) { string act = all[i]; Stand(scene, tick, "boudreau@" + act, t => Calm(act, t), Matrix4x4.CreateRotationY(PI + .5f) * Matrix4x4.CreateTranslation(1.9f - (i - first) % 3 * 1.9f, (i - first) / 3 * -2.1f, 0), 1); } }, 5f);
        }
    }
}
