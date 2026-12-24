using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Elderly;

namespace MantisProject;

/// <summary>What one arm does. Places are in the space of the whole creature: metres, standing at the origin and looking north.</summary>
/// <param name="Wrist">Where the stalk ends and the branches begin.</param>
/// <param name="Bow">How the stalk bends on its way there, as a pull on its middle.</param>
/// <param name="Splay">How far the branches open: 0 is a bundle and 1 a star.</param>
/// <param name="Curl">Radians that the tendrils bend toward the middle of the hand, or away from it below zero.</param>
/// <param name="Long">How far branches and tendrils stretch. 1 is at rest.</param>
/// <param name="Stir">How much the tendrils move by themselves.</param>
internal record struct Limb(Vector3 Wrist, Vector3 Bow, float Splay, float Curl, float Long = 1, float Stir = 1)
{
    public static Limb Lerp(in Limb a, in Limb b, float t) => new(Vector3.Lerp(a.Wrist, b.Wrist, t), Vector3.Lerp(a.Bow, b.Bow, t), float.Lerp(a.Splay, b.Splay, t), float.Lerp(a.Curl, b.Curl, t), float.Lerp(a.Long, b.Long, t), float.Lerp(a.Stir, b.Stir, t));
}

/// <summary>Where a paddle stands, the way out of the ground there, and how far it hangs in the air.</summary>
internal record struct Fin(Vector3 At, Vector3 Up, float Lift)
{
    public static Fin Lerp(in Fin a, in Fin b, float t) => new(Vector3.Lerp(a.At, b.At, t), Vector3.Lerp(a.Up, b.Up, t), float.Lerp(a.Lift, b.Lift, t));
}

/// <summary>One of the five wings.</summary>
/// <param name="Open">0 lies folded in its furrow and 1 is spread.</param>
/// <param name="Sweep">Radians that it turns around the barrel.</param>
/// <param name="Raise">Radians that it lifts from the level.</param>
/// <param name="Twist">Radians that the sail turns about its own length: 0 stands like a sail and PI/2 lies like a leaf.</param>
/// <param name="Bend">How the air bends the rods.</param>
internal record struct Sail(float Open, float Sweep = 0, float Raise = 0, float Twist = 0, float Bend = 0)
{
    public static Sail Lerp(in Sail a, in Sail b, float t) => new(float.Lerp(a.Open, b.Open, t), float.Lerp(a.Sweep, b.Sweep, t), float.Lerp(a.Raise, b.Raise, t), float.Lerp(a.Twist, b.Twist, t), float.Lerp(a.Bend, b.Bend, t));
}

/// <summary>A whole Old One at one moment, as an animator thinks of it. <see cref="Solve"/> turns it into bones.</summary>
internal sealed class ElderPose
{
    /// <summary>How far the bottom of the barrel is from where it stands at rest, and how the barrel leans.</summary>
    public Vector3 Shift; public Quaternion Lean = Quaternion.Identity;
    /// <summary>Radians that the barrel bends from its bottom to its top, about X and Z.</summary>
    public Vector2 Bend;
    /// <summary>How long and how wide it makes itself. Folding through a crack makes X small.</summary>
    public float Long = 1; public Vector2 Girth = Vector2.One;
    /// <summary>A breath that travels up the barrel, from 0 to 1 and round again, and how deep it is.</summary>
    public float Breath, Depth = 1;
    public readonly Limb[] Arms = new Limb[Sides]; public readonly Fin[] Feet = new Fin[Sides]; public readonly Sail[] Wings = new Sail[Sides];
    /// <summary>Where each eye looks, how far its tube stretches and how far its lids are open.</summary>
    public readonly Vector3[] Gaze = new Vector3[Sides]; public readonly float[] Stalk = new float[Sides], Lids = new float[Sides];
    /// <summary>How the head nods, about X and Z, and how far its points lift. At -1.4 they cling to the neck.</summary>
    public Vector2 Nod; public float Points;
    /// <summary>How far the red tubes rise, and how wide their bells open.</summary>
    public float Pipes, Bells;
    /// <summary>Seconds, for everything that stirs by itself.</summary>
    public float Time;
    /// <summary>0 for a body whose head is gone.</summary>
    public float Head = 1;
    /// <summary>What is left of each arm and each eye, from 1 to 0.</summary>
    public readonly float[] ArmLeft = [1, 1, 1, 1, 1], EyeLeft = [1, 1, 1, 1, 1];

