using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ClothTests
{
    private static readonly ClothDesign Sheet = ClothDesign.Sheet(1.5f, 1, 15, 10);
    private static float Pole(Vector3 p) => p.X == 0 ? 0 : float.PositiveInfinity;

    private static Vector3[] Place(ClothDesign design, Matrix4x4 at)
    {
        var targets = new Vector3[design.Points.Length];
        design.Place(at, targets);
        return targets;
    }

    private static Vector3[] Points(Cloth cloth, float blend = 1) => [.. Enumerable.Range(0, cloth.Design.Points.Length).Select(i => cloth.At(i, blend))];

    // How long the edges of the triangles are against the cut, at the given share of them.
    private static float Stretch(Cloth cloth, float share = 1)
    {
        var edges = new List<float>();
        var points = cloth.Design.Points;
        var triangles = cloth.Design.Triangles;
        for (int i = 0; i < triangles.Length; i++)
        {
            int a = triangles[i], b = triangles[i - i % 3 + (i + 1) % 3];
            edges.Add(Vector3.Distance(cloth.At(a), cloth.At(b)) / Vector3.Distance(points[a], points[b]));
        }
        edges.Sort();
        return edges[(int)(share * (edges.Count - 1))];
    }

    [Fact]
    public void AFlagHangsInStillAirAndStreamsInTheWind()
    {
        var targets = Place(Sheet, Matrix4x4.CreateTranslation(3, 5, -2));
        var cloth = new Cloth(Sheet, Pole, new() { Weight = .12f });
        for (int tick = 0; tick < 600; tick++) cloth.Step(targets);
        const int Tip = 15;
        Assert.InRange(cloth.At(Tip).Y, 3, 4);
        Assert.InRange(Vector3.Distance(cloth.At(Tip), new(3, cloth.At(Tip).Y, -2)), 0, .7f);
        Assert.InRange(Stretch(cloth, .95f), .98f, 1.08f);
        Assert.InRange(Stretch(cloth), 1, 1.2f);

        // The gusts blow toward -Z, so the flag turns there and keeps waving.
        float low = float.MaxValue, high = float.MinValue;
        for (int tick = 0; tick < 600; tick++)
        {
            cloth.Step(targets, WindField.Steady(new(0, -9), 1, tick / 60.0, 4));
            for (int i = 0; i < targets.Length; i += 16) Assert.Equal(targets[i], cloth.At(i));
            if (tick < 200) continue;
            var tip = cloth.At(Tip) - targets[0];
            Assert.InRange(tip.Z, -1.52f, -.9f);
            Assert.InRange(Stretch(cloth, .95f), .98f, 1.08f);
            Assert.InRange(Stretch(cloth), 1, 1.2f);
            (low, high) = (MathF.Min(low, tip.X), MathF.Max(high, tip.X));
        }
        Assert.InRange(high - low, .1f, 2.5f);
    }

    [Fact]
    public void ItLiesOnWhatItFallsOnAndMovesWithIt()
    {
        var design = ClothDesign.Sheet(2, 2, 24, 24);
        var flat = Place(design, Matrix4x4.CreateTranslation(-1, 1, 0) * Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 2, 0));
        ClothCollider[] Things(float shift) =>
        [
            ClothCollider.Plane(default, Vector3.UnitY),
            ClothCollider.Box(new(shift, .5f, 0), new(.4f, .5f, .4f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f)),
            ClothCollider.Sphere(new(shift, 1.1f, 0), .3f),
        ];
        var cloth = new Cloth(design, _ => float.PositiveInfinity);
        for (int tick = 0; tick < 400; tick++) cloth.Step(flat, null, Things(0));
        void Clear(float shift)
        {
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.4f);
            foreach (var p in Points(cloth))
            {
                Assert.True(p.Y > .015f, $"{p} is in the ground");
                Assert.True(Vector3.Distance(p, new(shift, 1.1f, 0)) > .31f, $"{p} is in the ball");
                var local = Vector3.Transform(p - new Vector3(shift, .5f, 0), turn);
                Assert.False(MathF.Abs(local.X) < .41f && MathF.Abs(local.Y) < .51f && MathF.Abs(local.Z) < .41f, $"{p} is in the box");
            }
        }
        Clear(0);
        var middle = cloth.At(12 * 25 + 12);
        Assert.InRange(middle.Y, 1.41f, 1.5f);
        // Friction takes it along when the box starts to move.
        for (int tick = 1; tick <= 60; tick++) cloth.Step(flat, null, Things(tick / 120f));
        Clear(.5f);
        Assert.InRange(cloth.At(12 * 25 + 12).X - middle.X, .35f, .6f);
    }

    [Fact]
    public void ATeleportKeepsTheFoldsAndAPauseChangesNothing()
    {
        Cloth Blown(out Vector3[] targets)
        {
            var cloth = new Cloth(Sheet, Pole);
            targets = Place(Sheet, Matrix4x4.Identity);
            for (int tick = 0; tick < 120; tick++) cloth.Step(targets, WindField.Steady(new(5, 3), 1, tick / 60.0));
            return cloth;
        }
        var stay = Blown(out var here);
        var jump = Blown(out _);
        var turned = Blown(out _);
        var before = Points(stay);
        Assert.Equal(before, Points(stay));

        // A jump is noticed. A turn has to be announced. Neither may stretch, whip or sweep across the frame.
        var there = Matrix4x4.CreateTranslation(64, 0, -32);
        var around = Matrix4x4.CreateRotationY(2) * there;
        turned.Carry(around);
        stay.Step(here);
        jump.Step(Place(Sheet, there));
        turned.Step(Place(Sheet, around));
        for (int i = 0; i < before.Length; i++)
        {
            Assert.Equal(0, Vector3.Distance(stay.At(i) + new Vector3(64, 0, -32), jump.At(i)), 3);
            Assert.Equal(0, Vector3.Distance(Vector3.Transform(stay.At(i), around), turned.At(i)), 3);
            Assert.Equal(0, Vector3.Distance(Vector3.Transform(before[i], around), turned.At(i, 0)), 3);
        }
        Assert.Throws<ArgumentException>(() => stay.Carry(Matrix4x4.CreateScale(2)));
    }

    [Fact]
    public void ASavedClothContinuesAsIfItHadPlayedOn()
    {
        ClothCollider[] Leg(int tick) => [ClothCollider.Capsule(new(.4f, 0, .1f), new(.4f + .1f * MathF.Sin(tick * .1f), -1, .1f), .1f, .06f)];
        void Play(Cloth cloth, int from, int to)
        {
            for (int tick = from; tick < to; tick++)
            {
                cloth.Simulate = tick is < 100 or > 150;
                cloth.Step(Place(Sheet, Matrix4x4.CreateTranslation(tick * .02f, 0, 0)), WindField.Steady(new(3, 6), 1, tick / 60.0), Leg(tick));
            }
        }
        var played = new Cloth(Sheet, Pole);
        Play(played, 0, 40);
        foreach (int stop in new[] { 110, 145, 170 })
        {
            var again = new Cloth(Sheet, Pole);
            Play(again, 0, stop);
            var loaded = new Cloth(Sheet, Pole);
            loaded.Load(again.Save());
            Assert.Equal(again.Save(), loaded.Save());
            Play(again, stop, 200);
            Play(loaded, stop, 200);
            Assert.Equal(Points(again), Points(loaded));
            Assert.Equal(Points(again, .3f), Points(loaded, .3f));
        }
        Assert.Throws<ArgumentException>(() => played.Load(new byte[24]));
        Assert.Throws<ArgumentException>(() => new Cloth(ClothDesign.Sheet(1, 1, 2, 2), Pole).Load(played.Save()));
    }

    [Fact]
    public void FarClothFadesToItsTargetsAndBackWithoutAPop()
    {
        var mesh = ClothMesh.Sheet(1.5f, 1, 15, 10);
        var cloth = new Cloth(mesh.Design, Pole);
        var targets = new Vector3[mesh.Design.Points.Length];
        var last = new Vector3[targets.Length];
        for (int tick = 0; tick < 400; tick++)
        {
            var wind = WindField.Steady(new(8, 0), 1, tick / 60.0);
            mesh.FlagTargets(new(2, 4, 1), wind, 1.2f, tick / 60f, targets);
            cloth.Simulate = tick is < 150 or >= 250;
            // The game draws a stand-in from here on, until the cloth comes back.
            if (tick is > 200 and < 250)
            {
                Assert.False(cloth.Active);
                continue;
            }
            cloth.Step(targets, wind);
            if (tick is > 180 and <= 200) Assert.Equal(targets, Points(cloth));
            if (tick == 250)
                for (int i = 0; i < last.Length; i++) Assert.InRange(Vector3.Distance(targets[i], cloth.At(i, 0)), 0, .01f);
            else if (tick > 60)
                for (int i = 0; i < last.Length; i++) Assert.InRange(Vector3.Distance(last[i], cloth.At(i)), 0, .3f);
            last = Points(cloth);
        }
        Assert.True(cloth.Active);
    }

    [Fact]
    public void ACoatKeepsWithinItsSlackOfARunningBody()
    {
        // An open tube around a bone that swings while the body runs and turns.
        const int Around = 16, Down = 10;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int y = 0; y <= Down; y++)
            for (int a = 0; a <= Around; a++)
            {
                // The last column repeats the first one with other texture coordinates, as an exporter splits a seam.
                var (sin, cos) = MathF.SinCos(a % Around * MathF.Tau / Around);
                float wide = .2f + .02f * y;
                vertices.Add(new(new(cos * wide, 1.4f - .1f * y, sin * wide), new(cos, 0, sin), Vector4.One, new(a / (float)Around, y / (float)Down)));
                if (y == Down || a == Around) continue;
                uint i = (uint)(y * (Around + 1) + a);
                indices.AddRange([i, i + 1, i + Around + 1, i + 1, i + Around + 2, i + Around + 1]);
            }
        var source = new Mesh([.. vertices], [.. indices]);
        var weights = new SkinWeights[vertices.Count];
        Array.Fill(weights, new(0, 0, 0, 0, Vector4.UnitX));
        var model = new SkinnedModel(source, [new("hips", -1, new(0, 1, 0), Quaternion.Identity, Vector3.One)], [0], [Matrix4x4.CreateTranslation(0, -1, 0)], weights, []);
        var mesh = new ClothMesh(source, .01f);
        Assert.Equal(Around * (Down + 1), mesh.Design.Points.Length);
        Assert.Equal(2 * vertices.Count, mesh.Mesh.Vertices.Length);

        float Slack(Vector3 p) => MathF.Max(0, 1.2f - p.Y) * .4f;
        var cloth = new Cloth(mesh.Design, Slack);
        var poses = new[] { model.CreatePose(), model.CreatePose(SkinningMode.Gpu) };
        var targets = new Vector3[2][];
        for (int tick = 0; tick < 300; tick++)
        {
            var hips = model.Bones[0] with { Rotation = Quaternion.CreateFromYawPitchRoll(0, .3f * MathF.Sin(tick * .3f), .1f) };
            var place = Matrix4x4.CreateRotationY(tick * .05f) * Matrix4x4.CreateTranslation(tick * .1f, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                poses[k].SetLocal([hips]);
                mesh.Targets(poses[k].Mesh, place, targets[k] = new Vector3[mesh.Design.Points.Length]);
            }
            Assert.Equal(targets[0], targets[1]);
            var body = Vector3.Transform(new(0, .8f, 0), place);
            cloth.Step(targets[0], WindField.Steady(new(-4, 6), 1, tick / 60.0), [ClothCollider.Capsule(body, body + new Vector3(0, .4f, 0), .12f)]);
            for (int i = 0; i < targets[0].Length; i++)
                Assert.InRange(Vector3.Distance(cloth.At(i), targets[0][i]), 0, Slack(mesh.Design.Points[i]) + .13f);
        }
        // Both ends of the seam follow the same point.
        var drawn = mesh.Draw(cloth).Mesh.Vertices;
        for (int y = 0; y <= Down; y++) Assert.Equal(drawn[y * (Around + 1)].Position, drawn[y * (Around + 1) + Around].Position);
        Assert.Equal(-drawn[0].Normal, drawn[vertices.Count].Normal);
        Assert.Equal(.01f, Vector3.Distance(drawn[30].Position, drawn[30 + vertices.Count].Position), 4);
        var twin = mesh.Copy();
        Assert.Same(mesh.Mesh.Indices, twin.Mesh.Indices);
        Assert.NotSame(mesh.Mesh.Vertices, twin.Mesh.Vertices);
    }

    [Fact]
    public void ThickClothStopsSwingingAndStillKeepsUpWithItsWearer()
    {
        static float Hem(Cloth cloth) => Enumerable.Range(160, 16).Average(i => cloth.At(i).Z);
        static float Top(Vector3 p) => p.Y == 0 ? 0 : float.PositiveInfinity;
        (float Swing, float Trail) Walk(float settling)
        {
            var cloth = new Cloth(Sheet, Top, new() { Settling = settling });
            float z = 0;
            Vector3[] At() => Place(Sheet, Matrix4x4.CreateTranslation(0, 3, z));
            for (int tick = 0; tick < 240; tick++) { z += 3 / 60f; cloth.Step(At()); }
            float trail = z - Hem(cloth), swing = 0;
            // The wearer stops at once. Two seconds later the cloth should hang still.
            for (int tick = 0; tick < 240; tick++)
            {
                cloth.Step(At());
                if (tick >= 120) swing = MathF.Max(swing, MathF.Abs(Hem(cloth) - z));
            }
            return (swing, trail);
        }
        var (free, streams) = Walk(0);
        var (thick, trail) = Walk(4);
        Assert.InRange(thick, 0, .05f);
        Assert.True(thick < free / 3, $"{thick} against {free}");
        // The air alone holds it back, and settling does not add to that.
        Assert.InRange(trail, -.05f, streams + .05f);
    }

    [Fact]
    public void HeavyClothStaysDownWhenItsWearerDropsAndTrailsAsFar()
    {
        static float Hem(Cloth cloth, Func<Vector3, float> of) => Enumerable.Range(160, 16).Average(i => of(cloth.At(i)));
        static float Top(Vector3 p) => p.Y == 0 ? 0 : float.PositiveInfinity;
        (float Rise, float Trail) Drop(float sinking)
        {
            var cloth = new Cloth(Sheet, Top, new() { Settling = 4, Sinking = sinking });
            float y = 5, z = 0, rise = 0;
            void Tick(float climb) { y += climb / 60; z += 3 / 60f; cloth.Step(Place(Sheet, Matrix4x4.CreateTranslation(0, y, z))); }
            for (int tick = 0; tick < 240; tick++) Tick(0);
            float rest = Hem(cloth, p => p.Y) - y, trail = z - Hem(cloth, p => p.Z);
            for (int tick = 0; tick < 60; tick++) { Tick(tick < 20 ? -6 : 0); rise = MathF.Max(rise, Hem(cloth, p => p.Y) - y - rest); }
            return (rise, trail);
        }
        var (flies, streams) = Drop(0);
        var (stays, trails) = Drop(25);
        Assert.True(flies > .3f, $"{flies}");
        Assert.True(stays < flies / 2, $"{stays} against {flies}");
        Assert.InRange(trails, streams - .1f, streams + .1f);
    }

    [Fact]
    public void LeavingOutFarCollidersNeverChangesTheResult()
    {
        // The solver leaves out far limbs among the first 64 colliders and always asks the ones after them.
        var far = Enumerable.Repeat(ClothCollider.Sphere(new(0, -900, 0), .1f), 64).ToArray();
        var cloth = new Cloth(Sheet, Pole, new() { Weight = .2f });
        var asked = new Cloth(Sheet, Pole, new() { Weight = .2f });
        for (int tick = 0; tick < 400; tick++)
        {
            // Twelve limbs whirl through the cloth, change their thickness and jump now and then.
            var limbs = new ClothCollider[12];
            for (int k = 0; k < limbs.Length; k++)
            {
                var (sin, cos) = MathF.SinCos(tick * (.05f + .03f * k) + k + (tick / 97) * 2);
                var from = new Vector3(.75f + .7f * cos, -.5f + .06f * k, .6f * sin);
                limbs[k] = ClothCollider.Capsule(from, from + new Vector3(.3f * sin, -.4f, .3f * cos), .05f + .04f * MathF.Abs(sin), .06f);
            }
            var place = Matrix4x4.CreateRotationY(.4f * MathF.Sin(tick * .13f));
            var wind = WindField.Steady(new(4, 9), 1, tick / 60.0);
            cloth.Step(Place(Sheet, place), wind, limbs);
            asked.Step(Place(Sheet, place), wind, [.. far, .. limbs]);
            Assert.Equal(Points(asked), Points(cloth));
        }
    }

    [Fact]
    public void LightClothStaysTogetherInAStormAndRepeatsExactly()
    {
        var cloth = new Cloth(Sheet, Pole, new() { Weight = .03f, Steps = 2 });
        var twin = new Cloth(Sheet, Pole, new() { Weight = .03f, Steps = 2 });
        for (int tick = 0; tick < 300; tick++)
        {
            // The pole whips about in a hurricane.
            var place = Matrix4x4.CreateRotationZ(MathF.Sin(tick * .7f)) * Matrix4x4.CreateTranslation(.5f * MathF.Sin(tick * .9f), 0, 0);
            var wind = WindField.Steady(new(60 * (tick % 80 < 40 ? 1 : -1), 40), 1, tick / 60.0);
            cloth.Step(Place(Sheet, place), wind);
            twin.Step(Place(Sheet, place), wind);
            foreach (var p in Points(cloth)) Assert.InRange(Vector3.Distance(p, cloth.At(0)), 0, 3);
        }
        Assert.Equal(cloth.Save(), twin.Save());
        Assert.InRange(Stretch(cloth), 0, 2);
    }

    [Fact]
    public void ItRejectsBrokenInput()
    {
        Assert.Throws<ArgumentException>(() => new ClothDesign([default, default, new(1, 0, 0)], [0, 1, 2]));
        Assert.Throws<ArgumentException>(() => new ClothDesign([default, new(0, 1, 0), new(1, 0, 0)], [0, 1, 3]));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClothDesign.Sheet(1, 1, 100, 100));
        Assert.Throws<ArgumentException>(() => new Cloth(Sheet, _ => -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Cloth(Sheet, Pole, new() { Steps = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Cloth(Sheet, Pole, new() { Weight = float.NaN }));
        Assert.Throws<ArgumentException>(() => new Cloth(Sheet, Pole).Step(new Vector3[3]));
        var bad = Place(Sheet, Matrix4x4.Identity);
        bad[5].X = float.NaN;
        Assert.Throws<ArgumentException>(() => new Cloth(Sheet, Pole).Step(bad));
        Assert.Throws<ArgumentException>(() => ClothCollider.Plane(default, default));
        Assert.Throws<ArgumentException>(() => new ClothMesh(Geometry.Cube).Draw(new(Sheet, Pole)));
    }
}
