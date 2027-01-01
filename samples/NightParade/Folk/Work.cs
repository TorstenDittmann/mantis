using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

using Bone = Mantis.Rendering.Bone;

/// <summary>What hands do besides lying in the lap. Mends, Carves and Forges are done sitting, Drums, Beats and Poles standing, Claps and Blows both ways. Sews is done sitting, with a very small garment. Sweeps has a broom, and Leans both hands on a staff. Wets throws water upwards from a bucket, once for each whole number. Broom is a slow stroke with a long broom. Heels, on the heels with a straight back, and Beads, sitting or standing, are for monks. Straps holds the bands of what is on the back, and Shoulders with the right hand a pole that lies on the shoulder: both walk. Edge sits on the edge of a veranda, with Feet on the edge of the boards, and does not take Sits. Hush lays a finger on the lips. Poles is somebody at the stern of a boat, who looks ahead: at each whole number the pole goes down to the ground of the lake.</summary>
internal enum Work { None, Mends, Carves, Drums, Beats, Claps, Blows, Poles, Sews, Sweeps, Leans, Rakes, Stirs, Clappers, Forges, Whisks, Sips, Pastes, Wets, Broom, Heels, Edge, Beads, Hush, Straps, Shoulders, Eats }

internal sealed partial class Likeness
{
    public Work Does { get; set; }
    /// <summary>Where the work is, in turns: at every whole number something is hit, a stroke of the knife ends, or the needle goes through.</summary>
    public float Beat { get; set; }
    private float _left, _right;
    /// <summary>Where the body is, and its mouth.</summary>
    public Matrix4x4 Place { get; private set; } = Matrix4x4.Identity; public Vector3 Mouth { get; private set; }
    /// <summary>What the left and the right hand hold, since the body was last drawn: in the middle of the palm, with +Z to where the thumb is and +Y out of the back of the hand. In Tall times a metre.</summary>
    public (Matrix4x4 Left, Matrix4x4 Right) Tools { get; private set; }

    /// <summary>How each hand lay when the body was made: where the fingers point and where the palm looks. See Art/folk/Dress.cs.</summary>
    internal static (Vector3 Fingers, Vector3 Palm, Vector3 Off) Lay(bool sits, bool left) => (sits, left) switch
    {
        (true, true) => (new(-.84f, -.10f, .53f), -new Vector3(.06f, 1, .12f), new(0, -.006f, -.004f)), (true, false) => (new(.86f, -.13f, .50f), -new Vector3(.10f, 1, .14f), new(0, .012f, .004f)),
        (false, true) => (new(-.88f, -.04f, .46f), -new Vector3(.10f, -1, .10f), default), _ => (new(.93f, -.10f, .34f), -new Vector3(-.12f, -1, .14f), new(0, -.026f, .010f))
    };