    /// <summary>How high the ground is, and the table it lies on if there is one. Branches and tendrils lie down on them instead of going through.</summary>
    public float Ground = float.NegativeInfinity, Board;
    private Quaternion Rest(Vector3 from, Quaternion q, float far, float thick)
    {
        var way = Vector3.Transform(Vector3.UnitY, q); var end = from + way * far; float top = Ground; if (Board > 0 && Abs(end.X) < .46f && Abs(end.Z + .05f) < 1 && from.Y > Board - .03f) top = Board; top += thick; if (end.Y >= top) return q;
        // It turns only as far as it must, and keeps its length by reaching farther along the ground.
        float up = Math.Clamp((top - from.Y) / far, -1, 1), wide = Sqrt(way.X * way.X + way.Z * way.Z); var flat = wide > .05f ? new Vector3(way.X, 0, way.Z) / wide : Vector3.Normalize(Vector3.Transform(Vector3.UnitX, q) * new Vector3(1, 0, 1) + new Vector3(1e-4f, 0, 0)); return Toward(q, flat * Sqrt(1 - up * up) + new Vector3(0, up, 0), PI);
    }

    public void Move(Vector3 by) { Shift += by; for (int s = 0; s < Sides; s++) { Arms[s].Wrist += by; Feet[s].At += by; } }
    public void Copy(ElderPose from) { Mix(from, from, 0); }
    /// <summary>Become something between two others.</summary>
    public void Mix(ElderPose a, ElderPose b, float t)
    {
        Shift = Vector3.Lerp(a.Shift, b.Shift, t); Lean = Quaternion.Normalize(Quaternion.Slerp(a.Lean, b.Lean, t)); Bend = Vector2.Lerp(a.Bend, b.Bend, t); Long = float.Lerp(a.Long, b.Long, t); Girth = Vector2.Lerp(a.Girth, b.Girth, t); Breath = t < .5f ? a.Breath : b.Breath; Depth = float.Lerp(a.Depth, b.Depth, t);
        Nod = Vector2.Lerp(a.Nod, b.Nod, t); Points = float.Lerp(a.Points, b.Points, t); Pipes = float.Lerp(a.Pipes, b.Pipes, t); Bells = float.Lerp(a.Bells, b.Bells, t); Time = float.Lerp(a.Time, b.Time, t); Head = float.Lerp(a.Head, b.Head, t);
        for (int s = 0; s < Sides; s++)
        {
            Arms[s] = Limb.Lerp(a.Arms[s], b.Arms[s], t); Feet[s] = Fin.Lerp(a.Feet[s], b.Feet[s], t); Wings[s] = Sail.Lerp(a.Wings[s], b.Wings[s], t); Gaze[s] = Vector3.Lerp(a.Gaze[s], b.Gaze[s], t); Stalk[s] = float.Lerp(a.Stalk[s], b.Stalk[s], t); Lids[s] = float.Lerp(a.Lids[s], b.Lids[s], t); ArmLeft[s] = float.Lerp(a.ArmLeft[s], b.ArmLeft[s], t); EyeLeft[s] = float.Lerp(a.EyeLeft[s], b.EyeLeft[s], t);
        }
    }

    // ---- Bones

