using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The two arms that the player sees, and the sword between them. The sword leads: the hands close around its grip wherever it goes, and the elbows follow.
/// Only the picture knows them. The rules know the sword alone.
/// </summary>
internal sealed class Limbs
{
    // The blade bends back from its grip, so the line from the hand to the point leaves the grip at a small angle.
    private const float Lean = .0812f, Below = -.128f, Upper = .28f, Fore = .26f;
    internal static readonly Vector3 Palm = new(.002f, -.0175f, -.066f);
    private static readonly Matrix4x4 Mirror = Matrix4x4.CreateScale(-1, 1, 1);

    /// <summary>One arm, kept as if it were a right one. The left one is drawn in a mirror.</summary>
    private sealed class Side { public SkinPose? Pose; public readonly Sleeve Sleeve = new(); public readonly Bone[] Bones = [.. Kit.Rest]; public readonly float[] Curl = new float[Curls.Size]; }
    private readonly Side _right = new(), _left = new();

    /// <summary>How much blood is on the blade and on the arms, how wet they are, and how bright a charm on the steel glows.</summary>
    public float Blood, Stained, Wet, Glow, Cold;
    /// <summary>From 0 for hands that rest on the grip to 1 for hands that wring it.</summary>
    public float Wring;
    /// <summary>Where the shoulders are, and how far the body has turned with a blow, in radians. Positive turns to the left.</summary>
    public Vector3 Shoulders = new(0, -.235f, .10f); public float Twist;
    /// <summary>How much further apart the shoulders are, for work with the elbows out.</summary>
    public float Wide;
    /// <summary>From 0 to 1, how far the hands are above the head. Then the elbows go out to the sides and the shoulders up, and the arms are where they do not hide what one strikes at.</summary>
    public float Over;
    /// <summary>The hands come down from above the head. The elbows then hang under them and not beside them, or the arms would shut the view in the moment of the blow.</summary>
    public float Falls;
    /// <summary>One lies on one's back and both hands are above the face, whatever they hold.</summary>
    public bool Lies;
    /// <summary>From 0 for a left hand on the grip to 1 for one that has let go and hangs at the hip, out of sight.</summary>
    public float Off;
    /// <summary>What the left hand does instead of holding the grip, seen in its mirror, and how much of it does that.</summary>
    public (Vector3 At, Quaternion Turn, float[] Curl, float Free)? Hand;

