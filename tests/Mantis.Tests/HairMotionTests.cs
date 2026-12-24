using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HairMotionTests
{
    private const float Skull = .1f;
    private static readonly HairStrand[] Strands = Comb(900);
    private static readonly HairDesign Design = new(HairStrands.Guides(Strands, 60, 12));

    // Shoulder-length hair: it leaves the skull, follows it down and then hangs.
    private static HairStrand[] Comb(int count)
    {
        var strands = new HairStrand[count];
        for (int i = 0; i < count; i++)
        {
            // An even spread over the skull, without the face.
            float y = 1 - .95f * (i + .5f) / count, around = i * 2.39996f;
            var n = new Vector3(MathF.Sqrt(1 - y * y) * MathF.Sin(around), y, MathF.Sqrt(1 - y * y) * MathF.Cos(around));
            if (n.Z > .5f) n.Z = -n.Z;
            var points = new Vector3[16];
            points[0] = n * Skull;
            var at = points[0];
            var out_ = Vector3.Normalize(new Vector3(n.X, 0, n.Z) + new Vector3(0, 0, -1e-4f));
            for (int k = 1; k < points.Length; k++)
            {
                var up = Vector3.Normalize(at);
                var down = -Vector3.UnitY + .3f * out_ * MathF.Max(0, up.Y);
                var way = at.Y > 0 ? Vector3.Normalize(down - up * Vector3.Dot(down, up) + (k == 1 ? .9f : .1f) * up) : -Vector3.UnitY;
                at += way * .02f;
                if (at.Y > 0 && at.Length() < Skull + .012f) at = Vector3.Normalize(at) * (Skull + .012f);
                points[k] = at;
            }
            strands[i] = new(points, .0004f);
        }
        return strands;
    }

    // The skull, the shoulders and the neck.
    private static (Vector3 From, Vector3 To, float Radius)[] Limbs(Vector3 head) =>
    [
        (head, head, Skull), (head - new Vector3(.12f, .24f, 0), head + new Vector3(.12f, -.24f, 0), .05f),
        (head - new Vector3(0, .1f, 0), head - new Vector3(0, .25f, 0), .05f),
    ];

    private static ClothCollider[] Body(Matrix4x4 head) => [.. Limbs(head.Translation).Select(l => ClothCollider.Capsule(l.From, l.To, l.Radius))];

    private static Matrix4x4 Turned(float yaw, Vector3 at = default) => Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at);
    private static Vector3[] Points(Hair hair, float blend = 1) => [.. Enumerable.Range(0, hair.Design.Points.Length).Select(i => hair.At(i, blend))];

    private static float Stretch(Hair hair)
    {
        float most = 0;
        for (int g = 0; g < hair.Design.Guides; g++)
            for (int k = 1, first = hair.Design.First(g); k < hair.Design.Guide(g).Length; k++)
                most = MathF.Max(most, MathF.Abs(Vector3.Distance(hair.At(first + k), hair.At(first + k - 1)) / Vector3.Distance(hair.Design.Points[first + k], hair.Design.Points[first + k - 1]) - 1));
        return most;
    }

    private static float Depth(Hair hair, Vector3 head)
    {
        float most = float.NegativeInfinity;
        for (int g = 0; g < hair.Design.Guides; g++)
            for (int k = 2, first = hair.Design.First(g); k < hair.Design.Guide(g).Length; k++)
                foreach (var (from, to, radius) in Limbs(head))
                {
                    var (p, along) = (hair.At(first + k), to - from);
                    float t = along == default ? 0 : Math.Clamp(Vector3.Dot(p - from, along) / along.LengthSquared(), 0, 1);
                    most = MathF.Max(most, radius - Vector3.Distance(p, from + along * t));
                }
        return most;
    }

    [Fact]
    public void CombedHairStaysInItsStyleForALongRest()
    {
        var hair = new Hair(Design);
        var head = Turned(.4f, new(3, 1.6f, -2));
        // Only the skull: the shoulders would push the style aside.
        for (int tick = 0; tick < 3600; tick++) hair.Step(head, null, [ClothCollider.Sphere(head.Translation, Skull)]);
        for (int i = 0; i < Design.Points.Length; i++)
        {
            Assert.InRange(Vector3.Distance(Vector3.Transform(Design.Points[i], head), hair.At(i)), 0, .004f);
            Assert.InRange(Vector3.Distance(hair.At(i, 0), hair.At(i)), 0, 2e-5f);
        }
    }

    [Fact]
    public void AFastTurnSwingsItWithoutPassingThroughTheBody()
    {
        var hair = new Hair(Design);
        var place = new Vector3(0, 1.6f, 0);
        float lag = 0;
        for (int tick = 0; tick < 900; tick++)
        {
            // Half a turn in a quarter of a second, and back again two seconds later.
            float t = Math.Clamp(tick % 240 % 120 / 15f, 0, 1), turned = t * t * (3 - 2 * t);
            var head = Turned(MathF.PI * (tick % 240 < 120 ? turned : 1 - turned), place);
            hair.Step(head, null, Body(head));
            Assert.InRange(Stretch(hair), 0, .06f);
            Assert.InRange(Depth(hair, place), -1, .002f);
            for (int g = 0; g < Design.Guides; g++)
            {
                Assert.Equal(0, Vector3.Distance(Vector3.Transform(Design.Guide(g)[0], head), hair.At(Design.First(g))), 5);
                int tip = Design.First(g) + Design.Guide(g).Length - 1;
                float off = Vector3.Distance(Vector3.Transform(Design.Points[tip], head), hair.At(tip));
                if (tick % 120 is > 5 and < 20) lag = MathF.Max(lag, off);
            }
            if (tick % 120 == 119) Assert.InRange(Enumerable.Range(0, Design.Points.Length).Max(i => Vector3.Distance(hair.At(i, 0), hair.At(i))) * 60, 0, .3f);
        }
        Assert.InRange(lag, .08f, .5f);
    }

    [Fact]
    public void LooseHairFallsWhenTheHeadHangsUpsideDown()
    {
        var hair = new Hair(Design, new() { Hold = 0, Stiffness = .05f });
        for (int tick = 0; tick < 600; tick++)
        {
            var head = Matrix4x4.CreateRotationX(MathF.PI * MathF.Min(1, tick / 60f)) * Matrix4x4.CreateTranslation(0, 1.6f, 0);
            hair.Step(head, null, [ClothCollider.Sphere(head.Translation, Skull)]);
        }
        int below = Enumerable.Range(0, Design.Guides).Count(g => hair.At(Design.First(g) + 11).Y < 1.6f - .1f);
        Assert.InRange(below, .95f * Design.Guides, Design.Guides);
        Assert.InRange(Stretch(hair), 0, .03f);
    }

    [Fact]
    public void ATeleportAndASuddenTurnCarryItAlong()
    {
        Hair Blown()
        {
            var hair = new Hair(Design);
            for (int tick = 0; tick < 90; tick++) hair.Step(Turned(0), WindField.Steady(new(4, 2), 1, tick / 60.0));
            return hair;
        }
        Hair stay = Blown(), jump = Blown(), told = Blown();
        var before = Points(stay);
        var far = Turned(2, new(64, 0, -32));
        told.Carry(far);
        // Still air, so that the wind of the new place does not matter. Gravity points along the turn.
        stay.Step(Turned(0));
        jump.Step(far);
        told.Step(far);
        for (int i = 0; i < before.Length; i++)
        {
            Assert.InRange(Vector3.Distance(Vector3.Transform(stay.At(i), far), jump.At(i)), 0, 3e-4f);
            Assert.InRange(Vector3.Distance(told.At(i), jump.At(i)), 0, 3e-4f);
            Assert.InRange(Vector3.Distance(Vector3.Transform(before[i], far), jump.At(i, 0)), 0, 3e-4f);
        }

        // The body that jumps along does not sweep through it.
        var worn = new Hair(Design);
        for (int tick = 0; tick < 120; tick++) worn.Step(Turned(0), null, Body(Turned(0)));
        var hung = Points(worn);
        // Half a turn, so that the shoulders lie as before.
        var near = Turned(MathF.PI, new(.2f, 0, .1f));
        for (int tick = 0; tick < 30; tick++)
        {
            worn.Step(near, null, Body(near));
            for (int i = 0; i < hung.Length; i++) Assert.InRange(Vector3.Distance(Vector3.Transform(hung[i], near), worn.At(i)), 0, .02f);
        }
    }

    [Fact]
    public void SavedHairContinuesAsIfItHadPlayedOn()
    {
        static void Play(Hair hair, int from, int to)
        {
            for (int tick = from; tick < to; tick++)
            {
                var head = Turned(MathF.Sin(tick * .2f), new(tick * .03f, 0, 0));
                hair.Simulate = tick is < 100 or > 150;
                hair.Step(head, WindField.Steady(new(3, 6), 1, tick / 60.0), Body(head));
            }
        }
        foreach (int stop in new[] { 60, 110, 145, 170 })
        {
            var played = new Hair(Design);
            Play(played, 0, stop);
            var loaded = new Hair(Design);
            loaded.Load(played.Save());
            Assert.Equal(played.Save(), loaded.Save());
            Assert.Equal(Points(played, .3f), Points(loaded, .3f));
            Play(played, stop, 220);
            Play(loaded, stop, 220);
            Assert.Equal(played.Save(), loaded.Save());
        }
        Assert.Throws<ArgumentException>(() => new Hair(Design).Load(new byte[28]));
        var other = new Hair(new([[default, new(0, 1, 0), new(0, 2, 0)]]));
        Assert.Throws<ArgumentException>(() => other.Load(new Hair(Design).Save()));
    }

    [Fact]
    public void FarHairFadesToItsStyleAndBackWithoutAPop()
    {
        var hair = new Hair(Design);
        Vector3[]? last = null;
        for (int tick = 0; tick < 300; tick++)
        {
            hair.Simulate = tick is < 100 or >= 200;
            hair.Step(Turned(0), WindField.Steady(new(5, 0), 1, tick / 60.0));
            if (tick is > 130 and < 200)
            {
                Assert.False(hair.Active);
                Assert.Equal(0, Vector3.Distance(Design.Points[11], hair.At(11)), 5);
            }
            var now = Points(hair);
            if (last != null) for (int i = 0; i < now.Length; i++) Assert.InRange(Vector3.Distance(last[i], now[i]), 0, .09f);
            last = now;
        }
        Assert.True(hair.Active);
    }

    [Fact]
    public void ItStaysTogetherInAStormAndRepeatsExactly()
    {
        Hair hair = new(Design, new() { Hold = 0, Stiffness = 0, Steps = 2 }), twin = new(Design, new() { Hold = 0, Stiffness = 0, Steps = 2 });
        for (int tick = 0; tick < 400; tick++)
        {
            var head = Turned(3 * MathF.Sin(tick * .3f), new(.3f * MathF.Sin(tick * .9f), 0, 0));
            var wind = WindField.Steady(new(60 * (tick % 80 < 40 ? 1 : -1), 40), 1, tick / 60.0);
            hair.Step(head, wind, Body(head));
            twin.Step(head, wind, Body(head));
            Assert.InRange(Stretch(hair), 0, 1);
        }
        Assert.Equal(hair.Save(), twin.Save());
    }

    [Fact]
    public void EachGuideCanGrowOnSkinOfItsOwn()
    {
        var hair = new Hair(Design);
        var skin = new Matrix4x4[Design.Guides];
        for (int tick = 0; tick < 30; tick++)
        {
            for (int g = 0; g < skin.Length; g++) skin[g] = Turned(0, new(0, 0, g * .01f * MathF.Min(1, tick / 20f)));
            hair.Step(skin);
        }
        for (int g = 0; g < skin.Length; g++) Assert.Equal(Vector3.Transform(Design.Guide(g)[0], skin[g]), hair.At(Design.First(g)));
        Assert.Throws<ArgumentException>(() => hair.Step(skin.AsSpan(1)));
    }

    [Fact]
    public void EveryStrandFollowsTheGuidesAroundIt()
    {
        var mesh = new HairMesh(Design, Strands, new PbrMaterial(new(.2f, .1f, .05f, 1), 0, .3f));
        var hair = new Hair(Design);
        hair.Reset(Matrix4x4.Identity);
        var drawn = mesh.Draw(hair).Mesh.Skin!;
        var rest = mesh.Rest.Vertices;
        for (int i = 0; i < rest.Length; i++) Assert.InRange(Vector3.Distance(rest[i].Position, drawn.Deformed()[i].Position), 0, 1e-5f);

        // After a turn that leaves the guides where they were combed, every hair has turned along.
        var head = Turned(1, new(5, 2, 0));
        hair.Reset(head);
        var turned = mesh.Draw(hair).Mesh.Skin!.Deformed();
        for (int i = 0; i < rest.Length; i++)
        {
            Assert.InRange(Vector3.Distance(Vector3.Transform(rest[i].Position, head), turned[i].Position), 0, 1e-5f);
            Assert.InRange(Vector3.Dot(Vector3.TransformNormal(rest[i].Normal, head), turned[i].Normal), .999f, 1.001f);
        }

        // In the wind the strands keep their roots, and nearly all pieces about their length.
        for (int tick = 0; tick < 90; tick++) hair.Step(head, WindField.Steady(new(6, 3), 1, tick / 60.0), Body(head));
        var blown = mesh.Draw(hair, .5f).Mesh.Skin!.Deformed();
        float moved = 0;
        int pieces = 0, off = 0;
        for (int i = 0; i < rest.Length; i += 3)
        {
            Vector3 Middle(Vertex[] v, int at) => (v[at].Position + v[at + 1].Position + v[at + 2].Position) / 3;
            if (rest[i].UV.Y == 0) Assert.InRange(Vector3.Distance(Vector3.Transform(Middle(rest, i), head), Middle(blown, i)), 0, 1e-4f);
            else
            {
                float length = Vector3.Distance(Middle(blown, i), Middle(blown, i - 3)) / Vector3.Distance(Middle(rest, i), Middle(rest, i - 3));
                Assert.InRange(length, .1f, 2.5f);
                pieces++;
                if (length is < .75f or > 1.25f) off++;
            }
            moved = MathF.Max(moved, Vector3.Distance(Vector3.Transform(Middle(rest, i), head), Middle(blown, i)));
        }
        Assert.InRange(off, 0, .02f * pieces);
        Assert.InRange(moved, .05f, .4f);

        var twin = mesh.Copy();
        Assert.Same(mesh.Rest, twin.Rest);
        Assert.NotSame(mesh.Mesh, twin.Mesh);
    }

    [Fact]
    public void GuidesAreSpreadOverTheHead()
    {
        var guides = HairStrands.Guides(Strands, 40, 9);
        Assert.Equal(40, guides.Length);
        Assert.All(guides, g => Assert.Equal(9, g.Length));
        float farthest = Strands.Max(s => guides.Min(g => Vector3.Distance(g[0], s.Points[0])));
        Assert.InRange(farthest, 0, .05f);
        Assert.Equal(5, HairStrands.Guides(Strands[..5], 40).Length);
    }

    [Fact]
    public void ItRejectsBrokenInput()
    {
        Assert.Throws<ArgumentException>(() => new HairDesign([]));
        Assert.Throws<ArgumentException>(() => new HairDesign([[default, Vector3.UnitY]]));
        Assert.Throws<ArgumentException>(() => new HairDesign([[default, Vector3.UnitY, Vector3.UnitY]]));
        Assert.Throws<ArgumentException>(() => new HairDesign([[default, Vector3.UnitY, new(float.NaN, 0, 0)]]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hair(Design, new() { Steps = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hair(Design, new() { Hold = float.NaN }));
        Assert.Throws<ArgumentException>(() => new Hair(Design).Step(Matrix4x4.CreateScale(2)));
        Assert.Throws<ArgumentException>(() => new Hair(Design).Step(Matrix4x4.CreateScale(-1, 1, 1)));
        Assert.Throws<ArgumentException>(() => new HairMesh(Design, Strands, default).Draw(new Hair(new([[default, Vector3.UnitY, 2 * Vector3.UnitY]]))));
    }
}