    /// <summary>The arms, for whatever is being done. Everything is written for somebody who stands, a metre and a half tall.</summary>
    private void Toil(SkinnedModel model, Bone[] bones, bool sits)
    {
        var rest = Worlds([.. model.Bones]); var low = new Vector3(0, sits ? -.585f : 0, 0); (_left, _right) = (0, 0); float turn = Beat - Floor(Beat);
        // Whoever turns the whole back at the work still puts the hands where the thing is: every place is taken back into the chest as it was made.
        var back = Matrix4x4.Identity; if (Does == Work.Poles && !sits)
        {
            // The weight goes onto the pole, and out of the back foot as it is drawn up.
            float lean = Stroke.Lean(turn); int spine = model.FindBone("spine"), chest = model.FindBone("chest"), hips = model.FindBone("hips"); bones[spine] = bones[spine] with { Rotation = bones[spine].Rotation * Quaternion.CreateFromYawPitchRoll(-.10f - .12f * lean, .02f + .34f * lean, 0) }; bones[chest] = bones[chest] with { Rotation = bones[chest].Rotation * Quaternion.CreateFromYawPitchRoll(-.16f - .16f * lean, .02f + .22f * lean, -.04f) };
            bones[hips] = bones[hips] with { Translation = bones[hips].Translation + new Vector3(-.012f, -.014f - .012f * lean, -.015f + .045f * lean) }; foreach (var (side, step) in new[] { (".L", -.15f), (".R", .13f) }) { int thigh = model.FindBone("thigh" + side), knee = model.FindBone("knee" + side), foot = model.FindBone("foot" + side); float bent = side == ".L" ? .16f + .12f * lean : .12f; bones[thigh] = bones[thigh] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, step - .05f * lean - bent * .4f) }; bones[knee] = bones[knee] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, bent) }; bones[foot] = bones[foot] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Sandals.Flat - step + .05f * lean - bent * .6f) }; }
            Turn += new Vector3(.26f + .24f * lean, .10f + .34f * lean, 0); Matrix4x4.Invert(rest[chest], out var undo); Matrix4x4.Invert(undo * Worlds(bones)[chest], out back);
        }
        if (Does is Work.Sweeps or Work.Broom or Work.Wets or Work.Leans or Work.Rakes or Work.Stirs && !sits)
        {
            int spine = model.FindBone("spine"), chest = model.FindBone("chest"); if (Does is Work.Sweeps or Work.Broom) { var way = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .13f * Strokes.Side(turn)); bones[spine] = bones[spine] with { Rotation = way * bones[spine].Rotation }; bones[chest] = bones[chest] with { Rotation = way * bones[chest].Rotation }; }
            if (Does == Work.Rakes) { var over = Quaternion.CreateFromAxisAngle(Vector3.UnitX, .13f - .19f * Strokes.Drawn(turn)); bones[spine] = bones[spine] with { Rotation = bones[spine].Rotation * over }; bones[chest] = bones[chest] with { Rotation = bones[chest].Rotation * over }; }
            Matrix4x4.Invert(rest[chest], out var undo); Matrix4x4.Invert(undo * Worlds(bones)[chest], out back);
        }
        if (Swings.At(Does, Beat, turn, sits) is { } w)
        {
            // The feet stay where they are, and the weight goes from one to the other.
            if (!sits) { var s = new Stance(model, bones, _fists); Vector3 left = s.At("foot.L"), right = s.At("foot.R"); s.Hips(new(w.Side, -w.Sinks, -w.Sinks * .5f)).Leg(true, left, new(.12f, 0, 1), new(.16f, 0, 1)).Leg(false, right, new(-.12f, 0, 1), new(-.16f, 0, 1)); }
            int spine = model.FindBone("spine"), chest = model.FindBone("chest"); bones[spine] = bones[spine] with { Rotation = bones[spine].Rotation * Quaternion.CreateFromYawPitchRoll(w.Turn * .4f, w.Bow * .5f, w.Leans * .5f) }; bones[chest] = bones[chest] with { Rotation = bones[chest].Rotation * Quaternion.CreateFromYawPitchRoll(w.Turn * .6f, w.Bow * .5f, w.Leans * .5f) };
            Turn += new Vector3(w.Looks.X, w.Looks.Y, 0); Matrix4x4.Invert(rest[chest], out var undo); Matrix4x4.Invert(undo * Worlds(bones)[chest], out back);
        }
        // Up slowly, a moment of rest, and down much faster than up.
        static float Raised(float t) => Smooth(0, .42f, t) * (1 - Pow(Math.Clamp((t - .74f) / .26f, 0, 1), 2)); static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        void Reach(bool left, Vector3 wrist, Vector3 fingers, Vector3 palm, float out_ = .5f)
        {
            string side = left ? ".L" : ".R"; float s = left ? 1 : -1; int arm = model.FindBone("arm" + side), elbow = model.FindBone("elbow" + side), hand = model.FindBone("hand" + side); Vector3 a = rest[arm].Translation, b = rest[elbow].Translation, c = rest[hand].Translation; float upper = Vector3.Distance(a, b), fore = Vector3.Distance(b, c);
            wrist = Vector3.Transform(wrist, back); fingers = Vector3.TransformNormal(fingers, back); palm = Vector3.TransformNormal(palm, back); var way = wrist + low + new Vector3(0, left ? Sunk_.Left : Sunk_.Right, 0) - a; float far = Math.Clamp(way.Length(), .05f, (upper + fore) * .995f); way = Vector3.Normalize(way); float cos = Math.Clamp((upper * upper + far * far - fore * fore) / (2 * upper * far), -1, 1); var pole = new Vector3(s * out_, -1, -.35f); pole = Vector3.Normalize(pole - way * Vector3.Dot(pole, way));
            var bend = a + (way * cos + pole * Sqrt(1 - cos * cos)) * upper; var first = Between(b - a, bend - a); var second = Between(c - b, a + way * far - bend); var (lay, look, _) = Lay(sits, left); var turned = Turned(Vector3.Normalize(fingers), palm) * Quaternion.Inverse(Turned(Vector3.Normalize(lay), look));
            bones[arm] = bones[arm] with { Rotation = first }; bones[elbow] = bones[elbow] with { Rotation = Quaternion.Inverse(first) * second }; bones[hand] = bones[hand] with { Rotation = Quaternion.Inverse(second) * turned };
        }
        // A closed hand round something: where its middle is, where it points on the side of the thumb, and about where the fingers go.
        void Hold(bool left, Vector3 at, Vector3 tip, Vector3 fingers, float closed = 1, float out_ = .5f)
        {
            tip = Vector3.Normalize(tip); fingers = Vector3.Normalize(fingers - tip * Vector3.Dot(fingers, tip)); var palm = left ? Vector3.Cross(fingers, tip) : Vector3.Cross(tip, fingers); if (left) _left = closed; else _right = closed; Reach(left, at - palm * .0195f - fingers * .0675f, fingers, palm, out_);
        }
        switch (Does)
        {
            case Work.Pastes:
            {
                // One hand holds the lantern by its end, the other strokes paste along a rib, there and back.
                float along = Sin(turn * Tau * 2) * (1 - Smooth(.70f, .80f, turn) * (1 - Smooth(.90f, 1, turn))); Hold(true, new Vector3(.122f, .960f, .285f), new(.05f, .97f, .1f), new(-.12f, -.15f, .97f), .95f, .55f);
                Hold(false, new Vector3(-.075f + .030f * along, 1.075f, .270f), new(.62f, -.72f, .20f), new(.35f, .10f, .93f), .95f); break;
            }
            case Work.Mends or Work.Sews:
            {
                // Through the mesh, drawn out to the side until the thread is tight, and back underneath.
                float pull = Smooth(.10f, .50f, turn) * (1 - Smooth(.66f, .96f, turn)), under = Sin(Smooth(.62f, 1, turn) * PI); Hold(true, new Vector3(.085f, .955f + .006f * Sin(turn * Tau), .270f), new(.10f, .95f, .15f), new(-.80f, -.05f, .60f), .95f);
                Hold(false, Vector3.Lerp(new(-.055f, .955f, .285f), new(-.235f, 1.085f, .235f), pull) - new Vector3(0, .035f, -.01f) * under, Vector3.Lerp(new(.90f, .10f, .25f), new(.70f, .55f, .30f), pull), new(.20f, -.45f, .80f)); break;
            }
            case Work.Carves:
            {
                // Four strokes away from the body, and then the ladle is turned and looked at.
                float five = (Beat % 5 + 5) % 5, look = Smooth(4, 4.35f, five) * (1 - Smooth(4.65f, 5, five)), cut = (1 - Smooth(.55f, 1, turn)) * (1 - look), roll = .8f * look; var tip = new Vector3(-.40f, .38f + .25f * look, .80f); Hold(true, new Vector3(.095f, .925f + .05f * look, .245f), tip, new(-.85f, -.35f + roll, -.10f));
                Hold(false, Vector3.Lerp(new(-.135f, 1.010f, .330f), new(-.085f, .960f, .240f), cut) + new Vector3(-.06f, -.03f, -.02f) * look, new(.92f, .10f, .22f), new(-.05f, -.45f, .85f)); break;
            }
            case Work.Forges:
            {
                // The left hand holds the tongs still on the anvil. The right one lets the hammer fall, and the anvil throws it back.
                float up = Raised(turn), after = Exp(-turn * 11) * Sin(turn * 30) * .010f; Hold(true, new Vector3(.165f, 1.045f + after, .205f), new(-.36f, -.03f, .93f), new(.50f, -.65f, .40f), 1, .7f);
                Hold(false, Vector3.Lerp(new(-.135f, 1.080f, .215f), new(-.225f, 1.345f, .130f), up), Vector3.Lerp(new(.30f, -.09f, .95f), new(.12f, .88f, .36f), up), Vector3.Lerp(new(-.52f, -.65f, .42f), new(-.35f, -.20f, .90f), up), 1, .7f); break;
            }
            case Work.Drums:
                foreach (bool left in (bool[])[true, false]) { float s = left ? 1 : -1, t = (Beat + (left ? 1 : 0)) / 2; float up = Raised(t - Floor(t)); Hold(left, Vector3.Lerp(new(s * .215f, .905f, .290f), new(s * .235f, 1.075f, .235f), up), Vector3.Lerp(new(-s * .50f, -.36f, .80f), new(-s * .15f, .95f, .10f), up), Vector3.Lerp(new(s * .50f, -.40f, .72f), new(s * .05f, -.10f, .97f), up), 1, .75f); } break;
            case Work.Beats:
            {
                float up = Raised(turn), after = Exp(-turn * 9) * Sin(turn * 34) * .012f; Hold(true, new Vector3(.150f + after, 1.075f, .285f), new(0, .95f, .25f), new(-.25f, -.25f, .93f), 1, .7f);
                Hold(false, Vector3.Lerp(new(-.165f, .885f, .235f), new(-.225f, 1.025f, .225f), up), Vector3.Lerp(new(.90f, .08f, .30f), new(.40f, .88f, .20f), up), new(-.08f, -.30f, .94f), 1, .7f); break;
            }
            case Work.Poles:
            {
                // Both hands go round the pole, the left one above. While it falls through them they hold it loosely.
                var (foot, up, grip) = Stroke.At(turn); float loose = Stroke.Loose(turn); Hold(true, grip + up * .17f, up, new(-.35f, 0, .94f), 1 - .35f * loose, .8f); Hold(false, grip - up * .15f, up, new(.30f, 0, .95f), 1 - .35f * loose, .7f); break;
            }
            case Work.Sweeps or Work.Broom: { var (_, up, grip) = Strokes.At(turn); Hold(true, grip + up * .16f, up, new(-.35f, 0, .94f), 1, .8f); Hold(false, grip - up * .16f, up, new(.30f, 0, .95f), 1, .75f); break; }
            case Work.Wets:
            {
                // The bucket hangs from the left hand. The right one dips, and throws from the elbow.
                var (grip, tip) = Strokes.Ladle(turn); Hold(true, Strokes.Pail, new(-.25f, .10f, .96f), new(-.10f, -.98f, .10f), 1, .4f); Hold(false, grip, tip, Vector3.Lerp(new(.55f, -.25f, .80f), new(.30f, .55f, .75f), Strokes.Thrown(turn)), 1, .7f); break;
            }
            case Work.Edge: foreach (bool left in (bool[])[true, false]) { float s = left ? 1 : -1; if (left) _left = .18f; else _right = .18f; Reach(left, new(s * .115f, .872f, .215f), new(-s * .30f, -.08f, .95f), new(0, -1, -.05f), .6f); } break;
            case Work.Beads:
            {
                // The left hand carries the string, and with every turn the thumb of the right one draws a bead towards it.
                float pull = Smooth(.15f, .55f, turn) * (1 - Smooth(.70f, 1, turn)); Hold(true, new(.075f, 1.045f, .245f), new(-.55f, .55f, .62f), new(-.55f, -.10f, .80f), .85f, .5f); Hold(false, new Vector3(-.045f, 1.030f, .255f) + new Vector3(-.026f, -.016f, .004f) * pull, new(.55f, .55f, .62f), new(.55f, -.10f, .80f), .85f, .5f); break;
            }
            case Work.Hush: _right = .10f; Reach(false, new(.012f, 1.216f, .160f), new(.05f, .97f, -.10f), new(1, 0, -.10f), .35f); break;
            case Work.Straps: foreach (bool left in (bool[])[true, false]) { float s = left ? 1 : -1; Hold(left, new(s * .108f, 1.135f, .158f), new(s * .10f, .98f, .02f), new(-s * .55f, -.05f, -.80f), .95f, .55f); } break;
            case Work.Shoulders: Hold(false, new(-.128f, 1.215f, .235f), new(.03f, -.20f, .97f), new(.80f, .55f, .10f), 1, .55f); break;
            // One hand on the other, at the end of a staff that carries more than it did.
            case Work.Rakes: { var (_, up, grip) = Strokes.Rake(turn); Hold(true, grip - up * .17f, up, new(-.35f, 0, .94f), 1, .8f); Hold(false, grip + up * .17f, up, new(.30f, 0, .95f), 1, .75f); break; }
            case Work.Stirs: { var (_, up, grip) = Strokes.Stir(turn); Hold(true, grip + up * .13f, up, new(-.35f, 0, .94f), 1, .8f); Hold(false, grip - up * .13f, up, new(.30f, 0, .95f), 1, .75f); break; }
            case Work.Leans: { var (_, up, grip) = Strokes.Staff; Hold(true, grip + up * .048f, up, new(-.35f, 0, .94f), 1, .75f); Hold(false, grip - up * .048f, up, new(.30f, 0, .95f), 1, .75f); break; }
            // Tea: the left hand keeps the cup, the right one beats what is in it. And both hands round a cup, from the lap at 0 to the mouth at 1.
            case Work.Whisks: { float beat = Sin(Beat * Tau); Hold(true, Works.Bowl_ + new Vector3(.066f, .036f, -.004f), new(.10f, .95f, .05f), new(-.45f, 0, .89f), .45f, .6f); Hold(false, Works.Bowl_ + new Vector3(.004f + .013f * beat, .100f, -.006f), new(.10f * beat, 1, .10f), new(.40f, -.05f, .90f), .95f, .7f); break; }
            case Work.Eats:
            {
                // The bowl comes up to the mouth, the sticks go the last bit of the way, and then somebody chews and looks into the street.
                float lifts = Smooth(.10f, .24f, turn) * (1 - Smooth(.50f, .64f, turn)), bite = Smooth(.24f, .32f, turn) * (1 - Smooth(.42f, .50f, turn)), picks = Sin(Smooth(0, .14f, turn) * PI * 2) * .012f; var bowl = Vector3.Lerp(new(.060f, .975f, .270f), new(.035f, 1.150f, .225f), lifts);
                Hold(true, bowl + new Vector3(.052f, -.004f, 0), new(-.05f, .97f, .05f), new(-.62f, -.05f, .78f), .45f, .75f); var tip = Vector3.Lerp(bowl + new Vector3(-.005f, .035f + picks, .005f), new(.004f, 1.276f, .152f), bite); var from = Vector3.Normalize(Vector3.Lerp(new(-.62f, .62f, .30f), new(-.70f, .12f, .70f), MathF.Max(bite, lifts * .5f)));
                Hold(false, tip + from * .165f, -from, new(.55f, -.45f, .55f), .9f, .7f); break;
            }
            case Work.Sips: { float up = Math.Clamp(Beat, 0, 1); up = up * up * (3 - 2 * up); var mid = Vector3.Lerp(new(0, .925f, .285f), new(0, 1.262f, .205f), up); foreach (bool left in (bool[])[true, false]) { float s = left ? 1 : -1; Hold(left, mid + new Vector3(s * .062f, 0, 0), new(0, .97f, .10f - .5f * up), new(-s * .42f, .05f + .3f * up, .90f), .45f, .75f); } break; }
            case Work.Claps: case Work.Clappers: foreach (bool left in (bool[])[true, false]) { float s = left ? 1 : -1, open = Raised(turn); Reach(left, new(s * (.030f + .115f * open), 1.010f, .235f), new(-s * (.10f - .25f * open), .62f, .75f), new(-s, .10f * s, .15f), .8f); } break;
            // The right palm lies against the side of the shell, the left one carries it from below.
            case Work.Blows: (_left, _right) = (.45f, .40f); Reach(false, new(-.022f, 1.262f, .150f), new(.35f, .32f, .85f), new(.85f, .30f, -.25f), .9f); Reach(true, new(.118f, 1.207f, .195f), new(-.55f, .12f, .80f), new(-.25f, .95f, .10f), .9f); break;
        }
    }

    private void Grasped(SkinnedModel model, Matrix4x4[] now, bool sits, in Matrix4x4 place)
    {
        var rest = Worlds([.. model.Bones]); Matrix4x4 Tool(bool left, in Matrix4x4 place)
        {
            int hand = model.FindBone("hand" + (left ? ".L" : ".R")); var (f, p, off) = Lay(sits, left); f = Vector3.Normalize(f); p = Vector3.Normalize(p - f * Vector3.Dot(p, f)); var tip = left ? Vector3.Cross(p, f) : Vector3.Cross(f, p); var x = Vector3.Cross(-p, tip); var at = rest[hand].Translation + off + p * .0195f + f * .0675f;
            Matrix4x4.Invert(rest[hand], out var undo); return new Matrix4x4(x.X, x.Y, x.Z, 0, -p.X, -p.Y, -p.Z, 0, tip.X, tip.Y, tip.Z, 0, at.X, at.Y, at.Z, 1) * undo * now[hand] * place;
        }
        Tools = (Tool(true, place), Tool(false, place)); Place = place; int head = model.FindBone("head"); Matrix4x4.Invert(rest[head], out var home); Mouth = Vector3.Transform(new Vector3(0, 1.328f, .112f) + (sits ? new Vector3(0, rest[head].Translation.Y, rest[head].Translation.Z) - new Vector3(0, 1.31f, -.01f) : default), home * now[head] * place);
    }
}