    private readonly Vector3[] _at = new Vector3[SpineCount]; private readonly Quaternion[] _turn = new Quaternion[SpineCount]; private readonly Vector3[] _size = new Vector3[SpineCount];
    /// <summary>Where a point of the resting barrel is now, and how it is turned.</summary>
    public (Vector3 At, Quaternion Turn) On(Vector3 rest)
    {
        float x = Math.Clamp((rest.Y - Low) / SpinePiece, 0, SpineCount - 1.001f); int i = (int)x; float f = x - i; f = f * f * (3 - 2 * f);
        Vector3 P(int k) => _at[k] + Vector3.Transform((rest - SpineAt(k)) * _size[k], _turn[k]); return (Vector3.Lerp(P(i), P(i + 1), f), Quaternion.Slerp(_turn[i], _turn[i + 1], f));
    }
    /// <summary>The spine alone, for whoever asks where the shoulders are before the arms are set.</summary>
    public void Stand()
    {
        var at = new Vector3(0, Low, 0) + Shift; for (int i = 0; i < SpineCount; i++)
        {
            float t = i / (SpineCount - 1f); _turn[i] = Quaternion.Normalize(Lean * Quaternion.CreateFromYawPitchRoll(0, Bend.X * (t - .2f), Bend.Y * (t - .2f))); float breath = 1 + .022f * Depth * Sin(Breath * Tau - t * 2.4f) * Sin(PI * (.15f + .7f * t)); _size[i] = new(Girth.X * breath, Long, Girth.Y * breath);
            _at[i] = at; at += Vector3.Transform(new(0, SpinePiece * Long, 0), _turn[i]);
        }
    }
    public Vector3 Shoulder(int side) => On(Out(Way(side)) * (Round5(Way(side), Belt) + .02f) + new Vector3(0, Belt, 0)).At;

