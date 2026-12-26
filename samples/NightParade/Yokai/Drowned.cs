using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Coast;

namespace MantisProject.Yokai;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The arms beside the boat at the end of the rope, for the voices of <see cref="Knocks"/>. Nobody ever sees more of them than this. They stand in the water beside it, at first only with the ends of the fingers,
/// and whoever takes long to answer sees more of them, and sees them better. They knock, hold the ladles, pour with bare hands when they got none, and lay themselves on the rail.
/// It only follows what the knocks do and decides nothing.
/// </summary>
internal sealed class Drowned
{
    private static readonly ConditionalWeakTable<ProjectGame, Drowned> Games = [];
    public static Drowned Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public const int Count = 5; internal const float Fore = .36f, Upper = .40f, Knuckles = .092f;

    /// <summary>How much an arm does of each thing, from 0 to 1: it is there at all, it knocks, holds on to the rail, holds a ladle, pours with its hand.</summary>
    private struct Does { public float Up, Raps, Rail, Holds, Cups; public static Does Between(in Does a, in Does b, float t) => new() { Up = float.Lerp(a.Up, b.Up, t), Raps = float.Lerp(a.Raps, b.Raps, t), Rail = float.Lerp(a.Rail, b.Rail, t), Holds = float.Lerp(a.Holds, b.Holds, t), Cups = float.Lerp(a.Cups, b.Cups, t) }; }
    private readonly Does[] _now = new Does[Count], _before = new Does[Count]; private float _dares, _dared;
    // Who lets go when it was a ladle without a bottom, in ticks after the voice has said thank you. The last one is where one looks.
    private static readonly int[] Lets = [70, 10, 235, 40, 110];

    public void Tick(Knocks n)
    {
        _dared = _dares; float dares = n.Now switch { Knocks.Part.Raps => .15f, Knocks.Part.Asks => .15f + .85f * MathF.Min(1, n.Since / 840f), Knocks.Part.Pours => 1, _ => 0 }; _dares += Math.Clamp(dares - _dares, -.01f, .01f);
        for (int i = 0; i < Count; i++)
        {
            ref var d = ref _now[i]; _before[i] = d; bool bare = n.Bare(i), works = n.Now == Knocks.Part.Pours && (n.Works(i, n.Since) || n.Works(i, n.Since + 45));
            bool there = n.Now switch { Knocks.Part.Raps => i == 0, Knocks.Part.Asks => n.Since > i * 170, Knocks.Part.Pours => n.There(i), Knocks.Part.Leaves => n.Since < Lets[i] + 34, _ => false };
            bool rail = n.Now == Knocks.Part.Pours && n.Fight == null && !works && n.Since > (n.With == "open" ? 260 : 120) + i * 130 || n.Now == Knocks.Part.Leaves && n.Since < Lets[i];
            static float To(float x, bool on, float ticks) => Math.Clamp(x + (on ? 1 : -1) / ticks, 0, 1);
            // Nothing of it leaves the water before it is there, and nothing goes under before it has let go.
            d.Up = To(d.Up, there || d.Rail + d.Holds + d.Cups > .3f, there ? 80 : 70); bool ready = d.Up > .7f; d.Raps = To(d.Raps, ready && i == 0 && n.Now == Knocks.Part.Raps && n.Since < 41 * 3 + 20, 34);
            d.Rail = To(d.Rail, ready && rail, 38); d.Holds = To(d.Holds, ready && works && !bare, 30); d.Cups = To(d.Cups, ready && works && bare, 40);
        }
    }
    /// <summary>For the studio, which begins in the middle.</summary>
    public void Settle(Knocks n) { for (int i = 0; i < 400; i++) Tick(n); }

    // ---------------------------------------------------------------- the picture