/// <summary>What the back, the weight and the head do at a work. The hands stay where the thing is, whatever is said here.</summary>
internal static class Swings
{
    /// <param name="Turn">To the left.</param> <param name="Bow">Forward.</param> <param name="Leans">Over to one side.</param> <param name="Side">Where the weight is, in metres.</param> <param name="Sinks">How far the knees give way.</param> <param name="Looks">Where the head goes on top of that: to the left, and down.</param>
    internal readonly record struct Swing(float Turn, float Bow, float Leans = 0, float Side = 0, float Sinks = 0, Vector2 Looks = default);
    private static float Ease(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Raised(float t) => Ease(0, .42f, t) * (1 - Pow(Math.Clamp((t - .74f) / .26f, 0, 1), 2));
    /// <summary>Now and then somebody has had enough of it for a moment: the back goes straight, and the eyes leave the work.</summary>
    private static float Enough(float beat, float every, float lasts) { float at = (beat % every + every) % every - (every - lasts); return at < 0 ? 0 : Ease(0, .28f, at / lasts) * (1 - Ease(.70f, 1, at / lasts)); }

    public static Swing? At(Work does, float beat, float turn, bool sits)
    {
        float up = Raised(turn), hit = Exp(-turn * 7) * Ease(0, .05f, turn);
        switch (does)
        {
            // The hammer pulls the shoulder back on the way up, and the whole back goes down with it.
            case Work.Forges: { float tired = Enough(beat, 13, 2); return new(-.24f * up, .17f - .23f * up + .05f * hit - .06f * tired, -.05f * up, Looks: new(.16f * up, .05f - .10f * tired)); }
            case Work.Beats: { float tired = Enough(beat, 11, 2); return new(-.22f * up, .13f - .20f * up + .04f * hit - .05f * tired, -.05f * up, .030f - .055f * up, .030f - .022f * up, new(.15f * up, .04f - .12f * tired)); }
            // One shoulder after the other, and the knees with every beat.
            case Work.Drums: { float t = beat / 2, left = Raised(t + .5f - Floor(t + .5f)), right = Raised(t - Floor(t)); return new(.17f * (left - right), .10f - .05f * (left + right) + .05f * hit, .05f * (left - right), .022f * (right - left), .030f + .022f * hit, new(-.10f * (left - right), .05f * hit)); }
            case Work.Mends or Work.Sews:
            {
                // The head goes with the thread as far as the hand draws it, and comes back to the next mesh.
                float pull = Ease(.10f, .50f, turn) * (1 - Ease(.66f, .96f, turn)), tired = Enough(beat, 9, 2.2f), small = does == Work.Sews ? .6f : 1; return new(-.13f * pull * small, .13f - .07f * pull - .17f * tired, -.04f * pull * small, Looks: new(-.16f * pull * small, .10f - .05f * pull - .26f * tired));
            }
            case Work.Carves:
            {
                // Into every stroke with the shoulders. The finished piece is held away and looked at with the head on one side.
                float five = (beat % 5 + 5) % 5, look = Ease(4, 4.35f, five) * (1 - Ease(4.65f, 5, five)), cut = (1 - Ease(.55f, 1, turn)) * (1 - look); return new(-.05f + .11f * cut, .10f + .08f * cut - .20f * look, .07f * look, Looks: new(.10f * look, .06f - .02f * look));
            }
            case Work.Pastes: { float along = Sin(turn * Tau * 2); return new(.03f * along, .09f - .07f * Enough(beat, 7, 1.5f), Looks: new(.06f * along, .04f)); }
            case Work.Claps or Work.Clappers: { float side = Sin(beat * PI); return new(.07f * side, .03f + .04f * hit, .035f * side, .020f * side, .010f + .010f * hit); }
            // With the paddle, not behind it.
            case Work.Stirs when !sits: { float a = turn * Tau, tired = Enough(beat, 12, 2.5f); return new(.12f * Sin(a), .10f + .08f * Cos(a) - .10f * tired, .03f * Sin(a), -.030f * Sin(a), .028f, new(-.05f * Sin(a), .06f - .24f * tired)); }
            case Work.Rakes: { float near = Strokes.Drawn(turn); return new(-.05f * near, 0, 0, -.026f + .045f * near, .045f - .030f * near); }
            case Work.Sweeps or Work.Broom: { float side = Strokes.Side(turn), tired = Enough(beat, 14, 3); return new(0, .05f - .10f * tired, 0, .024f * side, .014f, new(.10f * side, .06f - .24f * tired)); }
            // The knees give way for the dip, and the throw comes out of them.
            case Work.Wets: { float dip = Exp(-Pow((turn - .14f) / .12f, 2)), thrown = Strokes.Thrown(turn); return new(.10f * dip - .12f * thrown, .12f * dip - .10f * thrown, 0, .020f * dip - .020f * thrown, .035f * dip, new(0, .10f * dip - .14f * thrown)); }
            default: return null;
        }
    }
}

/// <summary>One stroke with a broom, from the right to the left and back through the air, and a staff that somebody leans on.</summary>
internal static class Strokes
{
    private static float Ease(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Where the broom is: -1 on the right, 1 on the left.</summary>
    public static float Side(float turn) => 2 * Ease(.02f, .46f, turn) * (1 - Ease(.56f, .98f, turn)) - 1;
    public static (Vector3 Foot, Vector3 Up, Vector3 Grip) At(float turn)
    {
        float s = Side(turn), air = turn > .56f ? Sin(Ease(.56f, .98f, turn) * PI) : 0; var foot = new Vector3(-.12f + .34f * s, .055f * air, .56f - .07f * s * s + .04f * air); var grip = new Vector3(-.035f + .055f * s, .945f + .02f * air, .285f); return (foot, Vector3.Normalize(grip - foot), grip);
    }
    /// <summary>Where the left hand has the handle of a bucket.</summary>
    public static readonly Vector3 Pail = new(.215f, .800f, .175f);
    /// <summary>How far the arm with the ladle has gone up.</summary>
    public static float Thrown(float turn) => Ease(.42f, .58f, turn) * (1 - Ease(.74f, .98f, turn));
    /// <summary>When the water leaves the ladle, in a turn.</summary>
    public const float Leaves = .54f;
    /// <summary>A ladle with a long handle: it goes down into the bucket, comes up full and level, and throws at .54. Where the hand is, and where the cup is from there.</summary>
    public static (Vector3 Grip, Vector3 Tip) Ladle(float turn)
    {
        (float T, Vector3 Grip, Vector3 Tip)[] keys = [(0, new(.030f, .985f, .300f), new(.40f, -.88f, -.26f)), (.14f, new(.035f, .930f, .295f), new(.42f, -.87f, -.26f)), (.30f, new(-.020f, 1.070f, .305f), new(.30f, -.50f, .55f)), (.44f, new(-.120f, .990f, .300f), new(-.25f, -.22f, .94f)), (.58f, new(-.165f, 1.180f, .345f), new(-.18f, .78f, .60f)), (.74f, new(-.160f, 1.150f, .335f), new(-.15f, .60f, .75f)), (1, new(.030f, .985f, .300f), new(.40f, -.88f, -.26f))];
        int k = 0; while (k < keys.Length - 2 && turn > keys[k + 1].T) k++; float t = Ease(keys[k].T, keys[k + 1].T, turn); return (Vector3.Lerp(keys[k].Grip, keys[k + 1].Grip, t), Vector3.Normalize(Vector3.Lerp(keys[k].Tip, keys[k + 1].Tip, t)));
    }
    /// <summary>How near a rake has been drawn, from 0 to 1.</summary>
    public static float Drawn(float turn) => Ease(.04f, .62f, turn) * (1 - Ease(.66f, .98f, turn));
    /// <summary>A rake is set down far ahead, drawn toward the feet until .62, and goes out again through the air.</summary>
    public static (Vector3 Foot, Vector3 Up, Vector3 Grip) Rake(float turn)
    {
        // The rake keeps its length, so the hands go up and back while the head comes nearer. What is missing to a long stroke comes out of the back.
        float near = Drawn(turn), air = turn > .64f ? Sin(Ease(.64f, .98f, turn) * PI) : 0; var grip = new Vector3(.01f, .83f + .15f * near + .03f * air, .43f - .215f * near); float y = .07f * air, far = Sqrt(1.32f * 1.32f - (grip.Y - y) * (grip.Y - y)); var foot = new Vector3(-.02f, y, grip.Z + far); return (foot, Vector3.Normalize(grip - foot), grip);
    }
    /// <summary>A paddle goes round in a pan as high as the knees, once in each turn.</summary>
    public static (Vector3 Foot, Vector3 Up, Vector3 Grip) Stir(float turn)
    {
        float a = turn * Tau; var foot = new Vector3(-.21f * Sin(a), .385f, .80f + .15f * Cos(a)); var grip = new Vector3(.02f - .055f * Sin(a), .985f, .315f + .035f * Cos(a)); return (foot, Vector3.Normalize(grip - foot), grip);
    }
    public static (Vector3 Foot, Vector3 Up, Vector3 Grip) Staff { get { var foot = new Vector3(.03f, 0, .47f); var grip = new Vector3(.010f, .905f, .315f); return (foot, Vector3.Normalize(grip - foot), grip); } }
}

/// <summary>One stroke with the pole of a boat, in the measure of a body of a metre and a half that stands in the boat and looks ahead.</summary>
internal static class Stroke
{
    /// <summary>How long the pole is, and how far below the feet the ground of the lake lies.</summary>
    public const float Long = 3.35f, Deep = .95f;
    // When, where the foot of the pole is, and where the middle between both hands. The boat glides over the foot, so it stays behind.
    private static readonly (float T, Vector3 Foot, Vector3 Grip)[] Keys =
    [
        (0, new(-.52f, -Deep, .30f), new(-.130f, 1.130f, .315f)), (.10f, new(-.53f, -Deep, .16f), new(-.130f, 1.110f, .315f)), (.62f, new(-.60f, -Deep, -.98f), new(-.150f, .930f, .270f)),
        (.80f, new(-.60f, -.44f, -.72f), new(-.140f, 1.120f, .285f)), (.92f, new(-.54f, -.34f, .20f), new(-.130f, 1.170f, .310f)), (1, new(-.52f, -Deep, .30f), new(-.130f, 1.130f, .315f))
    ];
    private static float Ease(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static (Vector3 Foot, Vector3 Up, Vector3 Grip) At(float turn)
    {
        turn -= Floor(turn); int k = 0; while (k < Keys.Length - 2 && turn > Keys[k + 1].T) k++; Vector3 Way(int i, Func<(float T, Vector3 Foot, Vector3 Grip), Vector3> of)
        {
            // A smooth line through all of them, round the turn as well.
            int n = Keys.Length - 1; (float T, Vector3 P) Of(int j) { int whole = (int)Floor(j / (float)n); var key = Keys[j - whole * n]; return (key.T + whole, of(key)); } var (p, a, b, q) = (Of(i - 1), Of(i), Of(i + 1), Of(i + 2)); float l = b.T - a.T, t = (turn - a.T) / l; var m0 = (b.P - p.P) / (b.T - p.T) * l; var m1 = (q.P - a.P) / (q.T - a.T) * l;
            return a.P * (2 * t * t * t - 3 * t * t + 1) + m0 * (t * t * t - 2 * t * t + t) + b.P * (3 * t * t - 2 * t * t * t) + m1 * (t * t * t - t * t);
        }
        var foot = Way(k, key => key.Foot); var grip = Way(k, key => key.Grip); if (turn < .62f) foot.Y = -Deep; else foot.Y = MathF.Max(foot.Y, -Deep); return (foot, Vector3.Normalize(grip - foot), grip);
    }
    /// <summary>How much of the weight lies on the pole.</summary>
    public static float Lean(float turn) => Ease(.02f, .50f, turn) * (1 - Ease(.60f, .86f, turn));
    /// <summary>How loosely the hands hold it: it slides up through them and falls again.</summary>
    public static float Loose(float turn) => Ease(.64f, .72f, turn) * (1 - Ease(.98f, 1, turn)) + (turn < .04f ? 1 - Ease(0, .04f, turn) : 0);
}

/// <summary>What people work with. Everything is small and made here, in the measure of a body of a metre and a half.</summary>
internal static class Works
{
    private static Mesh Meshes(bool rough)
    {
        (float D, Vector2 At)[] way = [(0, new(.262f, .372f)), (.10f, new(.300f, .300f)), (.24f, new(.415f, .258f)), (.34f, new(.500f, .205f)), (.52f, new(.560f, .030f)), (.62f, new(.640f, .008f)), (1.05f, new(1.050f, .006f))]; Vector3 On(float x, float d)
        {
            int k = 0; while (k < way.Length - 2 && d > way[k + 1].D) k++; float t = Math.Clamp((d - way[k].D) / (way[k + 1].D - way[k].D), 0, 1); var p = Vector2.Lerp(way[k].At, way[k + 1].At, t); float open = .06f + .94f * Smooth(0, .34f, d), fold = .012f * Sin(x * 38 + d * 9) * Smooth(.05f, .3f, d) + .008f * Sin(x * 17 - d * 21); float side = Smooth(.24f, .40f, Abs(x * open)) * Smooth(.2f, .4f, d) * (1 - Smooth(.45f, .60f, d)); return V(.085f * (1 - open) + x * open + .03f * Sin(d * 7), MathF.Max(.006f, MathF.Max(p.Y * (1 - .85f * side), .006f) + (d > .55f ? .5f : 1) * MathF.Max(0, fold) + .004f), p.X + .02f * Sin(x * 9) * Smooth(.5f, .9f, d));
        }
        var s = new Shape(); const float Wide = .42f, Long = 1.02f; float Cell = rough ? .080f : .040f, step = rough ? .13f : .020f, thick = rough ? .0019f : .0011f; void Thread(Vector2 a, Vector2 b)
        {
            int n = Math.Max(2, (int)(Vector2.Distance(a, b) / step)); var side = Vector2.Normalize(new Vector2(a.Y - b.Y, b.X - a.X)) * thick; s.Sheet(1, n, (u, v) => { var p = Vector2.Lerp(a, b, v); return On(p.X + side.X * (u - .5f) * 2, p.Y + side.Y * (u - .5f) * 2); }, (_, v) => V(.115f, .075f, .046f) * (.8f + .4f * Sin(v * n * 1.6f)));
        }
        for (float k = -Wide - Long; k < Wide + Long; k += Cell) foreach (int m in (int[])[-1, 1]) { float d0 = 0, d1 = Long; float X(float d) => k + m * (d - Long / 2); float a = MathF.Min((-Wide - k) * m, (Wide - k) * m) + Long / 2, b = MathF.Max((-Wide - k) * m, (Wide - k) * m) + Long / 2; d0 = MathF.Max(0, a); d1 = MathF.Min(Long, b); if (d1 - d0 > .02f) Thread(new(X(d0), d0), new(X(d1), d1)); }
        // The rope at its edge, with floats of paulownia wood.
        s.Sheet(rough ? 3 : 6, rough ? 10 : 90, (u, v) => On(-Wide, .52f + v * (Long - .52f)) + V(Cos(Tau * u), Sin(Tau * u) + 1, 0) * .0038f, (u, v) => V(.24f, .18f, .10f) * (.75f + .25f * Sin(v * 300 + u * 6))); for (int i = 0; i < 5; i++) { var p = On(-Wide, .56f + i * .11f); s.Rod(p + V(-.004f, .012f, -.026f), p + V(.004f, .012f, .026f), v => .0135f * (v is < .01f or > .99f ? 0 : 1) * (1 + .1f * Sin(PI * v)), (u, v) => Grain(V(.34f, .25f, .15f), u, v, 12), rough ? 5 : 9, rough ? 3 : 6); }
        return s.Done(.88f, true);
    }