    /// <summary>A turn from where the fingers and where the back of the hand point.</summary>
    public static Quaternion Facing(Vector3 fingers, Vector3 back) { fingers = Vector3.Normalize(fingers); back = Vector3.Normalize(back - fingers * Vector3.Dot(back, fingers)); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, fingers, back))); }
    private static readonly Dictionary<float, float[]> _around = [];
    /// <summary>What the right hand does instead of holding the grip, and whether there is no sword at all.</summary>
    public (Vector3 At, Quaternion Turn, float[] Curl, float Free)? Right; public bool Bare;
    /// <summary>The left hand around a thin stick, all in its mirror: a point on the stick, where the stick goes beyond the thumb, and about where the back of the hand is.</summary>
    public static (Vector3 At, Quaternion Turn, float[] Curl) Around(Vector3 on, Vector3 along, Vector3 back, float radius = .0084f)
    {
        float Off = radius + .0021f; const float Reach = .012f, Slant = .42f; back = Vector3.Normalize(back - along * Vector3.Dot(back, along)); var edge = Vector3.Cross(along, back); var (sin, cos) = MathF.SinCos(Slant); var fingers = edge * cos + along * sin;
        // In the axes of the hand it is the same each time, so the fingers close once.
        if (!_around.TryGetValue(radius, out var curl)) _around[radius] = curl = Grasp.Close(Palm - new Vector3(0, Off, Reach), new(-cos, 0, -sin), new(-sin, 0, cos), new(radius), Curls.Of("right"));
        return (on + back * Off - fingers * Reach, Facing(fingers, back), curl);
    }
    private static Vector3 Eye(Vector3 v) => new(v.X, v.Y, -v.Z);

    /// <summary>The sword in the space of the eyes, where -Z is ahead: its left face, its grip and its edge as rows.</summary>
    public static Matrix4x4 Sword(in Carry c)
    {
        var line = Vector3.Normalize(Eye(c.Point)); var edge = Eye(c.Edge); edge = Vector3.Normalize(edge - line * Vector3.Dot(edge, line)); var (sin, cos) = MathF.SinCos(Lean); var up = line * cos + edge * sin; var ahead = edge * cos - line * sin; var side = Vector3.Cross(up, ahead); var at = Eye(c.Hilt);
        return new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, at.X, at.Y, at.Z, 1);
    }

    /// <summary>Draw both arms and the sword.</summary>
    /// <param name="eyes">From the space of the eyes to the world.</param>
    public void Draw(Scene scene, in Carry carry, in Matrix4x4 eyes, bool near = true)
    {
        var sword = Sword(carry); Close(_right, sword, 0, false); Close(_left, sword, Below, true);
        if (Off >= 1 && Hand == null) { Add(scene, _right, eyes, false, near); Steel(scene, sword * eyes, near); return; }
        Add(scene, _right, eyes, false, near); Add(scene, _left, Mirror * eyes, true, near); if (Bare) return;
        // Drawn a little smaller and nearer it stands at the same place in the picture, and a thick coat closes only over what is really in it.
        Steel(scene, sword * (Inside && !Flesh ? Matrix4x4.CreateScale(.88f) : Matrix4x4.Identity) * eyes, near && !Inside);
    }
    /// <summary>The scabbard, where the sword is when it is home.</summary>
    public static void Scabbard(Scene scene, in Carry home, in Matrix4x4 eyes) { Instance[] one = [new(Sword(home) * eyes, Vector4.Zero)]; foreach (var (name, mesh) in Kit.Scabbard) scene.Batches.Add(new(mesh, one) { FirstPerson = true, Layers = 1 | Layer, Id = "scabbard-" + name }); }
    /// <summary>Is the blade in something, which then covers it?</summary>
    public bool Inside;
    /// <summary>How far from the hand the steel is seen then, or 0 for all of it.</summary>
    public float Goes;
    /// <summary>The blade sticks, and the part that is inside is not drawn.</summary>
    public bool Sticks;
    /// <summary>What only your own arms and sword are in, so that a light can be for them alone.</summary>
    public const int Layer = 1 << 9;
    /// <summary>It is in bare skin, which no coat hides, so it is drawn exactly where it is, with its wound.</summary>
    public bool Flesh;
    /// <summary>How much moon runs along the edge, from 0 to 1, and where on it that is the strongest, from the guard to the point.</summary>
    public (float Much, float Where) Moon;
    // A line thinner than a pixel breaks into dots as soon as it moves, so it is always two pixels wide, and it is weaker instead of thinner.
    private const int Steps = 6;
    internal static readonly Mesh[] Line = [.. Enumerable.Range(1, Steps).Select(i => { float k = i / (float)Steps; k *= k; return Solid.Box(new(1)).With(new PbrMaterial(new(.02f, .02f, .025f, 1), 0, 1, new(.62f * k, .86f * k, 1.25f * k))); })];
    private void Gleam(Scene scene, in Matrix4x4 at)
    {
        if (Moon.Much < .02f || Inside) return; var rim = Kit.Rim; var all = new List<Instance>[Steps];
        for (int i = 0; i + 1 < rim.Length; i++)
        {
            float u = (i + .5f) / (rim.Length - 1), off = (u - Moon.Where) / .17f; int step = (int)MathF.Round(MathF.Sqrt(Moon.Much * MathF.Exp(-off * off)) * Steps); if (step < 1) continue; var d = rim[i + 1] - rim[i]; float l = d.Length();
            (all[step - 1] ??= []).Add(new(Matrix4x4.CreateScale(.0014f, l * 1.03f, .0014f) * Canvas.Upright(d / l) * Matrix4x4.CreateTranslation((rim[i] + rim[i + 1]) / 2) * at, Vector4.One));
        }
        for (int i = 0; i < Steps; i++) if (all[i] != null) scene.Batches.Add(new(Line[i], [.. all[i]]) { FirstPerson = true, Id = "gleam" + i, Passes = RenderPass.Color });
    }
    public void Steel(Scene scene, in Matrix4x4 at, bool near) { if (near) Gleam(scene, at); if (Inside && Goes > 0 && !Sticks && Flesh) scene.Batches.Add(new(Kit.Gash(Goes), [new(at, Vector4.One)]) { Layers = 1 | Layer, Id = "gash", Passes = RenderPass.Color }); Instance[] one = [new(at, new(Blood, Wet, Glow, 0))]; foreach (var (name, mesh) in Sticks ? Kit.Sunk(Strokes.Long - Strokes.Deep) : Inside && Goes > 0 ? Kit.Sunk(Goes) : Kit.Katana) scene.Batches.Add(new(mesh, one) { FirstPerson = near, Layers = near || Inside ? 1 | Layer : 1, Id = "katana-" + name }); }

    // The handle lies across the palm from the ball of the index finger to the heel, so a hand stands at a slant to it. Both thumbs point up the blade,
    // and the web beside them lies on its back.
    private void Close(Side side, in Matrix4x4 sword, float down, bool left)
    {
        Vector3 x = -new Vector3(sword.M11, sword.M12, sword.M13), y = new(sword.M21, sword.M22, sword.M23), z = new(sword.M31, sword.M32, sword.M33), o = sword.Translation + y * down; if (left) (x, y, z, o) = (-Flip(x), Flip(y), Flip(z), Flip(o));
        var g = left ? Lower : Higher; var back = x * g.Back.X + z * g.Back.Z; var fingers = x * g.Fingers.X + y * g.Fingers.Y + z * g.Fingers.Z; var turn = Facing(fingers, back); var at = o + back * g.Off - fingers * g.Reach;
        // Squeeze mostly with the last two fingers. The index guides the blade.
        for (int i = 0; i < Curls.Size; i++)
        {
            float squeeze = i switch { 0 or 16 => 0, < 4 => .025f, < 7 => .018f, < 10 => .04f, _ => .065f };
            side.Curl[i] = g.Curl[i] + squeeze * Wring;
        }
        if (left && Off > 0)
        {
            // The thumb clears first. The little finger is the last to let go,
            // and the first to find the silk when the hand comes back.
            var loose = Curls.Of("loose");
            for (int i = 0; i < Curls.Size; i++)
            {
                float lag = i is >= 4 and < 16 ? .04f + .035f * ((i - 4) / 3) : 0;
                float open = Easing.Smooth(Math.Clamp((Off - lag) / .32f, 0, 1));
                side.Curl[i] = float.Lerp(side.Curl[i], loose[i], open);
            }
            float go = Easing.Smooth(Math.Clamp((Off - .15f) / .85f, 0, 1));
            at = Vector3.Lerp(at, new(.34f, -.66f, -.12f), go) + new Vector3(.05f, 0, 0) * MathF.Sin(MathF.PI * go); turn = Quaternion.Slerp(turn, Facing(new(-.1f, -.75f, -.6f), new(1, 0, 0)), go);
        }
        if (left && Hand is { } hand) { at = Vector3.Lerp(at, hand.At, hand.Free); turn = Quaternion.Slerp(turn, hand.Turn, hand.Free); for (int i = 0; i < Curls.Size; i++) side.Curl[i] = float.Lerp(side.Curl[i], hand.Curl[i], hand.Free); }
        if (!left && Right is { } other) { at = Vector3.Lerp(at, other.At, other.Free); turn = Quaternion.Slerp(turn, other.Turn, other.Free); for (int i = 0; i < Curls.Size; i++) side.Curl[i] = float.Lerp(side.Curl[i], other.Curl[i], other.Free); }
        var (ts, tc) = MathF.SinCos(left ? -Twist : Twist); var shoulder = new Vector3((.195f + Wide) * tc, 0, -(.195f + Wide) * ts) + (left ? Flip(Shoulders) : Shoulders); float over = Lies ? 1 : left ? Over * (1 - (Hand?.Free ?? Off)) : Over * (1 - (Right?.Free ?? 0)); Bend(side, at, turn, Vector3.Lerp(shoulder, new(.27f, .03f, .15f), over), over, Falls);
    }
    /// <summary>How a hand lies on the grip, in the axes of the sword: X away from the palm, Y up the blade and Z the edge.</summary>
    private sealed class Hold
    {
        public readonly Vector3 Back, Fingers; public readonly float Off, Reach; public readonly float[] Curl;
        /// <param name="roll">How far the web beside the thumb lies on the back of the sword, in radians.</param>
        /// <param name="slant">How far the knuckles stand up the blade.</param>
        public Hold(float roll, float slant, float off, float reach, float down)
        {
            var (rs, rc) = MathF.SinCos(roll); var (ss, sc) = MathF.SinCos(slant); Back = new(rc, 0, -rs); Fingers = new(rs * sc, ss, rc * sc); (Off, Reach) = (off, reach);
            // The same axes, seen from the hand.
            var side = Vector3.Cross(Back, Fingers); Vector3 Seen(Vector3 v) => new(Vector3.Dot(v, side), Vector3.Dot(v, Back), -Vector3.Dot(v, Fingers));
            float t = Math.Clamp((down + .205f) / .245f, 0, 1), waist = 1 - .10f * MathF.Sin(MathF.PI * t); Curl = Grasp.Close(Palm - Seen(Back * off - Fingers * reach), Seen(Vector3.UnitY), Seen(Vector3.UnitZ), new Vector2(.0130f, .0192f) * waist + new Vector2(.0022f), Curls.Of("right"));
        }
    }
    private static readonly Hold Higher = new(.50f, .62f, .0180f, .013f, 0), Lower = new(.60f, .66f, .0180f, .013f, Below);
    private static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z);

    // Two bones from the shoulder to the wrist, and then the fingers.
    private static void Bend(Side side, Vector3 at, Quaternion turn, Vector3 shoulder, float over = 0, float falls = 0)
    {
        var wrist = at - Vector3.Transform(Palm, turn); var way = wrist - shoulder; float far = way.Length();
        // The shoulder follows a far reach.
        if (far > Upper + Fore - .015f) { shoulder += way * ((far - Upper - Fore + .015f) / far); way = wrist - shoulder; far = way.Length(); }
        if (far < .16f) { shoulder -= Vector3.Normalize(way + new Vector3(0, 0, -.001f)) * (.16f - far); way = wrist - shoulder; far = way.Length(); }
        way /= far; var hand = Vector3.Transform(-Vector3.UnitZ, turn); float raised = (1 - falls) * Math.Clamp((wrist.Y + .08f) / .28f, 0, 1); var pole = Vector3.Lerp(new(.55f, -1, .25f), new(1.5f, -.25f, -.1f), raised) - hand * .55f; pole = Vector3.Lerp(pole, new(1.8f, .10f, .45f), over); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
        float a = (Upper * Upper - Fore * Fore + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, Upper * Upper - a * a));
        // The elbow swings around the line from shoulder to wrist to where the wrist has to bend least, but not far from where it hangs.
        var across = Vector3.Cross(way, pole); float Cost(float s) { var (sin, cos) = MathF.SinCos(s); var f = Vector3.Normalize(wrist - shoulder - way * a - (pole * cos + across * sin) * h); float bent = MathF.Acos(Math.Clamp(Vector3.Dot(f, hand), -1, 1)); return bent * bent + 4 * MathF.Max(0, bent - .9f) * MathF.Max(0, bent - .9f) + (.22f + 6 * over) * s * s; }
        const float Step = .16f; float best = 0, least = float.MaxValue; for (int i = -9; i <= 9; i++) { float cost = Cost(i * Step); if (cost < least) (best, least) = (i * Step, cost); }
        float below = Cost(best - Step), above = Cost(best + Step), curve = below + above - 2 * least; if (curve > 1e-5f) best += Math.Clamp((below - above) / (2 * curve), -.5f, .5f) * Step;
        pole = pole * MathF.Cos(best) + across * MathF.Sin(best); var elbow = shoulder + way * a + pole * h;
        var u = Vector3.Normalize(elbow - shoulder); var f = Vector3.Normalize(wrist - elbow); var bones = side.Bones; var upper = Facing(u, -pole + u * .01f); var bend = Vector3.Cross(u, f); var fore = bend.LengthSquared() < 1e-5f ? upper : Quaternion.Normalize(Between(u, f) * upper);
        // The forearm shares the turn of the hand, more and more toward the wrist.
        var rest = Quaternion.Conjugate(fore) * turn; float roll = 2 * MathF.Atan2(rest.Z, rest.W); if (roll > MathF.PI) roll -= MathF.Tau; if (roll < -MathF.PI) roll += MathF.Tau;
        fore *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .30f); var twist = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .45f);
        bones[0] = bones[0] with { Translation = shoulder, Rotation = upper }; bones[1] = bones[1] with { Rotation = Quaternion.Conjugate(upper) * fore }; bones[2] = bones[2] with { Rotation = twist }; bones[3] = bones[3] with { Rotation = Quaternion.Conjugate(fore * twist) * turn };
        Curls.Fill(bones, side.Curl);
    }
    private static Quaternion Between(Vector3 a, Vector3 b) { var c = Vector3.Cross(a, b); return Quaternion.Normalize(new(c, 1 + Vector3.Dot(a, b))); }

    /// <summary>The moment that is drawn, in seconds. The sleeves live by it.</summary>
    public float Time = float.NaN;
    private void Add(Scene scene, Side side, in Matrix4x4 at, bool left, bool near)
    {
        if (!float.IsNaN(Time) && Matrix4x4.Invert(at, out var back))
        {
            side.Sleeve.Follow(side.Bones, Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitY, back)), Time);
            scene.Batches.Add(new(side.Sleeve.Mesh, [new(at, new(Stained, Wet, Cold, left ? 1 : 0))]) { Id = Own + (left ? "sleeve-left" : "sleeve-right"), FirstPerson = near, Layers = _reads ? Layer : near ? 1 | Layer : 1 });
        }
        var pose = side.Pose ??= Kit.Arm.CreatePose(SkinningMode.Gpu); pose.SetLocal(side.Bones); Instance[] one = [new(at, new(Stained, Wet, Cold, left ? 1 : 0))];
        for (int i = 0; i < pose.Meshes.Count; i++) { string part = Kit.Arm.Parts[i].Name; if (part == (left ? "beads" : "iron")) continue; scene.Batches.Add(new(pose.Meshes[i], one) { Id = Own + "arm-" + part, FirstPerson = near, Layers = _reads ? Layer : near ? 1 | Layer : 1 }); }
    }

    /// <summary>Both hands around two upright rods, such as the rolls of a scroll, given in the space of the eyes. No sword.</summary>
    public void Rods(Scene scene, in Matrix4x4 eyes, Vector3 rightRod, Vector3 leftRod, float radius)
    {
        // The palm lies behind the rod, the fingers go round it from the back, and the thumb stays in front. No two hands hold a thing alike.
        const float Reach = .012f; float off = radius + .004f;
        void Take(Side hand, int which, Vector3 rod, Vector3 back, Vector3 fingers)
        {
            back = Vector3.Normalize(back); fingers = Vector3.Normalize(fingers - back * Vector3.Dot(back, fingers));
            if (_rods[which] == null) { var side = Vector3.Cross(back, fingers); Vector3 Seen(Vector3 v) => new(Vector3.Dot(v, side), Vector3.Dot(v, back), -Vector3.Dot(v, fingers)); _rods[which] = Grasp.Close(Palm - Seen(back * off - fingers * Reach), Seen(Vector3.UnitY), Seen(Vector3.UnitZ), new(radius + .0008f), Curls.Of("strip")); }
            _rods[which]!.CopyTo(hand.Curl, 0); Bend(hand, rod + back * off - fingers * Reach, Facing(fingers, back), new Vector3(.215f, -.30f, .06f));
        }
        Take(_right, 0, rightRod, new(.62f, -.05f, -.80f), new(-.78f, .30f, -.60f)); Take(_left, 1, Flip(leftRod) + new Vector3(0, .030f, 0), new(.74f, .02f, -.68f), new(-.66f, .10f, -.72f));
        // Only the light one reads by falls on them, and not the lantern at the hip.
        _reads = true; Add(scene, _right, eyes, false, true); Add(scene, _left, Mirror * eyes, true, true); _reads = false;
    }
    /// <summary>A name before those of its parts, for arms that are drawn beside those of the hunter.</summary>
    public string Own = "";
    private bool _reads; private static readonly float[]?[] _rods = new float[2][];

    /// <summary>One bare arm that belongs to nobody one sees: the palm, how it is turned, the shoulder, and the fingers, in a space where -Z is ahead of it.</summary>
    public void Reaches(Scene scene, Vector3 at, Quaternion turn, Vector3 shoulder, float[] curl, in Matrix4x4 to) { curl.CopyTo(_right.Curl, 0); Bend(_right, at, turn, shoulder); Add(scene, _right, to, false, false); }

    /// <summary>One open arm for the turntable, with its palm down and its fingers along -Z.</summary>
    public void Alone(Scene scene, bool left, string fist, in Matrix4x4 at) { var side = left ? _left : _right; Curls.Of(fist).CopyTo(side.Curl, 0); Bend(side, new(0, 0, -.40f), Facing(new(0, .1f, -1), Vector3.UnitY), new(0, .05f, .13f)); Add(scene, side, left ? Mirror * at : at, left, false); }
}