    private readonly record struct Pose(Vector3 Wrist, Quaternion Turn, float[] Curl);
    private static readonly float[] Hook = [.10f, .10f, .25f, .25f, .82f, .85f, .45f, .95f, .85f, .45f, .98f, .85f, .45f, .90f, .92f, .50f, .35f], Bowl = [.45f, .10f, .25f, .15f, .34f, .36f, .20f, .38f, .38f, .22f, .40f, .38f, .22f, .42f, .36f, .20f, -.10f], Asks = [.15f, .0f, .15f, .15f, .16f, .30f, .22f, .22f, .34f, .26f, .30f, .40f, .30f, .38f, .48f, .32f, .55f];
    private static Vector3 Out(float x, float y, float z = 0) => new(x, y, z);
    // A hand that becomes a bowl turns by nearly half a circle, so it is said which way it goes.
    private static readonly Quaternion Half = Limbs.Facing(new(-.7f, .7f, 0), new(0, 0, 1));
    private static Pose Mixed(in Pose a, in Pose b, float t, Quaternion? over = null) { if (t <= 0) return a; if (t >= 1) return b; t = t * t * (3 - 2 * t); var curl = new float[Curls.Size]; for (int i = 0; i < curl.Length; i++) curl[i] = float.Lerp(a.Curl[i], b.Curl[i], t); return new(Vector3.Lerp(a.Wrist, b.Wrist, t), over is { } mid ? t < .5f ? Quaternion.Slerp(a.Turn, mid, t * 2) : Quaternion.Slerp(mid, b.Turn, t * 2 - 1) : Quaternion.Slerp(a.Turn, b.Turn, t), curl); }