    private sealed class Shape
    {
        private readonly List<Vertex> _at = []; private readonly List<uint> _ix = [];
        public Shape Sheet(int across, int along, Func<float, float, Vector3> f, Func<float, float, Vector3> tint, Vector3? middle = null)
        {
            uint start = (uint)_at.Count; for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across, v = j / (float)along; const float E = .003f; var p = f(u, v); var n = Vector3.Cross(f(u, MathF.Min(1, v + E)) - f(u, MathF.Max(0, v - E)), f(u + E, v) - f(u - E, v)); if (n.LengthSquared() < 1e-18f) n = Vector3.Cross(f(u, Math.Clamp(v, .02f, .98f) + E) - f(u, Math.Clamp(v, .02f, .98f) - E), f(u + E, Math.Clamp(v, .02f, .98f)) - f(u - E, Math.Clamp(v, .02f, .98f))); _at.Add(new(p, Vector3.Normalize(n + new Vector3(0, 1e-9f, 0)), new(tint(u, v), 1), new(u, v)));
            }
            for (uint j = 0; j < along; j++) for (uint i = 0; i < across; i++) { uint q = start + j * (uint)(across + 1) + i, r = q + (uint)across + 1; _ix.AddRange([q, r, r + 1, q, r + 1, q + 1]); }
            return this;
        }
        /// <summary>Something turned round the axis from one point to another, as thick as r says along it.</summary>
        public Shape Rod(Vector3 a, Vector3 b, Func<float, float> r, Func<float, float, Vector3> tint, int round = 10, int along = 10, float flat = 1)
        {
            var z = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(Abs(z.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); return Sheet(round, along, (u, v) => Vector3.Lerp(a, b, v) + (x * Cos(Tau * u) + y * Sin(Tau * u) * flat) * r(v), tint);
        }
        public Mesh Done(float rough, bool both = false)
        {
            // Every side looks outward or, where a thing has two sides, both ways.
            if (both) { uint n = (uint)_at.Count; int m = _ix.Count; _at.AddRange(_at.ToArray().Select(v => v with { Normal = -v.Normal })); for (int i = 0; i < m; i += 3) _ix.AddRange([_ix[i] + n, _ix[i + 2] + n, _ix[i + 1] + n]); }
            for (int i = 0; i < _ix.Count; i += 3) { var (a, b, c) = (_at[(int)_ix[i]], _at[(int)_ix[i + 1]], _at[(int)_ix[i + 2]]); if (Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal + b.Normal + c.Normal) < 0) (_ix[i + 1], _ix[i + 2]) = (_ix[i + 2], _ix[i + 1]); }
            return new([.. _at], [.. _ix]) { Material = new PbrMaterial(Vector4.One, 0, rough) };
        }
    }
    private static float Dice(int a, int b) => Mantis.Core.SeededNoise.At(a, b); private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static Vector3 Grain(Vector3 wood, float u, float v, float fine) => wood * (.78f + .30f * Sin(Tau * u * 3 + 9 * Dice((int)(u * 12), 5)) * Sin(v * fine) + .12f * Sin(v * fine * 3.7f + u * 20));