    private static Quaternion Basis(Vector3 y, Vector3 z)
    {
        y = Vector3.Normalize(y); z -= y * Vector3.Dot(z, y); if (z.LengthSquared() < 1e-8f) z = Vector3.Cross(Abs(y.X) < .8f ? Vector3.UnitX : Vector3.UnitZ, y); z = Vector3.Normalize(z); var x = Vector3.Cross(y, z); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }
    private static Quaternion Toward(Quaternion q, Vector3 way, float much)
    {
        // Turn the Y axis of a frame toward a direction by an angle, and no farther.
        var y = Vector3.Transform(Vector3.UnitY, q); var axis = Vector3.Cross(y, way); float s = axis.Length(); if (s < 1e-5f) return q; float full = Atan2(s, Vector3.Dot(y, way)); return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis / s, Math.Clamp(much, -full, full)) * q);
    }

    /// <summary>Fill the bones of <see cref="ElderSkin"/>.</summary>
    public void Solve(Span<Bone> bones)
    {
        Stand(); for (int i = 0; i < SpineCount; i++) Put(bones, Spine + i, _at[i], _turn[i], _size[i]);
        // The neck and the head follow the top of the barrel.
        var top = _turn[^1]; var nod = Quaternion.Normalize(top * Quaternion.CreateFromYawPitchRoll(0, Nod.X, Nod.Y)); var throat = On(new(0, High, 0)).At + Vector3.Transform(new(0, .07f, 0), top); float gulp = 1 + .05f * Depth * Sin(Breath * Tau - 2.9f); Put(bones, Throat, throat, Quaternion.Slerp(top, nod, .45f), new(gulp, 1, gulp));
        var skull = throat + Vector3.Transform(new(0, Crown - High - .07f, 0), Quaternion.Slerp(top, nod, .6f)); float there = Max(.001f, Head); Put(bones, Skull, skull, nod, new(there)); var hip = On(new(0, Low, 0)); Put(bones, Hip, hip.At, hip.Turn, Vector3.One);
        for (int s = 0; s < Sides; s++) { HeadSide(bones, s, skull, nod, there); LegSide(bones, s, hip.At, hip.Turn); ArmSide(bones, s); WingSide(bones, s); }
    }
    private static void Put(Span<Bone> bones, int i, Vector3 at, Quaternion turn, Vector3 size) => bones[i] = bones[i] with { Translation = at, Rotation = turn, Scale = size };

    private void HeadSide(Span<Bone> bones, int s, Vector3 skull, Quaternion nod, float there)
    {
        // Each point is a finger of two joints.
        var flat = nod * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Way(s)); float lift = Points + .05f * Sin(Time * 1.1f + s * 1.9f); var one = flat * Quaternion.CreateFromAxisAngle(Vector3.UnitX, lift * .5f); var at = skull + Vector3.Transform(new Vector3(0, 0, -.13f) * there, flat); Put(bones, Point + s * 2, at, one, new(there));
        var two = one * Quaternion.CreateFromAxisAngle(Vector3.UnitX, lift * .5f); var tip = at + Vector3.Transform(new Vector3(0, -.008f, -.115f) * there, one); Put(bones, Point + s * 2 + 1, tip, two, new(there));
        // The eye's tube bends from the way of its point to where it looks.
        var end = tip + Vector3.Transform(new Vector3(0, .004f, -.070f) * there, two); var look = Gaze[s].LengthSquared() < 1e-6f ? Vector3.Transform(-Vector3.UnitZ, two) : Vector3.Normalize(Gaze[s]); var up = Vector3.Transform(Vector3.UnitY, two); var q = Basis(Vector3.Transform(new(0, .55f, -1), two), up); float size = there * EyeLeft[s], stretch = Max(.2f, Stalk[s]); int eye = Eye + s * EyeCount;
        for (int k = 0; k < 3; k++) { q = Toward(q, look, .55f); Put(bones, eye + k, end, q, new Vector3(1 / Sqrt(Sqrt(stretch)), stretch, 1 / Sqrt(Sqrt(stretch))) * Max(.001f, there * (.35f + .65f * EyeLeft[s]))); end += Vector3.Transform(new(0, EyePiece * stretch * there, 0), q); }
        var ball = Basis(Vector3.Lerp(Vector3.Transform(Vector3.UnitY, q), look, .85f), up); end += Vector3.Transform(new(0, .010f, 0), ball); float shut = 1 - Lids[s]; Put(bones, eye + 3, end, ball, new(Max(.001f, size))); for (int l = 0; l < 2; l++) Put(bones, eye + 4 + l, end, ball * Quaternion.CreateFromAxisAngle(Vector3.UnitX, (l == 0 ? 1 : -1) * (1.15f * (1 - shut) - .05f)), new(Max(.001f, size)));
        // The mouth tubes start between the points.
        var between = nod * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Way(s) - PI / Sides); var m = Basis(Vector3.Transform(new(0, -.95f + 2.1f * Pipes, -1), between), Vector3.Transform(Vector3.UnitY, between)); var mouth = skull + Vector3.Transform(new Vector3(0, -.022f, -.112f) * there, between); float grow = .75f + .75f * Pipes;
        for (int k = 0; k < MouthCount; k++) { Put(bones, Mouth + s * MouthCount + k, mouth, m, new Vector3(1 + (k == 2 ? .55f * Bells : 0), grow, 1 + (k == 2 ? .55f * Bells : 0)) * there); mouth += Vector3.Transform(new(0, MouthPiece * grow * there, 0), m); m *= Quaternion.CreateFromYawPitchRoll(0, (.30f - .42f * Pipes) * -1 + .10f * Sin(Time * 1.7f + s * 2.4f + k), .08f * Sin(Time * 1.3f + s + k)); }
    }

    private void LegSide(Span<Bone> bones, int s, Vector3 hip, Quaternion turn)
    {
        var way = Out(Way(s)); var fin = Feet[s]; var out_ = Vector3.Transform(way, turn); var from = hip + Vector3.Transform(way * .045f - new Vector3(0, .035f, 0), turn); var up = Vector3.Normalize(fin.Up); var to = fin.At + up * (.035f + fin.Lift);
        // It rises over a knee and comes down flat, or trails when nothing carries it.
        var flat = to - from; flat -= up * Vector3.Dot(flat, up); flat = flat.LengthSquared() < 1e-6f ? out_ : Vector3.Normalize(flat); float far = Vector3.Distance(from, to), rise = Math.Clamp(1.22f - far, .0f, .55f);
        Vector3 a = from + out_ * .38f + up * (.03f + rise * .50f), b = to - flat * .34f + up * (.015f + rise * .16f); Vector3 At(float t) { float u = 1 - t; return from * (u * u * u) + a * (3 * u * u * t) + b * (3 * u * t * t) + to * (t * t * t); }
        var p = At(0); int leg = Leg + s * LegCount; for (int k = 0; k < LegCount; k++) { var next = At((k + 1) / (float)LegCount); var along = next - p; float l = along.Length(); Put(bones, leg + k, p, Basis(along, up), new(1, Math.Clamp(l / LegPiece, .2f, 3), 1)); p = next; }
        var paddle = Basis(Vector3.Normalize(flat - up * (.12f + fin.Lift * 1.6f)), up); int pad = Paddle + s * PaddleCount; Put(bones, pad, p, paddle, Vector3.One); Put(bones, pad + 1, p + Vector3.Transform(new(0, PaddlePiece, 0), paddle), Basis(Vector3.Normalize(flat - up * (.05f + fin.Lift * 2.8f)), up), Vector3.One);
        var between = Out(Way(s) + PI / Sides); var root = hip + Vector3.Transform(between * .07f - new Vector3(0, .05f, 0), turn); var q = Basis(Vector3.Transform(between - new Vector3(0, .55f, 0), turn), Vector3.Transform(Vector3.UnitY, turn)); for (int k = 0; k < RootCount; k++) { Put(bones, Root + s * RootCount + k, root, q, Vector3.One); root += Vector3.Transform(new(0, RootPiece, 0), q); q *= Quaternion.CreateFromYawPitchRoll(0, -.5f + .15f * Sin(Time * .9f + s), .2f * Sin(Time * .7f + s * 2)); }
    }

    private void ArmSide(Span<Bone> bones, int s)
    {
        float left = Max(.001f, ArmLeft[s]), cut = left < .5f ? .001f : 1; var limb = Arms[s]; var way = Out(Way(s)); var (from, turn) = On(way * (Round5(Way(s), Belt) + .005f) + new Vector3(0, Belt, 0)); var out_ = Vector3.Transform(way, turn); var to = limb.Wrist; float far = Vector3.Distance(from, to); Vector3 a = from + out_ * Math.Min(.22f, .16f + far * .15f) * Math.Clamp(.25f + limb.Splay * 4, 0, 1), b = Vector3.Lerp(a, to, .55f) + limb.Bow;
        Vector3 At(float t) { float u = 1 - t; return from * (u * u * u) + a * (3 * u * u * t) + b * (3 * u * t * t) + to * (t * t * t); }
        int arm = Arm + s * ArmCount; var p = from; var frame = Basis(out_, Vector3.Transform(Vector3.UnitY, turn)); for (int k = 0; k < StalkCount; k++) { var next = At((k + 1) / (float)StalkCount * (.35f + .65f * left)); var along = next - p; float l = Max(1e-4f, along.Length()), stretch = l / StalkPiece, thin = Math.Clamp(Pow(stretch, -.32f), .55f, 1.15f); frame = Toward(frame, along / l, 3); Put(bones, arm + k, p, frame, new(thin, stretch, thin)); p = next; }
        // Branches stand in a ring on the end of the stalk, and tendrils in a ring on the end of each branch.
        var hand = Vector3.Transform(Vector3.UnitY, frame); float wide = .10f + .95f * limb.Splay, size = limb.Long; int branch = arm + StalkCount, tendril = branch + 5 * BranchCount;
        for (int i = 0; i < 5; i++)
        {
            float round = (i + .25f + .34f * Sin(i * 4.1f + s * 2.3f)) * Tau / 5; var side = Vector3.Transform(new(Cos(round), 0, Sin(round)), frame); float sway = limb.Stir * .10f * Sin(Time * 1.3f + s * 2.1f + i * 1.7f); var q = Toward(frame, side, wide + sway); var at = p + side * .013f - hand * .012f;
            for (int k = 0; k < BranchCount; k++) { q = Rest(at, q, BranchPiece * size, .014f); Put(bones, branch + i * BranchCount + k, at, q, new Vector3(1, size, 1) * cut); at += Vector3.Transform(new(0, BranchPiece * size, 0), q); q = Toward(q, hand, limb.Curl * .35f); }
            var stem = Vector3.Transform(Vector3.UnitY, q);
            for (int j = 0; j < 5; j++)
            {
                float turned = (j + .5f * (i & 1) + .30f * Sin(j * 3.3f + i * 1.9f + s)) * Tau / 5; var fan = Vector3.Transform(new(Cos(turned), 0, Sin(turned)), q); var t = Toward(q, fan, (.12f + .62f * limb.Splay) * (j == 0 ? .4f : 1)); var tip = at + fan * .006f - stem * .008f; int first = tendril + (i * 5 + j) * TendrilCount; float seed = s * 7.3f + i * 2.9f + j * 1.31f, reach = size * (.68f + .62f * (Sin(seed * 5.1f) * .5f + .5f));
                for (int k = 0; k < TendrilCount; k++)
                {
                    t = Rest(tip, t, TendrilPiece * reach, .005f); Put(bones, first + k, tip, t, new Vector3(1, reach, 1) * cut); tip += Vector3.Transform(new(0, TendrilPiece * reach, 0), t);
                    // Toward the palm, and a slow wave that runs to the tip.
                    var inward = p + hand * (Vector3.Dot(tip - p, hand) + .02f) - tip; if (inward.LengthSquared() > 1e-8f) t = Toward(t, Vector3.Normalize(inward), limb.Curl * (.32f + .16f * k)); float wave = limb.Stir * (.10f + .07f * k); t = Quaternion.Normalize(t * Quaternion.CreateFromYawPitchRoll(0, wave * Sin(Time * 1.9f + seed - k * .9f), wave * Sin(Time * 1.5f + seed * 1.7f - k * .8f)));
                }
            }
        }
    }

    private void WingSide(Span<Bone> bones, int s)
    {
        var sail = Wings[s]; float way = Way(s) + PI / Sides; var (on, turn) = On(new(0, Hinge, 0)); var x = Out(way); var frame = turn * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -(way - PI / 2)); float open = sail.Open;
        // In this frame X leaves the barrel and Y goes up. A spread sail sweeps, lifts and twists about its hinge.
        var spread = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -sail.Sweep * open) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, sail.Raise * open) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, sail.Twist * open); var hinge = On(x * Groove(Hinge).X * new Vector3(1, 0, 1) + new Vector3(0, Hinge, 0)).At;
        for (int r = 0; r < Rods; r++)
        {
            float mine = Grain.Smooth(0, 1, Math.Clamp(open * 1.35f - .35f * (r / (Rods - 1f)), 0, 1)), full = Rod[r] / RodCount, tight = Math.Min(full, 1.30f / RodCount) * (1 - .035f * r), piece = float.Lerp(tight, full, mine); var stack = new Vector3((r % 2 == 0 ? .034f : -.004f) - .010f * Abs(r - 3), 0, (r - 3) * .024f) * (1 - mine) + new Vector3(0, -.05f * r * (r > 3 ? 1.1f : .3f), 0) * mine; float y = Hinge; Vector3 at = stack - new Vector3(.075f, 0, 0) * (1 - mine); bool lowest = r == Rods - 1;
            for (int k = 0; k < RodCount; k++)
            {
                // Folded, the rods lie in the furrow and follow its curve.
                var here = Groove(y); float below = Max(Low - .02f, y - tight); var next = Groove(below); float folded = Atan2(below - y + 1e-3f, next.X - here.X + (k == 0 ? .075f : 0)); if (folded > 0) folded = -PI / 2; y = below; float spreaded = Spread[r] + (sail.Bend + .035f) * (k - .6f) * (r < 4 ? 1 : .6f) * -1, angle = float.Lerp(folded, spreaded, mine);
                var (sin, cos) = SinCos(angle); var dir = new Vector3(cos, sin, 0); var give = Quaternion.Slerp(Quaternion.Identity, spread, mine); var bow = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .05f * k * mine * Sin(Time * 1.1f + s * 2 + r * .5f) * .5f); var q = frame * give * bow; var yy = Vector3.Transform(dir, q); var zz = Vector3.Transform(Vector3.UnitZ, q); Put(bones, Wing + s * WingCount + r * RodCount + k, hinge + Vector3.Transform(at, frame * give), Basis(yy, zz), new(1, piece / full, 1)); at += Vector3.Transform(Vector3.Transform(dir, bow) * piece, Quaternion.Identity);
            }
        }
    }

    // ---- Whole bodies

    /// <summary>At rest: tall, slightly swaying, arms like weed in slow water, each eye on its own.</summary>
    public ElderPose Calm(float time)
    {
        Time = time; Shift = new(.012f * Sin(time * .43f), .012f * Sin(time * .9f), .010f * Sin(time * .37f + 1)); Lean = Quaternion.CreateFromYawPitchRoll(0, .022f * Sin(time * .37f), .022f * Sin(time * .43f)); Bend = new(.05f * Sin(time * .31f + 2), .05f * Sin(time * .39f)); Long = 1; Girth = Vector2.One; Breath = time * .21f % 1; Depth = 1; Nod = new(.20f * Sin(time * .23f + 1) + .05f * Sin(time * .53f), .20f * Sin(time * .19f + 2.2f) + .05f * Sin(time * .47f)); Points = -.85f + .10f * Sin(time * .6f); Pipes = .12f + .06f * Sin(time * .5f); Bells = .1f; Head = 1; Stand();
        for (int s = 0; s < Sides; s++)
        {
            var way = Out(Way(s)); float slow = time * .5f + s * 1.7f; Arms[s] = new(Shoulder(s) + way * (.17f + .02f * Sin(slow)) + new Vector3(.02f * Sin(slow * 1.3f), -.13f + .03f * Sin(slow * .8f), .02f * Cos(slow)), new Vector3(0, .05f, 0), .36f + .08f * Sin(slow * .7f), .22f + .10f * Sin(slow * .9f));
            Feet[s] = new(way * (.98f + .02f * Sin(s * 2.2f)) + Vector3.Cross(way, Vector3.UnitY) * .03f * Sin(s * 1.3f), Vector3.UnitY, 0); Wings[s] = new(0);
            float turn = Way(s) + .5f * Sin(MathF.Floor(time * .4f + s * .37f) * 2.4f + s), high = .15f * Sin(MathF.Floor(time * .4f + s * .37f) * 1.7f); Gaze[s] = Out(turn) + new Vector3(0, high, 0); Stalk[s] = .42f; Lids[s] = time * .23f % 1 + s * .2f is var blink && Abs(blink % 1 - .5f) < .02f ? .1f : .62f;
        }
        return this;
    }
    /// <summary>As Lake found them: everything folded tightly, wings in the furrows, the points of the head clinging to the neck.</summary>
    public ElderPose Asleep()
    {
        Time = 0; Shift = new(0, -.18f, 0); Lean = Quaternion.Identity; Bend = default; Long = 1; Girth = Vector2.One; Depth = 0; Nod = default; Points = -2.5f; Pipes = -.35f; Bells = 0; Head = 1; Stand();
        for (int s = 0; s < Sides; s++) { var way = Out(Way(s)); Arms[s] = new(Shoulder(s) + way * .035f + new Vector3(0, -.17f, 0), way * .10f, .02f, .08f, .95f, 0); Feet[s] = new(way * .26f + new Vector3(0, .42f, 0), way, 0); Wings[s] = new(0); Gaze[s] = way * .3f - Vector3.UnitY; Stalk[s] = .7f; Lids[s] = 0; }
        return this;
    }
}
