using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Hounds;
using static System.MathF;
using static MantisProject.Yokai.SixStones;

namespace MantisProject.Yokai;

/// <summary>Draws the six stone figures and everything that the seventh one is. What stirs throws no shadow of its own, since the map of where rain falls is made anew for everything that throws one and moves. It moves the bodies once in each tick and changes nothing that is asked for.</summary>
internal static class LeavesPicture
{
    private static readonly TanukiSight One = new(3), Other = new(8); private static readonly KappaMotion Pond = new(); private static readonly KappaShape Wet = new(); private static long _tick = -1; private static bool _kappa; private static float _fell; private static int _drums;
    private static readonly PuffField Smoke = new(48, new PuffStyle { Erosion = .5f, Translucency = .8f, Billows = 1.6f, Strokes = 1 });
    public static IEnumerable<Action> Parts() => SixStones.Parts();
    private static float Yaw(Vector3 ahead) => Atan2(ahead.X, -ahead.Z);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var eye = canvas.Eye; if (Vector3.Distance(eye, On(405)) > 260) return; var n = PaidInLeaves.Of(w); Stones(canvas, w, n); bool ends = w.Fact("hunt.leaves") == "settled", runs = w.Running is PaidInLeaves;
        if (_tick != w.Tick) { bool jump = Math.Abs(w.Tick - _tick) > 3; for (int i = jump ? 0 : (int)(w.Tick - _tick); i >= (jump ? 0 : 1); i--) Moves(w, n, runs, ends); _tick = w.Tick; }
        if (PaidInLeaves.Sells(w)) Seller(canvas, w, n, ends);
        if (w.Fact("hunt.leaves") == "killed" && w.Fact("leaves.at").Split(',') is [var x, var z, var turn]) { var at = Ground.On(new(float.Parse(x, System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(z, System.Globalization.CultureInfo.InvariantCulture))); if (canvas.Sees(at, 1, 60)) Dead(canvas, w, at, float.Parse(turn, System.Globalization.CultureInfo.InvariantCulture)); }
        if (!runs && !ends && n.Puff < 0) return;
        switch (n.Mood)
        {
            case Trick.Comes: case Trick.Pays: case Trick.Goes:
                {
                    var feet = canvas.Between(n.FeetBefore, n.Feet); if (!canvas.Sees(feet, 2, 160)) break; bool walks = n.Mood != Trick.Pays && n.S != n.SBefore; var ahead = n.Mood == Trick.Pays ? Exact.Unit(Exact.Flat(Stall.Middle - feet)) : n.Ahead;
                    People.Draw(canvas, new("yahei/leaf", feet, ahead, n.Mood == Trick.Pays ? Stall.Middle + new Vector3(0, .7f, 0) : null, false, w.Voice.StartsWith("“One sack", StringComparison.Ordinal) && w.VoiceTicks > 0 ? w.Voice : null, n.Ticks / 60f, Speed: walks ? 1.25f : 0, Takes: n.Mood == Trick.Pays && n.Ticks is > 130 and < 215 ? Stall.Middle + new Vector3(0, .72f, 0) : null, Took: Clamp((Min(n.Ticks - 130, 215 - n.Ticks)) / 22f))); Tail(canvas, "yahei/leaf", .9f, .30f); break;
                }
            case Trick.Stone: { var at = At(n.Slot); var ahead = Looks_(n.Slot); Body.Draw(canvas, Own(9) * Place(at, ahead), moves: true, copy: 41); Skull.Draw(canvas, Sits(at, ahead, 9) , moves: true, copy: 41); Hangs(canvas, Matrix4x4.CreateRotationX(-.25f) * Matrix4x4.CreateRotationY(-.7f) * Matrix4x4.CreateTranslation(.09f, .24f, -.11f) * Place(at, ahead), n, .8f); Leaf.Draw(canvas, Matrix4x4.CreateTranslation(.02f, .128f, .01f) * Sits(at, ahead, 9)); break; }
            case Trick.Post: { var at = PaidInLeaves.Thing(n); var ahead = Exact.Unit(Exact.Flat(On(Post.S - 4) - at)); Sign_.Draw(canvas, Place(at, ahead), moves: true); Hangs(canvas, Matrix4x4.CreateRotationX(-.5f) * Matrix4x4.CreateRotationY(-1.0f) * Matrix4x4.CreateTranslation(.05f, .66f, -.03f) * Place(at, ahead), n, .9f); break; }
            case Trick.Kettle: { var at = PaidInLeaves.Thing(n); var ahead = Exact.Unit(Exact.Flat(On(Kettle.S - 4) - at)); float stirs = .012f * Max(0, Sin(canvas.Time * 1.3f)); var place = Matrix4x4.CreateRotationY(PI / 2 + .3f) * Place(at + new Vector3(0, stirs - .012f, 0), ahead); Pot.Draw(canvas, place, RenderPass.Color, moves: true); Pot.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2 + .3f) * Place(at, ahead), RenderPass.Shadow, copy: 1); Hangs(canvas, Matrix4x4.CreateRotationX(-.35f) * Matrix4x4.CreateRotationY(-.8f) * Matrix4x4.CreateTranslation(.12f, .34f, -.16f) * Place(at, ahead), n, 1); Warm(canvas, place, at); break; }
            case Trick.Stump: { var at = PaidInLeaves.Thing(n); float breath = Sin(canvas.Time * 1.9f); Butt.Draw(canvas, Matrix4x4.CreateScale(1 + .016f * breath, 1 + .022f * breath, 1 + .016f * breath) * Place(at, new(0, 0, 1)), RenderPass.Color, moves: true); Butt.Draw(canvas, Place(at, new(0, 0, 1)), RenderPass.Shadow, copy: 1); Hangs(canvas, Matrix4x4.CreateRotationX(-.12f) * Matrix4x4.CreateRotationY(.9f) * Matrix4x4.CreateTranslation(-.20f, .16f, -.18f) * Place(at, Exact.Unit(Exact.Flat(On(Stump.S + 5, 1) - at)) * -1), n, 1); break; }
            case Trick.Kappa: if (_kappa) { Wet.Draw(canvas.Scene, eye, Pond.Before, Pond.Now, canvas.Blend, .9f); var j = KappaJoints.Between(Pond.Before, Pond.Now, canvas.Blend); var up = Vector3.Normalize(j.HeadUp); if (n.Leaf == null && n.Pose != "hurt") { var side = Vector3.Normalize(j.HeadRight); var fore = Vector3.Normalize(Vector3.Cross(side, up)); var top = j.Skull + up * .172f; Leaf.Draw(canvas, new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, fore.X, fore.Y, fore.Z, 0, top.X, top.Y, top.Z, 1), RenderPass.Color); } Hangs(canvas, Matrix4x4.CreateRotationX(-.3f) * Matrix4x4.CreateTranslation(0, .02f, -.20f) * Place(j.Root, n.Ahead), n, .9f); } break;
            case Trick.Runs: case Trick.Tired: case Trick.Shown: case Trick.Follows: case Trick.Both:
                if (!Great.Binding.Takes(w, One) && canvas.Sees(n.Feet, 1.4f, 120)) { int first = canvas.Scene.Batches.Count; One.Draw(canvas.Scene, eye, canvas.Blend); Leaf.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * One.Crown(canvas.Blend), RenderPass.Color, moves: true, copy: 42); var place = One.Place(canvas.Blend); Great.Binding.Keep(canvas, w, One, [.. One.Motion.Bones.Select(b => (Vector3.Transform(b.Translation, place), .19f))], first); } if (n.Mood == Trick.Both && n.Ticks > 26 && canvas.Sees(PaidInLeaves.Seller, 1.4f, 120)) { Other.Draw(canvas.Scene, eye, canvas.Blend); Leaf.Draw(canvas, Matrix4x4.CreateRotationY(-.5f) * Other.Crown(canvas.Blend), RenderPass.Color, moves: true, copy: 43); } break;
        }
        if (n.Leaf is { } leaf) { float t = Clamp((leaf.Ticks + canvas.Blend) / 90), swing = Sin(t * 13) * .22f * (1 - t); var way = leaf.To - leaf.From; Leaf.Draw(canvas, Matrix4x4.CreateFromYawPitchRoll(t * 5, .5f * (1 - t), Cos(t * 13) * .8f * (1 - t)) * Matrix4x4.CreateTranslation(leaf.From + way * t + new Vector3(swing, 0, swing * .4f)), RenderPass.Color, moves: true, copy: 44); }
        if (n.Puff >= 0) Puffs(canvas, n);
    }
    private static float Clamp(float x) => Math.Clamp(x, 0, 1);

    private static void Moves(ProjectGame w, PaidInLeaves.Now n, bool runs, bool ends)
    {
        bool four = n.Mood is Trick.Runs or Trick.Tired or Trick.Shown or Trick.Follows or Trick.Both; if (runs && four && !Great.Binding.Takes(w, One)) One.Tick(n.Feet, Yaw(n.Ahead), n.Act, n.Since, w.Hunter.Eyes);
        if (runs && n.Mood == Trick.Both) { var to = Exact.Unit(Exact.Flat(PaidInLeaves.Buyer - PaidInLeaves.Seller)); bool drums = n.Ticks is > 60 and < 250; _drums = drums ? _drums + 1 : 0; Other.Tick(PaidInLeaves.Seller, Yaw(Exact.Unit(Exact.Mix(to, Exact.Unit(Exact.Flat(PaidInLeaves.Front - PaidInLeaves.Seller)), .5f))), drums ? FoxAct.Drums : FoxAct.Begs, drums ? _drums + FoxMotion.Beat / 2 : n.Ticks, w.Hunter.Eyes); }
        _kappa = runs && n.Mood == Trick.Kappa; if (_kappa) { Pond.Tick(n.Feet, n.Ahead, n.Pose, n.Posed, w.Hunter.Eyes, p => Ground.Height(p.X, p.Z)); Wet.Tick(Pond.Now); }
    }

    /// <summary>The tail of whoever is on two legs just now. When he answers, it jumps.</summary>
    private static void Tail(Canvas canvas, string who, float size, float high) => Brush.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(-(high > .6f ? .5f : 1.05f) + .10f * Sin(canvas.Time * 2.3f)) * Matrix4x4.CreateTranslation(0, high, high > .6f ? -.15f : -.07f) * People.Waist(who), RenderPass.Color, moves: true, copy: who.Length);
    private static void Hangs(Canvas canvas, Matrix4x4 at, PaidInLeaves.Now n, float size) { float t = n.Pon < 0 ? 9 : (n.Age - n.Pon + canvas.Blend) / 60, jump = .9f * Exp(-t * 4) * Abs(Sin(t * 16)); Brush.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(.10f * Sin(canvas.Time * 1.7f), -jump, 0) * at, RenderPass.Color, moves: true, copy: 45); }

    private static void Seller(Canvas canvas, ProjectGame w, PaidInLeaves.Now n, bool ends)
    {
        if (ends)
        {
            // Two of them hold the scale from now on, one on each side.
            foreach (int s in (int[])[-1, 1]) { var stands = s > 0 ? PaidInLeaves.Seller : PaidInLeaves.Buyer; if (!canvas.Sees(stands, 2, 160)) continue; string who = s > 0 ? "kyubei/leaf" : "kyubei/twin"; var toward = Exact.Unit(Exact.Flat(PaidInLeaves.Front - stands)); People.Draw(canvas, new(who, stands, toward, Vector3.Distance(canvas.Eye, stands) < 7 ? canvas.Eye : null, false, w.VoiceTicks > 0 && s > 0 && w.Voice.StartsWith("“Left is", StringComparison.Ordinal) ? w.Voice : null, canvas.Time % 6, Barefoot: false)); Tail(canvas, who, .95f, .80f); }
            return;
        }
        if (w.Running is PaidInLeaves && n.Mood == Trick.Both && n.Ticks > 20) return; var feet = PaidInLeaves.Seller; if (!canvas.Sees(feet, 2, 160)) return; var ahead = Exact.Unit(Exact.Flat(PaidInLeaves.Front - feet)); float cough = n.Second is >= 0 and < 30 ? .3f * Sin(PI * n.Second / 30f) : 0; bool near = Vector3.Distance(canvas.Eye, feet) < 8, speaks = w.VoiceTicks > 0 && (w.Voice.Contains("the seller", StringComparison.Ordinal) || w.Voice.StartsWith("“In there", StringComparison.Ordinal));
        if (_fell != (speaks ? 1 : 0)) { _fell = speaks ? 1 : 0; _said = canvas.Time; } People.Draw(canvas, new("kyubei/leaf", feet, ahead, near ? canvas.Eye : null, false, speaks ? w.Voice : null, canvas.Time - _said, Bow: cough));
        // Whoever goes round him sees the tip below the coat.
        Tail(canvas, "kyubei/leaf", .9f, w.Fact("leaves.two") != "" ? .80f : .27f);
    }
    private static float _said;

    private static readonly Matrix4x4[] Bodies = [.. Enumerable.Range(0, Six).Select(i => Own(i) * Place(At(i), Looks_(i)))]; private static readonly Instance[] Stand = [.. Bodies.Select(m => new Instance(m, Vector4.One))];
    private static void Stones(Canvas canvas, ProjectGame w, PaidInLeaves.Now n)
    {
        for (int i = 0; i < Six; i++)
        {
            if (!canvas.Sees(At(i) + new Vector3(0, .5f, 0), 1, 200)) continue; Body.Draw(canvas, Bodies[i], copy: i); bool fell = PaidInLeaves.Fell(w, i); if (Vector3.Distance(canvas.Eye, At(i)) < 90) { var head = Sits(At(i), Looks_(i), i); Skull.Draw(canvas, fell ? Fallen(i) : head, moves: true, copy: i); if (Wears(i) is ({ } on, var tilt)) on.Draw(canvas, fell ? tilt * Matrix4x4.CreateTranslation(On(First + i * Apart + .7f, Beside - .5f) + new Vector3(0, .02f, 0)) : tilt * head, moves: true, copy: i); }
        }
    }

    private static readonly FoxMotion Lying = new(3); private static bool _lies; private static readonly TanukiSight Still = new(5);
    private static void Dead(Canvas canvas, ProjectGame w, Vector3 at, float yaw)
    {
        if (w.Fact("leaves.paid") == "leaves") { Leaf.Draw(canvas, Matrix4x4.CreateTranslation(at + new Vector3(0, .02f, 0))); return; } // The next morning only the leaf lies there.
        var ahead = new Vector3(Sin(yaw), 0, Cos(yaw)); if (!_lies) { _lies = true; for (int i = 0; i < 90; i++) Still.Tick(at, Yaw(ahead), FoxAct.Curls, i, null, 1); } Still.Draw(canvas.Scene, canvas.Eye, 1); Leaf.Draw(canvas, Still.Crown(1), RenderPass.Color, moves: true, copy: 46);
    }

    private static void Puffs(Canvas canvas, PaidInLeaves.Now n)
    {
        float age = (n.Puff + canvas.Blend) / 90; if (age >= 1) return; Smoke.Clear(); float slow = 1 - (1 - age) * (1 - age);
        for (int i = 0; i < 44; i++) { float a = i * 2.4f, u = Maker.Dice(i + 170), v = Maker.Dice(i + 340); Smoke.Add(new Puff(n.PuffAt + new Vector3(Cos(a), 0, Sin(a)) * (.12f + .20f * u + .75f * slow * u) + new Vector3(0, .12f + 1.25f * v * (1 - .3f * age) + .35f * age, 0), .14f + .42f * slow, new Vector3(.60f, .59f, .56f) * (.8f + .3f * v), .50f * Mantis.Core.Easing.Smooth(Min(1, (1 - age) * 1.4f)), u, 0, .2f + .75f * age, canvas.Time, .3f)); } Smoke.Draw(canvas.Scene);
    }
    private static readonly PuffField Steam = new(12, new PuffStyle { Erosion = .6f, Translucency = .9f, Billows = 1.6f, Strokes = 1 });
    private static void Warm(Canvas canvas, Matrix4x4 place, Vector3 at)
    {
        if (Vector3.Distance(canvas.Eye, at) > 30) return; Steam.Clear(); for (int i = 0; i < 12; i++) { float t = (canvas.Time * .42f + i / 12f) % 1, u = Maker.Dice(i + 90); Steam.Add(new Puff(Vector3.Transform(new(0, .66f, 0), place) + new Vector3(.10f * (u - .5f) + .10f * t * Sin(canvas.Time + i), .05f + .55f * t, .10f * (u - .5f)), .05f + .16f * t, new(.75f, .76f, .78f), .22f * Sin(PI * t), u, 0, .3f + .6f * t, canvas.Time, .3f)); } Steam.Draw(canvas.Scene);
    }
}