    private static readonly Lazy<Mesh> Stick = new(() => new Shape().Rod(V(0, 0, -.055f), V(0, 0, .290f), v => .0105f * (v is < .002f or > .998f ? 0 : 1) * (1 - .22f * v), (u, v) => Grain(V(.30f, .19f, .10f), u, v, 24) * (v > .9f ? .7f : 1), 12, 16).Done(.6f)),
        // A small sledge for one hand, and the tongs with what they hold: a blade that is still red.
        Hammer = new(() => new Shape().Rod(V(0, 0, -.090f), V(0, 0, .335f), v => .0125f * (v is < .002f or > .998f ? 0 : 1) * (1 - .15f * v), (u, v) => Grain(V(.30f, .20f, .11f), u, v, 24), 10, 14).Rod(V(-.070f, 0, .330f), V(.070f, 0, .330f), v => v is < .002f or > .998f ? 0 : .0300f * (1 - .12f * Pow(Abs(v * 2 - 1), 6)), (u, v) => V(.10f, .10f, .105f) * (v is < .06f or > .94f ? 2.6f : .8f + .3f * Dice((int)(u * 9), (int)(v * 7))), 12, 20).Done(.5f)),
        Tongs = new(() => { var s = new Shape(); foreach (int k in (int[])[-1, 1]) s.Rod(V(k * .012f, 0, -.150f), V(k * .010f, 0, .200f), _ => .0062f, (_, _) => V(.050f, .044f, .042f), 7, 6).Rod(V(k * .010f, 0, .200f), V(-k * .010f, 0, .300f), _ => .0070f, (_, _) => V(.050f, .044f, .042f), 7, 4); return s.Rod(V(0, 0, .290f), V(-.02f, 0, .560f), v => .0170f * (v is < .003f or > .997f ? 0 : 1), (_, v) => V(.10f, .03f, .02f), 8, 10, .32f).Done(.6f); }), Hot = new(() => new Shape().Rod(V(0, .0004f, .330f), V(-.0185f, .0004f, .545f), v => .0176f * (v is < .003f or > .997f ? 0 : 1), (_, _) => V(1, 1, 1), 8, 8, .34f).Done(.6f) is { } hot ? new([.. hot.Vertices], hot.Indices) { Material = new PbrMaterial(new(.1f, .02f, .01f, 1), 0, .8f, new(2.6f, .42f, .05f)) } : null!),
        // A needle for nets: a flat tongue of bamboo with thread wound along it.
        Needle = new(() => new Shape().Rod(V(0, 0, -.060f), V(0, 0, .120f), v => .0105f * Pow(MathF.Max(0, Sin(PI * Math.Clamp(.10f + .90f * v, 0, 1))), .45f), (u, v) => Grain(V(.42f, .31f, .15f), u, v, 18), 10, 18, .22f).Rod(V(0, 0, -.052f), V(0, 0, .062f), v => .0092f * (v is < .01f or > .99f ? .4f : 1) + .0009f * Sin(v * 150), (u, v) => V(.16f, .10f, .06f) * (.7f + .3f * Sin(v * 150)), 10, 60, .55f).Done(.7f)),
        Knife = new(() => new Shape().Rod(V(0, 0, -.052f), V(0, 0, .040f), v => .0100f * (v is < .004f or > .996f ? 0 : 1) + .0007f * Sin(v * 60), (u, v) => Grain(V(.13f, .085f, .05f), u, v, 20), 10, 20, .8f).Rod(V(0, 0, .036f), V(.004f, 0, .125f), v => .0095f * (1 - Pow(v, 5)), (u, v) => V(.36f, .37f, .39f) * (Abs(u - .5f) < .12f ? 1.5f : .8f), 10, 14, .12f).Done(.35f)),
        // Turned out of one piece of pale wood, and cut by a child: one still sees every stroke.
        Rice = new(() =>
        {
            // A lacquered bowl on its foot, with a heap of rice in it.
            Vector3 Turned(float u, float r, float y) => V(r * Cos(Tau * u), y, r * Sin(Tau * u)); Vector3 red = V(.30f, .045f, .030f), white = V(.86f, .80f, .68f);
            return new Shape().Sheet(18, 1, (u, v) => Turned(u, .029f - .002f * v, -.040f + .014f * v), (_, _) => red * .7f).Sheet(18, 6, (u, v) => Turned(u, .027f + .036f * Sin(v * PI / 2), -.028f + .062f * v * v), (_, _) => red).Sheet(18, 1, (u, v) => Turned(u, .063f - .005f * v, .034f - .006f * v), (_, _) => red * 1.3f).Sheet(18, 5, (u, v) => Turned(u, .058f * (1 - v), .024f + .024f * Sin(v * PI / 2) + .002f * Sin(u * 50) * (1 - v)), (u, v) => white * (.9f + .1f * Sin(u * 44 + v * 9))).Done(.45f);
        }),
        Sticks = new(() => new Shape().Rod(V(-.002f, .004f, -.070f), V(-.003f, .001f, .165f), v => .0052f * (v is < .002f or > .998f ? 0 : 1) * (1 - .45f * v), (_, _) => V(.34f, .10f, .06f), 6, 6).Rod(V(.007f, -.005f, -.070f), V(.004f, 0, .165f), v => .0052f * (v is < .002f or > .998f ? 0 : 1) * (1 - .45f * v), (_, _) => V(.34f, .10f, .06f), 6, 6).Done(.5f)),
        Ladle = new(() => { Vector3 Bowl(float u, float v, float r) => V(0, .010f, .245f) + V(Sin(Tau * u) * Sin(v * 1.62f), -Cos(v * 1.62f) * .72f, Cos(Tau * u) * Sin(v * 1.62f)) * (r * (1 + .012f * Sin(u * 80) * Sin(v * 17))); return new Shape().Rod(V(0, 0, -.115f), V(0, .012f, .205f), v => .0088f * (v < .003f ? 0 : 1) * (1 - .15f * v), (u, v) => Grain(V(.52f, .37f, .20f), u, v, 30), 9, 20, .85f).Sheet(28, 10, (u, v) => Bowl(u, v, .046f), (u, v) => Grain(V(.50f, .35f, .19f), u, v, 14)).Sheet(28, 10, (u, v) => Bowl(u, v, .040f), (u, v) => Grain(V(.56f, .41f, .24f), u, v, 14) * (.55f + .45f * v)).Sheet(28, 1, (u, v) => Bowl(u, 1, .040f + .006f * v), (_, _) => V(.58f, .42f, .24f)).Done(.7f, true); }),
        Pot = new(() => { Vector3 On(float u, float v, float off) { float h = v < .5f ? v * 2 : 1, r = v < .5f ? .094f * Sqrt(MathF.Max(0, 1 - Pow(1 - h, 2.6f))) : .094f + .008f * Sin((v - .5f) * TauHalf); return V(Sin(Tau * u) * (r - off), -.225f + (v < .5f ? .055f * h * h : .055f + (v - .5f) * 2 * .080f) + (v < .02f ? off : 0), Cos(Tau * u) * (r - off)); } Vector3 Soot(float u, float v) => V(.030f, .028f, .027f) * (.7f + .8f * Dice((int)(u * 30), (int)(v * 14))) + V(.035f, .016f, .007f) * MathF.Max(0, Sin(u * 19 + v * 6)); return new Shape().Sheet(32, 16, (u, v) => On(u, v, 0), Soot).Sheet(32, 16, (u, v) => On(u, v, .005f), (u, v) => Soot(u, v) * .6f).Sheet(14, 1, (u, v) => V((u - .5f) * .006f * 0 + Cos(PI * u) * .100f, -.095f + .105f * Pow(MathF.Max(0, Sin(PI * u)), .6f), (v - .5f) * .007f), (_, _) => V(.05f, .045f, .04f)).Done(.62f, true); }),
        Drum = new(() =>
        {
            // The barrel stands on a low rack, its skin held by two rows of nails.
            const float R = .205f, Top = .800f, Deep = .33f; var c = V(0, Top, .545f); float Out(float v) => R * (1 + .16f * Sin(PI * v)); var s = new Shape().Sheet(48, 14, (u, v) => c + V(Sin(Tau * u) * Out(v), -Deep * v, Cos(Tau * u) * Out(v)), (u, v) => Grain(V(.150f, .050f, .026f), u * 2, v, 9) * (v is < .13f or > .87f ? 1.0f : .85f));
            Vector3 Hide(float u, float v) => V(.52f, .43f, .30f) * (.72f + .28f * Smooth(.15f, .8f, v)) * (.92f + .12f * Dice((int)(u * 23), (int)(v * 9))); s.Sheet(48, 8, (u, v) => c + V(Sin(Tau * u) * R * v, .002f, Cos(Tau * u) * R * v), Hide); s.Sheet(48, 2, (u, v) => c + V(Sin(Tau * u) * (Out(v * .11f) + .0025f), .002f - Deep * .11f * v, Cos(Tau * u) * (Out(v * .11f) + .0025f)), (u, v) => Hide(u, 1) * (.95f - .25f * v));
            for (int i = 0; i < 44; i++) { float a = Tau * (i + .5f) / 44; var o = V(Sin(a), 0, Cos(a)); var p = c + o * (Out(.06f) + .002f) - V(0, Deep * (i % 2 == 0 ? .045f : .080f), 0); s.Rod(p, p + o * .006f, v => .0075f * Sqrt(1 - v * .98f), (_, _) => V(.045f, .042f, .040f), 6, 2); }
            foreach (int x in (int[])[-1, 1]) { s.Rod(c + V(x * .15f, -Deep + .02f, -.15f), V(x * .19f, 0, .545f - .20f), v => .017f, (u, v) => Grain(V(.16f, .11f, .07f), u, v, 16), 8, 8); s.Rod(c + V(x * .15f, -Deep + .02f, .15f), V(x * .19f, 0, .545f + .20f), v => .017f, (u, v) => Grain(V(.16f, .11f, .07f), u, v, 16), 8, 8); s.Rod(V(x * .182f, .20f, .545f - .21f), V(x * .182f, .20f, .545f + .21f), v => .013f, (u, v) => Grain(V(.16f, .11f, .07f), u, v, 16), 8, 8); } foreach (int z in (int[])[-1, 1]) s.Rod(V(-.21f, .33f, .545f + z * .172f), V(.21f, .33f, .545f + z * .172f), v => .015f, (u, v) => Grain(V(.16f, .11f, .07f), u, v, 16), 8, 8); return s.Done(.72f);
        }),
        // A net that comes out of the left hand, lies over both knees and goes on over the floor.
        Net = new(() => Meshes(false)), /* From nine metres on every second row of it, in long straight threads. It has a twelfth of the triangles then. */ NetFar = new(() => Meshes(true)),
        // The shell itself belongs to a house on the coast. This one is only as large, for looking at the hands.
        Shell = new(() => new Shape().Rod(default, V(0, 0, .25f), v => .008f + .062f * Pow(Sin(PI * Pow(v, .75f)), 1.4f) * (1 + .08f * Sin(v * 40)), (u, v) => V(.55f, .42f, .30f) * (.8f + .2f * Sin(v * 60)), 20, 40).Done(.4f)),
        // Bamboo, as thick as two thumbs, with a knot at every span. Below it is black and wet, and in the middle pale from hands.
        Pole = new(() => { const int Knots = 13; Vector3 Skin(float u, float v) { float wet = 1 - Smooth(.42f, .52f, v + .02f * Sin(Tau * u)), hands = Smooth(.50f, .58f, v) * (1 - Smooth(.80f, .9f, v)), knot = Exp(-Pow((v * Knots - Round(v * Knots)) * 30, 2)); return Vector3.Lerp(Vector3.Lerp(V(.36f, .28f, .13f), V(.44f, .35f, .18f), hands), V(.075f, .068f, .040f), wet) * (.86f + .16f * Sin(u * 40 + v * 7) * Dice((int)(u * 14), 8)) * (1 - .45f * knot); } return new Shape().Rod(default, V(0, 0, Stroke.Long), v => (v is < .0005f or > .9995f ? 0 : 1) * (.0185f - .0055f * v) * (1 + .10f * Exp(-Pow((v * Knots - Round(v * Knots)) * 34, 2))), Skin, 10, 260).Done(.45f); }),
        // A broom of split bamboo that has been swept down to half of its length, bound anew three times.
        Broom = new(() =>
        {
            var s = new Shape().Rod(V(0, 0, .30f), V(0, 0, 1.24f), v => (v is < .002f or > .998f ? 0 : 1) * (.0118f - .001f * v) * (1 + .09f * Exp(-Pow((v * 5 - Round(v * 5)) * 26, 2))), (u, v) => V(.40f, .31f, .16f) * (.8f + .22f * Dice((int)(u * 9), 3)) * (1 - .4f * Exp(-Pow((v * 5 - Round(v * 5)) * 20, 2))) * (v is > .55f and < .95f ? 1.18f : 1), 9, 60);
            for (int i = 0; i < 230; i++) { float a = Dice(i, 21) * Tau, r = Sqrt(Dice(i, 22)); var tone = V(.30f, .225f, .115f) * (.55f + .6f * Dice(i, 23)); s.Rod(V(Cos(a) * .017f * r, Sin(a) * .015f * r, .37f - .03f * r), V(Cos(a) * r * .115f, Sin(a) * r * .060f, .008f + .035f * Dice(i, 24)), v => .0022f * (1 - .5f * v), (_, v) => tone * (1.1f - .5f * v), 3, 2); }
            foreach (float z in (float[])[.335f, .29f, .24f]) s.Rod(V(0, 0, z - .009f), V(0, 0, z + .009f), v => (.024f + (.335f - z) * .20f) * (1 + .05f * Sin(v * 19)), (_, v) => V(.115f, .080f, .045f) * (.7f + .4f * Sin(v * 19)), 12, 6, .8f); return s.Done(.8f);
        }),
        // A staff of a young oak, black where two hands have lain on it for forty years.
        Stave = new(() => new Shape().Rod(default, V(0, 0, 1.0f), v => (v is < .002f or > .998f ? 0 : 1) * (.0135f + .0035f * v + .0016f * Sin(v * 23) + .0012f * Sin(v * 41 + 1) + .006f * Smooth(.95f, .985f, v)), (u, v) => Vector3.Lerp(Grain(V(.24f, .165f, .095f), u, v, 16), V(.055f, .036f, .022f), .85f * Smooth(.80f, .90f, v)) * (v < .03f ? .5f : 1), 11, 70).Done(.42f)),
        // A rake for salt sand: a board as wide as an arm is long, with pegs of oak, bleached by the sun.
        Rake = new(() =>
        {
            var wood = V(.40f, .34f, .26f); var s = new Shape().Rod(V(0, 0, .0f), V(0, 0, 1.55f), v => (v is < .002f or > .998f ? 0 : 1) * (.0135f - .002f * v + .0007f * Sin(v * 31)), (u, v) => Grain(wood, u, v, 40) * (v is > .55f and < .9f ? .72f : 1), 10, 40);
            s.Rod(V(-.33f, 0, .035f), V(.33f, 0, .035f), v => (v is < .002f or > .998f ? 0 : 1) * .034f, (u, v) => Grain(wood * .9f, u, v, 30), 12, 24, .45f); for (int i = 0; i < 13; i++) { float x = -.30f + i * .05f; s.Rod(V(x, -.004f, .045f), V(x, -.018f, -.045f), v => .0062f * (1 - .4f * v), (_, v) => wood * (.8f - .3f * v), 6, 3); } foreach (int k in (int[])[-1, 1]) s.Rod(V(k * .20f, .006f, .05f), V(0, .012f, .30f), _ => .0065f, (_, _) => wood * .8f, 6, 3); return s.Done(.8f);
        }),
        // A paddle for brine: white and furry where the salt has dried on it.
        Paddle = new(() => new Shape().Rod(V(0, 0, .20f), V(0, 0, 1.17f), v => (v is < .002f or > .998f ? 0 : 1) * (.0140f - .001f * v), (u, v) => Vector3.Lerp(V(.62f, .60f, .55f), Grain(V(.27f, .19f, .12f), u, v, 30), Smooth(.05f, .22f, v + .04f * Dice((int)(u * 10), 7))), 10, 36).Rod(V(0, 0, -.10f), V(0, 0, .26f), v => .055f * Pow(MathF.Max(0, Sin(PI * Math.Clamp(.06f + .90f * v, 0, 1))), .38f) * (1 - .35f * v), (u, v) => V(.55f, .52f, .46f) * (.75f + .3f * Dice((int)(u * 16), (int)(v * 20))), 14, 18, .20f).Done(.7f)),
        // A kimono for somebody who is two spans long. It lies over the knees, one sleeve in the hand that holds it.
        Small = new(() =>
        {
            Vector3 Lies(float x, float z) { float far = Smooth(.40f, .56f, z), knee = Smooth(.10f, .17f, Abs(x + .02f)); return V(x, .345f - .012f * Pow(x * 5, 2) + .010f * Sin(x * 34 + z * 11) + .008f * Sin(z * 40 - x * 9) - far * (.20f + .10f * (1 - knee)), z - far * .03f); }
            Vector3 Dye(float x, float z, float edge) { float spot = Pow(MathF.Max(0, Sin(x * 74) * Sin(z * 74)), 6); return Vector3.Lerp(V(.36f, .050f, .040f), V(.62f, .52f, .40f), MathF.Max(edge, spot * .85f)); }
            var s = new Shape(); s.Sheet(26, 30, (u, v) => Lies(-.115f + .23f * u, .20f + .34f * v), (u, v) => Dye(u * .23f, v * .34f, Abs(u - .5f) < .035f + .16f * MathF.Max(0, .16f - v) ? 1 : 0));
            foreach (int k in (int[])[-1, 1]) s.Sheet(16, 14, (u, v) => { var p = Lies(k * (.112f + .135f * u), .205f + .125f * v + .01f * u); if (k > 0) { float up = Smooth(.35f, 1, u); p = Vector3.Lerp(p, V(.095f, .372f + .012f * Sin(v * 9), .275f + .10f * (v - .3f)), up); } return p + V(0, .003f, 0); }, (u, v) => Dye(u * .135f + .3f, v * .125f, u > .90f ? 1 : 0));
            s.Sheet(6, 26, (u, v) => { float a = v * Tau * .5f; return Lies(.045f * Cos(a), .20f + .055f * Sin(a)) + V(0, .006f + .004f * Sin(u * PI), .008f * (u - .5f)); }, (_, _) => V(.62f, .54f, .42f)); return s.Done(.9f, true);
        }),
        // A small paper lantern on its side in the lap, as pale as old paper, with thin ribs. One field is new and whiter than the others.
        Paper = new(() =>
        {
            var s = new Shape(); s.Sheet(24, 30, (u, v) => { float a = u * Tau, r = .030f + .044f * Pow(Sin(PI * Math.Clamp(.10f + .80f * v, 0, 1)), .55f) + .0022f * Abs(Sin(v * 9 * PI)); return V(-.105f + .21f * v, .385f + r * Cos(a), .300f + r * Sin(a)); }, (u, v) => { bool fresh = u is > .02f and < .15f && v is > .33f and < .67f; float rib = Pow(1 - Abs(Sin(v * 9 * PI)), 5); return Vector3.Lerp(fresh ? V(.74f, .72f, .66f) : V(.50f, .44f, .33f) * (.85f + .15f * Sin(u * 40 + v * 23)), V(.17f, .11f, .06f), rib * .8f); });
            foreach (int k in (int[])[-1, 1]) s.Rod(V(k * .099f, .385f, .300f), V(k * .112f, .385f, .300f), v => (v is < .002f or > .998f ? 0 : 1) * .036f, (_, _) => V(.035f, .028f, .024f), 18, 3); return s.Done(.85f, true);
        }),
        Thread = new(() => new Shape().Rod(default, Vector3.UnitZ, _ => .0011f, (_, _) => V(.14f, .09f, .055f), 4, 1).Done(.9f));
    /// <summary>One of two pieces of hard wood that a night watchman strikes against each other.</summary>
    private static readonly Lazy<Mesh> Block = new(() => new Shape().Rod(V(0, -.004f, -.085f), V(0, -.004f, .125f), v => .0175f * (v is < .01f or > .99f ? 0 : 1), (u, v) => V(.20f, .105f, .058f) * (.75f + .35f * Sin(v * 40 + u * 5) * .3f), 14, 24).Done(.7f));
    /// <summary>Where the cup of the long ladle is.</summary>
    private static Vector3 Cup(float turn) { var (grip, tip) = Strokes.Ladle(turn); return grip + tip * .40f; }
    // The hand holds the end of the handle, and +Z goes to the cup, which is open to the side of the back of the hand when it is turned round.
    private static readonly Lazy<Mesh> Scoop = new(() => new Shape().Rod(V(0, 0, -.10f), V(0, 0, .385f), v => (v is < .004f or > .996f ? 0 : 1) * .0085f, (u, v) => Grain(V(.34f, .24f, .13f), u, v, 24), 8, 18).Sheet(20, 7, (u, v) => { float r = v < .4f ? .040f * v / .4f : .040f, h = v < .4f ? 0 : (v - .4f) / .6f * .070f; return V(Sin(Tau * u) * r, -h + .035f, .420f + Cos(Tau * u) * r); }, (u, v) => Grain(V(.40f, .29f, .16f), u, v, 18)).Done(.6f, true)),
        // A bucket of cedar with two rings of bamboo, wet on the inside. The hand is at its middle, and it hangs down from there.
        Bucket = new(() =>
        {
            float R(float h) => .098f + .022f * h; var s = new Shape(); Vector3 Stave_(float u, float v) => Grain(V(.33f, .23f, .13f) * (.75f + .5f * Dice((int)(u * 14), 51)), u, v, 14) * (Abs(u * 14 - Round(u * 14)) < .05f ? .45f : 1); s.Sheet(56, 8, (u, v) => V(Sin(Tau * u) * R(v), -.395f + .22f * v, Cos(Tau * u) * R(v)), Stave_).Sheet(56, 6, (u, v) => V(Sin(Tau * u) * (R(v) - .010f), -.395f + .22f * v, Cos(Tau * u) * (R(v) - .010f)), (u, v) => Stave_(u, v) * .45f).Sheet(56, 1, (u, v) => V(Sin(Tau * u) * (R(1) - .010f * v), -.175f, Cos(Tau * u) * (R(1) - .010f * v)), Stave_);
            foreach (float h in (float[])[.16f, .78f]) s.Sheet(56, 6, (u, v) => { float a = Tau * v, r = R(h) + .002f + .0045f * Cos(a); return V(Sin(Tau * u) * r, -.395f + .22f * h + .0075f * Sin(a), Cos(Tau * u) * r); }, (u, v) => V(.30f, .25f, .12f) * (.75f + .35f * Sin(u * 260 + v * 6)));
            s.Sheet(40, 3, (u, v) => V(Sin(Tau * u) * R(.72f) * .92f * v, -.395f + .22f * .72f, Cos(Tau * u) * R(.72f) * .92f * v), (_, _) => V(.020f, .026f, .028f)).Sheet(40, 3, (u, v) => V(Sin(Tau * u) * R(0) * v, -.390f, Cos(Tau * u) * R(0) * v), (_, _) => V(.10f, .07f, .04f)); foreach (int k in (int[])[-1, 1]) s.Rod(V(0, -.26f, k * .118f), V(0, -.012f, k * .100f), v => (v is < .004f or > .996f ? 0 : 1) * .011f, (u, v) => Grain(V(.30f, .21f, .12f), u, v, 16), 8, 6, .5f); return s.Rod(V(0, -.010f, -.112f), V(0, -.010f, .112f), v => (v is < .004f or > .996f ? 0 : 1) * .0125f, (u, v) => Grain(V(.30f, .20f, .11f), u, v, 16) * (Abs(v - .5f) < .25f ? 1.2f : .9f), 10, 10).Done(.5f, true);
        }),
        Drop = new(() => new Mesh([.. new Shape().Rod(V(0, 0, -1), V(0, 0, 1), v => Sqrt(MathF.Max(0, 1 - (v * 2 - 1) * (v * 2 - 1))), (_, _) => V(.55f, .62f, .66f), 6, 5).Done(.05f).Vertices], [.. new Shape().Rod(V(0, 0, -1), V(0, 0, 1), v => Sqrt(MathF.Max(0, 1 - (v * 2 - 1) * (v * 2 - 1))), (_, _) => V(.55f, .62f, .66f), 6, 5).Done(.05f).Indices]) { Material = new PbrMaterial(Vector4.One, 0, .05f) }),
        Bead = new(() => new Shape().Rod(V(0, 0, -1), V(0, 0, 1), v => Sqrt(MathF.Max(0, 1 - (v * 2 - 1) * (v * 2 - 1))), (u, v) => Grain(V(.20f, .085f, .040f), u, v, 6), 10, 8).Done(.30f));
    /// <summary>A string of beads that lies over both hands and hangs below them in two bows, the near one short and the far one long.</summary>
    private static void Beads(Canvas canvas, in Matrix4x4 left, in Matrix4x4 right, in Matrix4x4 body, float beat)
    {
        Vector3 a = left.Translation, b = right.Translation; var ahead = Vector3.Normalize(new Vector3(body.M31, 0, body.M33)); float tall = new Vector3(body.M21, body.M22, body.M23).Length(), step = Floor(beat) + Math.Clamp((beat - Floor(beat) - .15f) / .4f, 0, 1); var beads = new List<Instance>();
        void Bow(float sag, float forward, int n, int from) { for (int i = 0; i < n; i++) { float t = (i + step % 1) / n; var p = Vector3.Lerp(a, b, t) + ahead * (forward * tall) + new Vector3(0, .012f - sag * 4 * t * (1 - t), 0) * tall; float r = ((from + i - (int)step) % 12 == 0 ? .0078f : .0056f) * tall; beads.Add(new(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(p), Vector4.One)); } }
        Bow(.215f, .022f, 40, 0); Bow(.030f, -.012f, 13, 6); canvas.Scene.Batches.Add(new(Bead.Value, [.. beads]) { Passes = RenderPass.Color, Id = "folk-beads" });
    }
    private const float TauHalf = PI; private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Water, flour or anything else that falls in small drops. A drop is a ball as large as one.</summary>
    internal static void Drops(Canvas canvas, List<Instance> at) { if (at.Count > 0) canvas.Scene.Batches.Add(new(Drop.Value, [.. at]) { Passes = RenderPass.Color, Id = "folk-drops" }); }

