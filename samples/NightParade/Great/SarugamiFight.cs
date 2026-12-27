using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Hounds;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What was brought to the god, as a picture. And how a tested player fights it.</summary>
internal static class SarugamiFight
{
    private static readonly Look Raw = new("hinoki", new Wear(.08f, .2f) { Uneven = .5f, Tint = new(.98f, .88f, .74f, 1) }), Rice = new("lime", new Wear(.05f, 0) { Uneven = .3f, Tint = new(1.1f, 1.08f, 1.02f, 1) });
    /// <summary>A stand of thin white wood with a basket on it. In the basket lie round cakes of rice, one beside the other.</summary>
    private static readonly House Stand = new("sarugami-gift", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Timber(Raw, new(-.17f, .19f, s * .16f), new(.17f, .19f, s * .16f), .36f, .012f, Vector3.UnitY, null, .001f); m.Timber(Raw, new(s * .16f, .19f, -.17f), new(s * .16f, .19f, .17f), .36f, .012f, Vector3.UnitY, null, .001f); }
        m.Box(Raw, new(.46f, .014f, .46f), new Vector3(0, .38f, 0), null, .002f); Things.Put(m, new(0, .39f, 0), .4f, q => Things.Basket(q, .19f, .15f)); for (int i = 0; i < 9; i++) Cake(fine, CakeAt(i));
    }, .6f);
    private static Vector3 CakeAt(int i) { float a = i * 2.4f, r = i == 8 ? 0 : .105f; return new(MathF.Cos(a) * r, i < 5 ? .455f : .515f, MathF.Sin(a) * r); }
    private static void Cake(Maker m, Vector3 at) => m.Turned(Rice, at, [new(0, -.024f), new(.042f, -.022f), new(.056f, -.004f), new(.050f, .016f), new(.026f, .027f), new(0, .029f)], new(1), 16);
    private static readonly House One = new("sarugami-cake", (m, _, _) => Cake(m, default), .1f), Bare = new("sarugami-stand", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Timber(Raw, new(-.17f, .19f, s * .16f), new(.17f, .19f, s * .16f), .36f, .012f, Vector3.UnitY, null, .001f); m.Timber(Raw, new(s * .16f, .19f, -.17f), new(s * .16f, .19f, .17f), .36f, .012f, Vector3.UnitY, null, .001f); } m.Box(Raw, new(.46f, .014f, .46f), new Vector3(0, .38f, 0), null, .002f);
    }, .6f), Wicker = new("sarugami-basket", (m, _, _) => Things.Basket(m, .19f, .15f), .3f);

    public static void Draw(Canvas canvas, Sarugami it)
    {
        it.Troop.Draw(canvas);
        for (int k = 0; k < it.Gifts.Count; k++)
        {
            var g = it.Gifts[k]; if (g.Fell < 0) { Stand.Draw(canvas, Matrix4x4.CreateRotationZ(g.Tips) * Matrix4x4.CreateRotationY(k * .7f) * Matrix4x4.CreateTranslation(g.At)); continue; }
            // The stand goes over, the basket rolls on, and the cakes roll out into the grass.
            float t = (g.Fell + canvas.Blend) / 60, over = MathF.Min(1, t / .42f), roll = 1 - MathF.Exp(-2.2f * t); over = over * over * (1 + .12f * MathF.Sin(MathF.Min(1, MathF.Max(0, t - .42f) * 4) * MathF.PI) * -1); var axis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, g.Way)); var tip = Matrix4x4.CreateFromAxisAngle(axis, over * MathF.PI / 2);
            Bare.Draw(canvas, Matrix4x4.CreateRotationY(k * .7f) * tip * Matrix4x4.CreateTranslation(g.At + new Vector3(0, .20f * MathF.Sin(over * MathF.PI / 2), 0)), moves: t < 1);
            Wicker.Draw(canvas, Matrix4x4.CreateFromAxisAngle(axis, MathF.PI / 2 * MathF.Min(1, t * 3) + 1.4f * roll) * Matrix4x4.CreateTranslation(Ground.On(g.At + g.Way * (.35f + .75f * roll)) + new Vector3(0, .19f + .22f * MathF.Max(0, 1 - t * 2.4f), 0)), moves: t < 2);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, wide = .25f + .5f * SeededNoise.At(i, k, 877); var side = Vector3.Cross(Vector3.UnitY, g.Way); var at = g.At + g.Way * (.4f + (1.0f + .8f * SeededNoise.At(i, k, 878)) * roll) + side * MathF.Sin(a) * wide * roll; One.Draw(canvas, Matrix4x4.CreateFromAxisAngle(axis, 6 * roll + i) * Matrix4x4.CreateTranslation(Ground.On(at) + new Vector3(0, .035f + .45f * MathF.Max(0, 1 - t * (2 + .1f * i)), 0)), moves: t < 2, copy: k * 9 + i); }
        }
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>How the tested player thinks: 0 bows and offends in turns, 1 only cuts, 2 only bows, 3 only offends.</summary>
    internal static int Mind;

    public static PlayerCommand Guide(ProjectGame w, Offering.Now n, Sarugami it, SeededRandom random, float skill)
    {
        var h = w.Hunter; if (n.Wait > 0) n.Wait--; float far = Far(it.Feet, h.Feet); PlayerCommand Press(PlayerButtons b, int wait = 24) { n.Wait = wait; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .18) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.14, .14), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Drift(Vector3 to, Vector3 eye, bool run = false) { to = Round(h.Feet, to); var way = Scale(Unit(Flat(to - h.Feet)), .98f); return Look(eye, new(MoveX: Dot(way, Right(h.Ahead)), MoveY: Dot(way, h.Ahead), Held: run ? Sprint : None)); }
        // The hall has a rail, and one leaves it as one came in, between the two middle posts.
        static Vector3 Round(Vector3 from, Vector3 to)
        {
            Vector3 a = from - Shrine.Middle, b = to - Shrine.Middle; static bool In(Vector3 p) => p.Y > -.2f && MathF.Abs(p.X) < Shrine.Long + .3f && MathF.Abs(p.Z) < Shrine.Deep + .3f; if (In(a) == In(b)) return to;
            float door = -Shrine.Deep; return In(a) ? MathF.Abs(a.X) > .9f && a.Z > door - .2f ? Shrine.On(0, door + 1.0f) : Shrine.On(0, door - 1.6f) : MathF.Abs(a.X) > .9f ? Shrine.On(0, door - 1.6f) : Shrine.On(0, door + 1.4f);
        }
        // It is over, and one looks at the face.
        if (it.Mood is Rite.Falls or Rite.Rises) return Look(it.Mood == Rite.Falls ? it.Feet + Scale(it.Ahead, 1.7f) + new Vector3(0, .4f, 0) : it.Head, default, .06);
        var low = it.Feet + new Vector3(0, 1.3f, 0);
        PlayerCommand Swing() { if (far > 1.55f) return Drift(it.Feet, low, far > 3); double side = n.Cuts % 2 == 0 ? .5 : -.5; if (h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4) { n.Cuts++; return Look(low, new(MoveX: side, Held: Fire, Pressed: Fire), .25); } return Look(low, default, .25); }
        if (it.Mood == Rite.Kneels)
        {
            if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); if (it.Ticks < 150) return Look(it.Heart, default, .06); if (far > 2.0f) return Drift(it.Feet, low);
            return n.Wish == Verdict.Bound ? Look(it.Heart, new(Held: Reload)) : Look(it.Heart, n.Wait > 0 ? default : Press(n.Wish == Verdict.Settled ? Interact : Fire));
        }
        if (it.Mood != n.Last) { n.Last = it.Mood; n.Answer = random.Value() < skill ? 1 : 0; n.Late = (int)((1 - skill) * 50 * random.Value()); }
        if (it.Open && Mind != 2) return it.Ticks > 8 + n.Late ? Swing() : Look(low, default);
        if (h.Act == Act.Held) return w.Tick % (int)(12 + 26 * (1 - skill)) == 0 ? new(Held: Fire, Pressed: Fire) : default;
        if (n.Answer == 1 && it.Mood == Rite.Spreads && it.Ticks < 48 && Repairs.Bare(w)) return Drift(it.Feet + 2.6f * Unit(Flat(Repairs.Mirror - it.Feet)), low, true);
        if (n.Answer == 1 && it.Mood == Rite.Spreads && it.Ticks is > 30 and < Sarugami.Opens + 14) return it.Ticks < 60 ? Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), low, true) : Look(low, new(MoveX: 1, Held: it.Ticks == 66 ? Jump : None, Pressed: it.Ticks == 66 ? Jump : None));
        // Blows: aside from the hand, low under the sleeve, away from the run.
        if (n.Answer == 1 && Mind != 3)
        {
            if (it.Mood == Rite.Palm && it.Ticks is > 46 and < 60) return Look(it.Heart, new(MoveX: 1, Held: it.Ticks == 48 ? Jump : None, Pressed: it.Ticks == 48 ? Jump : None));
            if (it.Mood == Rite.Sweeps && it.Ticks is > 24 and < 56) return Look(low, new(Held: Crouch)); if (it.Mood == Rite.Runs && it.Ticks is > 30 and < 80) return Look(low, new(MoveX: 1, Held: it.Ticks is 36 or 60 ? Jump : Sprint, Pressed: it.Ticks is 36 or 60 ? Jump : None));
        }
        PlayerCommand Bow() => far > 7.5f ? Drift(it.Feet, low) : Look(low, new(Held: Crouch));
        PlayerCommand Kick() { if (it.Gifts.Where(g => g.Fell < 0).OrderBy(g => Far(g.At, h.Feet)).FirstOrDefault() is not { } gift) return Look(low, default); var at = gift.At + new Vector3(0, .4f, 0); return Far(gift.At, h.Feet) > 1.25f ? Drift(gift.At, at, true) : Look(at, w.Offer?.Id.StartsWith("sarugami.gift") == true && n.Wait == 0 ? Press(Interact) : default, .3); }
        PlayerCommand Offend() { if (far > 8.5f) return Drift(it.Feet, low); if (n.Turned < 46) { n.Turned++; return Look(h.Eyes + Unit(Flat(h.Feet - it.Feet)), default, .3); } return Look(low, default, .3); }
        if (Mind == 1) return Swing(); if (Mind == 2) return n.Rest++ % 90 < 60 ? Bow() : Look(low, default); if (Mind == 3) { if (n.Turned >= 46 && Dot(Unit(Flat(it.Feet - h.Feet)), h.Ahead) > .6f) n.Turned = 0; return Offend(); }
        if (it.Holds) return Kick(); if (it.Mood is Rite.Takes) return Look(low, default);
        if (it.Dogward)
        {
            if (it.Mood is Rite.Reaches or Rite.Calls && it.Ticks > 24 + 2 * n.Late) return Offend(); n.Turned = 0; return Look(low, default);
        }
        n.Turned = 0;
        if (it.Mood is Rite.Regards or Rite.Comes && far > 3.2f && !Repairs.Bare(w) && !Favour.None) return Far(Shrine.On(0, 2.35f), h.Feet) > .5f && Far(Repairs.Mirror, h.Feet) > 1.6f ? Drift(Shrine.On(1.2f, 2.35f), Repairs.Mirror, true) : Look(Repairs.Mirror, w.Offer?.Id == "orchard.mirror" && n.Wait == 0 ? Press(Interact) : default, .3);
        // It looks at you and the dog has it a moment ago: a bow turns it round once more, and that makes it dizzy.
        if (it.Mood is Rite.Comes or Rite.Regards && (it.Ticks > 40 + n.Late && skill > .5f && it.SinceBite is > 40 and < 420 || h.Health < 40)) return Bow();
        return far < 2.4f ? Drift(h.Feet + Unit(Flat(h.Feet - it.Feet)), low) : Look(low, default);
    }
}