    /// <param name="boat">Where the boat is in this picture.</param>
    public void Draw(Canvas canvas, Knocks n, in Matrix4x4 boat, float sea_)
    {
        if (Vector3.Distance(canvas.Eye, boat.Translation) > 60) return; float time = canvas.Time, since = n.Since + canvas.Blend - 1, dares = float.Lerp(_dared, _dares, canvas.Blend);
        Below(canvas, boat, sea_, time);
        for (int i = 0; i < Count; i++)
        {
            var d = Does.Between(_before[i], _now[i], canvas.Blend); if (d.Up <= 0) continue; var mine = n.On(i, canvas) * boat; var (side, z, _) = n.Seat(i); float size = .95f + .035f * (i * 2 % 5), own = i * 2.4f;
            // Everything below is for a right arm on the side where X points away from the boat. For the other side the picture is mirrored.
            var edge = Boat.Line((z + Boat.Half) / (2 * Boat.Half), 2); var knee = Boat.Line((z + Boat.Half) / (2 * Boat.Half), 1); var under = Vector3.Transform(new(side * 1.1f, 0, z), mine); float sea = (sea_ - under.Y) / MathF.Max(.5f, mine.M22);
            float sways = MathF.Sin(time * .9f + own), lifts = MathF.Sin(time * .63f + own * 1.7f);
            // It stands in the water with its palm to the boat, first only the ends of the fingers. The longer one waits, the higher it comes, and it leans over to the rail.
            var pose = new Pose(Out(edge.X + .66f - .18f * dares + .02f * sways, sea - .165f + .22f * dares + .016f * lifts, z + .03f * MathF.Sin(time * .5f + own)), Limbs.Facing(new(-.25f - .45f * dares, 1, .22f * MathF.Sin(own) + .07f * sways), new(1, .3f, .35f * MathF.Cos(own * 2))), Asks);
            if (d.Raps > 0)
            {
                // Its knuckles are at the wood in the moment in which one hears them.
                float f = MathF.Max(0, since - 1) % 41 / 41, away = since > 41 * 2 + 1 ? .13f * Easing.Smooth((since - 83) / 30) : .13f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(f, .7f)), 1.4f); float hull = float.Lerp(Boat.Line((z + Boat.Half) / (2 * Boat.Half), 0).X, knee.X, Math.Clamp((sea + .20f) / knee.Y, 0, 1));
                pose = Mixed(pose, new(Out(hull + .115f + away, sea + .24f + .25f * away, z), Limbs.Facing(new(-1, -.22f - 1.2f * away, 0), new(.12f, 1, .25f)), Curls.Of("handle")), d.Raps);
            }
            if (d.Rail > 0)
            {
                // Over the rail from outside, wrist below it, and now and then the fingers take a better hold.
                var fingers = Vector3.Normalize(new(-.80f, .60f, .10f * MathF.Sin(own * 3))); float grips = MathF.Pow(MathF.Max(0, MathF.Sin(time * .45f + own)), 12); var curl = (float[])Hook.Clone(); for (int f = 0; f < 4; f++) curl[4 + f * 3] -= .20f * grips * MathF.Max(0, MathF.Sin(time * 5 - f * .8f));
                pose = Mixed(pose, new(Out(edge.X + .008f, edge.Y + .036f, z) - fingers * Knuckles * size, Limbs.Facing(fingers, new(.60f, .80f, 0)), curl), d.Rail);
            }
            if (d.Cups > 0)
            {
                var (up, over, tips) = n.Goes(i, since); float turn = .30f - .45f * over - 1.05f * tips; var fingers = new Vector3(-MathF.Cos(turn), MathF.Sin(turn), 0);
                pose = Mixed(pose, new(Out(float.Lerp(edge.X + .34f, edge.X + .10f, over), float.Lerp(sea - .14f, edge.Y + .15f, up) + .05f * tips, z), Limbs.Facing(fingers, new(-fingers.Y, fingers.X, 0)), Bowl), d.Cups, Half);
            }
            if (d.Holds > 0)
            {
                var mirror = Matrix4x4.CreateScale(side, 1, 1); var stick = n.Held(i, since) * mirror; var along = -Vector3.Normalize(new(stick.M21, stick.M22, stick.M23)); var back = Vector3.Normalize(new(stick.M31, stick.M32, stick.M33)) * side;
                var (at, hand, curl) = Limbs.Around(stick.Translation + along * .07f, along, back, .0125f); pose = Mixed(pose, new(at - Vector3.Transform(Limbs.Palm, hand) * size, hand, curl), d.Holds);
            }
            float near = Easing.Smooth(MathF.Max(MathF.Max(d.Rail, d.Raps), MathF.Max(d.Holds, d.Cups))), sinks = 1 - d.Up; sinks *= sinks * (3 - 2 * sinks); var wrist = pose.Wrist - new Vector3(-.05f, .60f, 0) * sinks;
            Bend(_bones[i] ??= [.. Arm.Bones], wrist, pose.Turn, new(edge.X + float.Lerp(.85f, .50f, near), sea - .95f + .50f * near + .25f * Easing.Smooth(d.Raps) - .3f * sinks, z - .10f), pose.Curl, size, 1.6f * d.Raps); var skin = _poses[i] ??= Arm.CreatePose(SkinningMode.Gpu); skin.SetLocal(_bones[i]!);
            skin.AddTo(canvas.Scene, Matrix4x4.CreateScale(side, 1, 1) * mine, new(i, Math.Clamp((wrist.Y - sea) / .25f, 0, 1), 0, 0));
        }
    }

    // There are more than those that have come to the rail. They stand around the boat with their palms up, an arm's length under the water, and the light of the lantern just reaches them.
    private const int Others = 14, Shapes = 4; private readonly Bone[]?[] _others = new Bone[]?[Shapes]; private readonly SkinPose?[] _stand = new SkinPose?[Shapes];
    private void Below(Canvas canvas, in Matrix4x4 boat, float sea, float time)
    {
        float up = 0; for (int i = 0; i < Count; i++) up += Does.Between(_before[i], _now[i], canvas.Blend).Up; up = Easing.Smooth((up - 1.5f) / 2.5f); if (up <= 0) return; var at = new Vector3(boat.Translation.X, sea, boat.Translation.Z);
        for (int k = 0; k < Shapes; k++)
        {
            float own = k * 1.9f + 6, sways = MathF.Sin(time * .7f + own), lifts = MathF.Sin(time * .5f + own * 1.7f); var bones = _others[k] ??= [.. Arm.Bones];
            Bend(bones, new(.05f * sways, .03f * lifts, .04f * MathF.Sin(time * .43f + own)), Limbs.Facing(new(-.45f + .12f * sways, 1, .30f * MathF.Sin(own)), new(1, .4f, .5f * MathF.Cos(own * 2))), new(.28f, -.78f, -.05f), Asks, 1); (_stand[k] ??= Arm.CreatePose(SkinningMode.Gpu)).SetLocal(bones);
        }
        for (int i = 0; i < Others; i++)
        {
            // Half of them on each side, in two loose rows.
            int side = i % 2 * 2 - 1; float own = i * 2.399f, row = i / 2 % 2, along = -2.3f + 4.6f * ((i / 2 + .5f + .5f * MathF.Sin(own * 3)) / (Others / 2)), out_ = 1.25f + .75f * row + .22f * MathF.Sin(own), deep = .10f + .16f * row + .10f * (.5f + .5f * MathF.Sin(own * 1.7f)) + 1.5f * (1 - up);
            var foot = Vector3.Transform(new Vector3(side * out_, 0, along), boat) with { Y = sea - deep }; var to = at - foot; float turn = MathF.Atan2(to.Z, -to.X) + .7f * MathF.Sin(own * 2.3f);
            _stand[i % Shapes]!.AddTo(canvas.Scene, Matrix4x4.CreateScale(1.05f, 1.05f, side * 1.05f) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot), new(i + 20, 0, 0, 0));
        }
        foreach (int side in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(side * 1.7f, 0, .2f), boat) with { Y = sea + .55f }, new Vector3(.62f, .80f, .55f) * .085f * up, 4.2f, false) with { Falloff = 1.2f, Specular = 0 });
    }

    private readonly Bone[]?[] _bones = new Bone[]?[Count]; private readonly SkinPose?[] _poses = new SkinPose?[Count];
    // Two bones from below the water to the wrist, and then the fingers. What is too far away draws the shoulder after it, and nobody sees that.
    internal static void Bend(Bone[] bones, Vector3 wrist, Quaternion turn, Vector3 shoulder, float[] curl, float size, float lifted = 0)
    {
        float fore = Fore * size, upper = Upper * size; var way = wrist - shoulder; float far = way.Length(); if (far > fore + upper - .02f) { shoulder += way * ((far - fore - upper + .02f) / far); way = wrist - shoulder; far = way.Length(); } if (far < .12f) { shoulder -= new Vector3(0, .12f - far, 0); way = wrist - shoulder; far = way.Length(); }
        way /= far; var hand = Vector3.Transform(-Vector3.UnitZ, turn); var pole = new Vector3(1, -.35f + lifted, -.25f) - hand * .35f; pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way)); float a = (upper * upper - fore * fore + far * far) / (2 * far), h = MathF.Sqrt(MathF.Max(0, upper * upper - a * a)); var elbow = shoulder + way * a + pole * h;
        var u = Vector3.Normalize(elbow - shoulder); var f = Vector3.Normalize(wrist - elbow); var first = Limbs.Facing(u, -pole + u * .01f); var c = Vector3.Cross(u, f); var second = c.LengthSquared() < 1e-6f ? first : Quaternion.Normalize(Quaternion.Normalize(new(c, 1 + Vector3.Dot(u, f))) * first);
        // The forearm shares the turn of the hand, more and more toward the wrist.
        var rest = Quaternion.Conjugate(second) * turn; float roll = 2 * MathF.Atan2(rest.Z, rest.W); if (roll > MathF.PI) roll -= MathF.Tau; if (roll < -MathF.PI) roll += MathF.Tau; second *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .30f); var twist = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * .45f);
        bones[0] = bones[0] with { Translation = shoulder, Rotation = first, Scale = new(size) }; bones[1] = bones[1] with { Rotation = Quaternion.Conjugate(first) * second }; bones[2] = bones[2] with { Rotation = twist }; bones[3] = bones[3] with { Rotation = Quaternion.Conjugate(second * twist) * turn }; Curls.Fill(bones, curl);
    }

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static SkinnedModel? _arm;
    public static SkinnedModel Arm => _arm ??= Build("yokai_drowned", new PbrMaterial(Vector4.One, 0, .3f) { Scatter = new(.01f, .013f, .012f), ScatterDepth = .002f, Translucency = new(.005f) });
    /// <summary>The same arm with another skin.</summary>
    internal static SkinnedModel Build(string skin, PbrMaterial body)
    {
        var source = Files.Rig("yokai_drowned_arm"); Bone[] rest = [.. source.Bones]; var look = Files.Surface(skin).CreateMaterial(body, new MaterialState { Blend = MaterialBlend.Opaque });
        return new([.. source.Parts.Select(part => { var joints = part.Palette.ToArray(); Matrix4x4[] inverse = [.. joints.Select(j => { var at = Vector3.Zero; for (int b = j; b >= 0; b = rest[b].Parent) at += rest[b].Translation; return Matrix4x4.CreateTranslation(-at); })]; return new SkinPart(part.Name, new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = look }, joints, inverse, [.. part.Influences]); })], rest, []);
    }

    public static void Shows()
    {
        // One arm above a table, stretched out, to look at its skin.
        var pose = new Lazy<SkinPose>(() => Arm.CreatePose(SkinningMode.Gpu)); Show.Add("drowned", c =>
        {
            Bone[] bones = [.. Arm.Bones]; Bend(bones, new(0, 1.20f, 0), Limbs.Facing(new(-.75f, .65f, 0), new(.6f, .75f, .3f)), new(.45f, .55f, 0), Asks, 1); pose.Value.SetLocal(bones); pose.Value.AddTo(c.Scene, Matrix4x4.Identity, new(1, 1, 0, 0));
        });
    }
}