    internal static void Horn(Canvas canvas, in Matrix4x4 at) => canvas.Scene.Batches.Add(new(Shell.Value, [new(at, Vector4.One)]) { Passes = RenderPass.Both });

    /// <summary>The drum while nobody stands behind it. At is where a drummer would stand, and +Z where they would look.</summary>
    /// <summary>The pole of the ferryman when nobody pushes with it: its lower end is the middle, and +Z goes up along it.</summary>
    internal static void Staff(Canvas canvas, in Matrix4x4 at) => canvas.Scene.Batches.Add(new(Pole.Value, [new(at, Vector4.One)]) { Passes = RenderPass.Both });
    internal static void Alone(Canvas canvas, in Matrix4x4 at) => canvas.Scene.Batches.Add(new(Drum.Value, [new(at, Vector4.One)]) { Passes = RenderPass.Both });

    /// <summary>The pole of a boat beside whoever stands there: its foot is the middle, and +Z goes up along it.</summary>
    /// <summary>Where the cup is that somebody whisks who sits, as a place for the arms and in the space of the body.</summary>
    internal static readonly Vector3 Bowl_ = new(.020f, .845f, .290f), Bowl = Bowl_ - new Vector3(0, .585f, 0);
    internal static Matrix4x4 Poled(float beat) => Along(Stroke.At(beat - Floor(beat)));
    private static Matrix4x4 Along((Vector3 Foot, Vector3 Up, Vector3 Grip) at) { var (foot, up, _) = at; var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, up)); var y = Vector3.Cross(up, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, up.X, up.Y, up.Z, 0, foot.X, foot.Y, foot.Z, 1); }

    /// <summary>Draw what belongs to the work, in the hands and before whoever does it. A conch belongs to a house, so whoever has one draws it at <see cref="People.Conch"/>.</summary>
    public static void Draw(Canvas canvas, Work does, in Matrix4x4 left, in Matrix4x4 right, in Matrix4x4 body, float beat = 0)
    {
        void Put(Lazy<Mesh> what, in Matrix4x4 at) => canvas.Scene.Batches.Add(new(what.Value, [new(at, Vector4.One)]) { Passes = RenderPass.Both });
        switch (does)
        {
            case Work.Mends:
                float off = Vector3.Distance(canvas.Eye, body.Translation); Put(off < 9 ? Net : NetFar, body); if (off > 24) break; Put(Needle, right); var from = Vector3.Transform(V(0, 0, -.05f), right); var to = Vector3.Transform(V(.02f, .372f, .285f), body); var way = to - from; float long_ = way.Length(); way /= long_; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var up = Vector3.Cross(way, side);
                canvas.Scene.Batches.Add(new(Thread.Value, [new(new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, way.X * long_, way.Y * long_, way.Z * long_, 0, from.X, from.Y, from.Z, 1), Vector4.One)]) { Passes = RenderPass.Color }); break;
            case Work.Poles: Put(Pole, Poled(beat) * body); break;
            case Work.Broom: Put(Broom, Matrix4x4.CreateScale(1.08f, 1.08f, 1.04f) * Along(Strokes.At(beat - Floor(beat))) * body); break;
            case Work.Beads: Beads(canvas, left, right, body, beat); break;
            case Work.Wets:
            {
                float turn = beat - Floor(beat); var (grip, tip) = Strokes.Ladle(turn); Put(Scoop, Matrix4x4.CreateRotationZ(PI) * right); var hang = Vector3.Transform(Strokes.Pail, body); float swing = .06f * Sin(beat * Tau * 2) * (turn is > .1f and < .4f ? 1 : .4f); Put(Bucket, Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateRotationY(Atan2(body.M31, body.M33)) * Matrix4x4.CreateTranslation(left.Translation));
                // What was thrown opens into a fan and falls as drops. A turn takes a little more than three seconds.
                float since = (turn < Strokes.Leaves ? turn + 1 : turn) - Strokes.Leaves; since *= 3.3f; if (since > 1.15f) break; var from_ = Vector3.Transform(Cup(Strokes.Leaves), body); var drops = new List<Instance>();
                for (int i = 0; i < 110; i++) { float a = Dice(i, 41) - .5f, b = Dice(i, 42), late = .05f * Dice(i, 43), t = since - late; if (t < 0) continue; var go = Vector3.TransformNormal(V(-.12f + .85f * a * (.5f + b), 2.3f + 1.5f * b, .95f + .75f * Dice(i, 44)), body); var p = from_ + go * t - V(0, 4.9f, 0) * t * t; if (p.Y < body.M42 - .02f) continue; var v = go - V(0, 9.8f, 0) * t; float r = (.0045f + .0095f * Pow(Dice(i, 45), 2)) * (1 - .3f * t), speed = v.Length(); var z = v / speed; var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY + V(.01f, 0, .013f), z)); var y = Vector3.Cross(z, x); float l = r * (1 + speed * .55f); drops.Add(new(new Matrix4x4(x.X * r, x.Y * r, x.Z * r, 0, y.X * r, y.Y * r, y.Z * r, 0, z.X * l, z.Y * l, z.Z * l, 0, p.X, p.Y, p.Z, 1), Vector4.One)); }
                if (drops.Count > 0) canvas.Scene.Batches.Add(new(Drop.Value, [.. drops]) { Passes = RenderPass.Color, Id = "folk-drops" }); break;
            }
            case Work.Sweeps: Put(Broom, Along(Strokes.At(beat - Floor(beat))) * body); break;
            case Work.Rakes: Put(Rake, Along(Strokes.Rake(beat - Floor(beat))) * body); break;
            case Work.Stirs: Put(Paddle, Along(Strokes.Stir(beat - Floor(beat))) * body); break;
            case Work.Leans: Put(Stave, Along(Strokes.Staff) * body); break;
            case Work.Pastes: Put(Paper, body); Put(Needle, Matrix4x4.CreateScale(2.2f, 2.2f, .8f) * right); break;
            case Work.Eats: Put(Rice, Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(0, -.050f, 0) * left); Put(Sticks, right); break;
            case Work.Sews: Put(Small, body); Put(Needle, Matrix4x4.CreateScale(.32f, .32f, .55f) * right); break;
            case Work.Carves: Put(Ladle, left); Put(Knife, right); break;
            case Work.Drums: Put(Stick, left); Put(Stick, right); Put(Drum, body); break;
            case Work.Clappers: Put(Block, left); Put(Block, right); break;
            case Work.Forges: Put(Hammer, right); Put(Tongs, left); Put(Hot, left); break;
            case Work.Beats: Put(Stick, right); Put(Pot, Matrix4x4.CreateRotationY(Atan2(body.M31, body.M33)) * Matrix4x4.CreateTranslation(left.Translation)); break;
        }
    }
}
