using Mantis.Core;
using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    static readonly string[] Cameras = ["CHASE", "WIDE", "ROOF", "BONNET", "BUMPER", "COCKPIT", "ORBIT"];
    static readonly Vector4 Carbon = new(.014f, .018f, .022f, 1), Silver = new(.32f, .35f, .37f, 1),
        Cobalt = new(.008f, .055f, .32f, 1), Amber = new(.96f, .47f, .019f, 1), Green = new(.16f, .89f, .46f, 1);
    readonly Mesh trim = Paint(Solid.Box(Vector3.One)),
        boss = Paint(Solid.Cylinder(1, 1, 64)),
        dial = Paint(Solid.Torus(.046f, .005f, 72, 14)),
        pillar = Paint(Solid.Cylinder(.034f, 1.24f)),
        button = Paint(Solid.Sphere(1, 28, 16)),
        led = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .32f, Emissive: new(.18f, .24f, .21f))),
        surround = Paint(Solid.RoundedBox(new(.409f, .154f, .123f), .023f)),
        radio = Paint(Solid.RoundedBox(new(.325f, .207f, .154f), .014f));
    Mesh[] gloves = [];
    Mesh driverSleeve = null!, suit = null!;
    static Mesh DriverGlove(int side, SurfaceMaps? cloth)
    {
        // Bent fingers curl around the far side of the steering rim.
        Vector3 P(float x, float y, float z) => new(side * x, y, z);
        var palm = Sculpture.Capsule(P(.187f, .063f, .017f), P(.193f, .001f, .035f), .026f, .032f)
            .Join(Sculpture.Capsule(P(.192f, .03f, .036f), P(.209f, -.032f, .074f), .027f, .038f), .016f)
            .Join(Sculpture.Capsule(P(.173f, .011f, .039f), P(.14f, .052f, .026f), .019f, .014f), .012f)
            .Join(Sculpture.Capsule(P(.14f, .052f, .026f), P(.134f, .073f, .004f), .014f, .012f), .006f);
        for (int i = 0; i < 4; i++)
        {
            float y = .073f - i * .022f, x = Sqrt(.164f * .164f - y * y);
            float r = .0122f - i * .00045f;
            var finger = Sculpture.Capsule(P(x + .035f, y, .017f), P(x + .03f, y, -.022f), r + .004f, r)
                .Join(Sculpture.Capsule(P(x + .03f, y, -.022f), P(x - .012f, y, -.031f), r, r - .001f), .005f);
            palm = palm.Join(finger, .004f);
        }
        var shape = Solid.Sculpted(palm, 48).With(new(Vector4.One, 0, .78f, NormalScale: .26f));
        return Finishes.Apply(Geometry.RemoveDegenerateTriangles(shape), cloth, .38f);
    }

    Mesh dash = null!, rim = null!, navigator = null!, marque = null!, clockLabel = null!;
    Mesh[] digits = [];
    Batch[]? interior;
    readonly RenderTexture mirror = new(512, 128);
    Mesh rearGlass = null!, badge = null!, thumb = null!, wheelSpoke = null!;
    readonly Mesh seam = Paint(Solid.Capsule(.00095f, .006f, 8, 4));
    static Vertex Glass(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(u, v));
    void Instruments(Assets assets, SurfaceMaps? rubber)
    {
        if (interior != null) return;
        var font = assets.Font("race");
        rearGlass = new([Glass(-.136f,-.032f,1,1),Glass(.136f,-.032f,0,1),
            Glass(.136f,.032f,0,0),Glass(-.136f,.032f,1,0)], [0, 1, 2, 0, 2, 3])
        {
            Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.48f, .55f, .62f)),
            Maps = new SurfaceMaps(Emissive: new TextureMap(mirror.Image)),
            Uv1 = new Vector2[4]
        };
        dash = Finishes.Apply(Solid.RoundedBox(new(1.80f, .347f, .542f), .076f, 10).With(new(Vector4.One, .16f, .53f, NormalScale: .1f)), rubber, .72f);
        // Reuse the sampled glove surface. Reflection reverses winding.
        var rightGlove = DriverGlove(1, rubber);
        var flip = new Vector3(-1, 1, 1);
        var mirrored = rightGlove.Vertices.Select(v => v with { Position = v.Position * flip, Normal = v.Normal * flip }).ToArray();
        var winding = rightGlove.Indices.ToArray();
        for (int i = 0; i < winding.Length; i += 3) (winding[i], winding[i + 1]) = (winding[i + 1], winding[i]);
        gloves = [new Mesh(mirrored, winding) { Maps = rightGlove.Maps, Material = rightGlove.Material, Uv1 = rightGlove.Uv1 }, rightGlove];
        suit = Sleeve(rubber);
        driverSleeve = Finishes.Apply(Paint(Solid.Cylinder(1, 1, 40)), rubber, .78f);
        rim = SteeringRim(Finishes.Find(typeof(ProjectGame).Assembly, "rubber"));
        Mesh Label(string text, float size) => Solid.Text(text, font, size, .001f, true).With(
            new(Vector4.One, 0, .68f, Emissive: new(.22f, .23f, .21f)));
        digits = [.. "0123456789RN".Select(c => Label(c.ToString(), .047f))];
        navigator = Label("TRIP    /    KM", .018f);
        clockLabel = Label("SPEED         /     KM H", .012f);
        marque = Label("REDLINE     MOTORSPORT", .027f);

        badge = Label("RS", .026f);
        thumb = Finishes.Apply(Paint(Solid.RoundedBox(new(.046f, .083f, .034f), .016f, 8)), rubber, .52f);
        wheelSpoke = Finishes.Apply(Solid.RoundedBox(new(.041f, .135f, .015f), .007f, 8).With(new(Vector4.One, .61f, .43f, NormalScale: .08f)), rubber, .46f);
        // The dash, door cards, cage and navigator equipment share immutable batches.
        Dictionary<Mesh, List<Instance>> parts = [];
        void Part(Mesh mesh, Matrix4x4 model, Vector4 tint)
        {
            if (!parts.TryGetValue(mesh, out var list)) parts[mesh] = list = [];
            list.Add(new(model, tint));
        }
        void Box(float x, float y, float z, float w, float h, float d, Vector4 tint, float angle = 0) =>
            Part(trim, CreateScale(w, h, d) * CreateRotationZ(angle) * CreateTranslation(x, y, z), tint);
        void Disc(float x, float y, float z, float radius, float depth, Vector4 color) =>
            Part(boss, CreateScale(radius, depth, radius) * CreateRotationX(PI / 2) * CreateTranslation(x, y, z), color);
        var machined = Solid.Torus(.046f, .0022f, 88, 14).With(new(Vector4.One, .84f, .27f));
        var bezel = Solid.RoundedBox(new(.306f, .189f, .016f), .007f, 8).With(new(Vector4.One, .53f, .32f));
        Part(bezel, CreateTranslation(.062f, .933f, -.398f), Coal);
        var shelf = Finishes.Apply(Solid.RoundedBox(new(.339f, .021f, .163f), .009f, 7).With(new(Vector4.One, .17f, .42f, NormalScale: .16f)), rubber, .67f);
        Part(shelf, CreateRotationX(.053f) * CreateTranslation(.065f, 1.04f, -.457f), Coal);
        var dashRoll = Paint(Solid.Tube(Curve.Through([new(-.831f, .90f, -.405f), new(-.642f, .997f, -.415f), new(-.46f, .982f, -.46f), new(.075f, .99f, -.445f), new(.578f, .984f, -.418f), new(.828f, .90f, -.408f)]), .011f, sides: 20));
        Part(dashRoll, Identity, Carbon);
        Part(dashRoll, CreateScale(1, 1, .996f) * CreateTranslation(0, -.013f, 0), Coal);
        foreach (float x in new[] { -.465f, -.203f })
        {
            Part(machined, CreateRotationX(PI / 2) * CreateTranslation(x, 1.045f, -.486f), Silver);
            Disc(x, 1.045f, -.474f, .0028f, .005f, Amber);
        }
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 4; i++)
            {
                var fastener = CreateRotationX(.695f) * CreateTranslation(side * .688f, 1.035f + i * .103f, -.653f + i * .086f);
                Part(boss, CreateScale(.037f, .013f, .037f) * fastener, Coal);
                Part(boss, CreateScale(.038f, .0035f, .038f) * fastener, Silver);
            }
            for (int i = 0; i < 9; i++)
                Box(side * .617f, .991f, -.554f - i * .021f, .252f, .013f, .012f, Carbon);
        }
        Part(dash, CreateTranslation(0, .825f, -.689f), new(.072f, .084f, .095f, 1));
        // Curved instrument binnacle with a separate rolled edge, sun hood and stitched seam.
        var brow = Curve.Through([new(-.577f,.986f,-.521f),new(-.538f,1.093f,-.487f),
            new(-.476f,1.124f,-.479f),new(-.334f,1.13f,-.476f),new(-.192f,1.124f,-.479f),
            new(-.13f,1.093f,-.487f),new(-.091f,.986f,-.521f)]);
        Part(Finishes.Apply(Paint(Solid.Tube(brow, .013f, sides: 24)), rubber, .81f), Identity, Coal);
        Part(Paint(Solid.Tube(brow, .0021f, sides: 12)), CreateTranslation(0, .003f, .012f), Silver);
        for (int i = 0; i < 3; i++) Part(Paint(Solid.Tube(brow, .021f, sides: 16)), CreateTranslation(0, -.004f, -.027f - i * .036f), Carbon);
        for (int i = 0; i < 132; i++)
            Part(seam, CreateRotationZ(1.54f) * CreateTranslation(-.66f + i * .01f, .98f, -.44f), Amber);
        for (int i = 0; i < 2; i++)
        {
            var x = .299f + .131f * i;
            Disc(x, .921f, -.424f, .057f, .02f, Carbon);
            Part(dial, CreateScale(1.11f) * CreateRotationX(PI / 2) * CreateTranslation(x, .921f, -.409f), Silver);
            for (int j = -3; j <= 3; j++)
                Box(x, .921f + .012f * j, -.406f, 2 * Sqrt(.046f * .046f - .012f * .012f * j * j), .0045f, .012f, Coal);
            Box(x, .921f, -.395f, .025f, .008f, .017f, Silver);
        }
        Part(Label("FUEL     MAP      AUX      FAN      IGN      PUMP", .012f), CreateTranslation(.061f, .922f, -.382f), Snow);
        for (int i = 0; i < 2; i++)
            Part(Paint(Solid.Tube(Curve.Through([new(.187f+i*.014f,.94f,-.431f),new(.241f+i*.01f,.91f,-.38f),
                new(.22f+i*.015f,.829f,-.332f),new(.175f,.748f,-.372f)]), .004f)), Identity, i == 0 ? Carbon : Ember);
        Box(0, .891f, -1.392f, 1.77f, .061f, 1.18f, Cobalt);
        Box(0, .93f, -1.51f, .38f, .023f, .4f, Carbon);
        Box(0, 1.596f, -.24f, 1.79f, .168f, .405f, Carbon);
        Box(0, 1.47f, -.53f, .293f, .081f, .04f, Carbon);
        Box(0, 1.521f, -.56f, .027f, .097f, .03f, Carbon);
        Box(0, .963f, -.449f, 1.63f, .004f, .009f, Amber);
        Box(0, .946f, -.436f, 1.63f, .005f, .01f, Silver);
        Box(.429f, .81f, -.411f, .46f, .091f, .012f, Coal);
        Part(marque, CreateTranslation(.42f, .803f, -.403f), Snow);
        foreach (int side in new[] { -1, 1 })
        {
            Part(pillar, CreateRotationX(.72f) * CreateTranslation(.755f * side, 1.17f, -.53f), Carbon);
            Part(pillar, CreateRotationX(.695f) * CreateTranslation(.686f * side, 1.172f, -.54f), Cobalt);
            Part(pillar, CreateRotationZ(PI / 2) * CreateTranslation(side * .47f, 1.514f, -.242f), Carbon);
            Box(side * .805f, .708f, -.1f, .096f, .465f, 1.4f, Carbon);
            Box(side * .79f, .928f, -.14f, .115f, .031f, 1.36f, Coal);
            Box(side * .731f, .841f, -.116f, .021f, .037f, .23f, Amber);
            Box(side * .713f, .777f, -.158f, .029f, .14f, .04f, Carbon);
            Disc(side * .61f, .912f, -.418f, .058f, .019f, Carbon);
            Part(machined, CreateRotationX(PI / 2) * CreateTranslation(side * .61f, .912f, -.397f), Silver);
            for (int i = -3; i <= 3; i++)
                Box(side * .61f, .912f + i * .011f, -.401f, 2 * Sqrt(.045f * .045f - i * i * .011f * .011f), .0034f, .012f, Coal);
            Box(side * .61f, .912f, -.391f, .028f, .007f, .012f, Silver);
            for (int i = 0; i < 5; i++) Box(side * .42f, .929f, -1.169f - i * .063f, .215f, .018f, .038f, Carbon);
        }
        // Driver display sits behind the moving wheel. Two outer gauges
        // use independently driven needles for revs and turbo pressure.
        Part(surround, CreateTranslation(-.334f, 1.043f, -.572f), Coal);
        Box(-.334f, 1.045f, -.507f, .383f, .118f, .008f, Carbon);
        Part(clockLabel, CreateTranslation(-.334f, 1.006f, -.497f), Snow);
        foreach (float x in new[] { -.465f, -.203f })
        {
            Disc(x, 1.045f, -.498f, .046f, .006f, Coal);
            Part(dial, CreateRotationX(PI / 2) * CreateTranslation(x, 1.045f, -.493f), Silver);
            for (int i = 0; i < 8; i++)
            {
                float a = -2.31f + .64f * i;
                Part(digits[i + 1], CreateScale(.218f) * CreateTranslation(x + .027f * Sin(a), 1.041f + .027f * Cos(a), -.49f), i > 5 ? Ember : Snow);
            }
            for (int j = 0; j < 23; j++)
            {
                float angle = -2.37f + j * .215f;
                Box(x + .036f * Sin(angle), 1.045f + .036f * Cos(angle), -.49f, .0017f, j % 2 == 0 ? .008f : .004f, .002f, j > 18 ? Ember : Snow, -angle);
            }
            Disc(x, 1.045f, -.48f, .005f, .007f, Silver);
        }
        Part(radio, CreateTranslation(.062f, .934f, -.476f), Carbon);
        Box(.062f, .98f, -.397f, .306f, .092f, .008f, Carbon);
        Part(navigator, CreateTranslation(.061f, 1.004f, -.39f), Snow);
        for (int i = 0; i < 6; i++)
        {
            float x = -.057f + .047f * i;
            Disc(x, .899f, -.388f, .0185f, .007f, Carbon);
            Part(machined, CreateScale(.365f) * CreateRotationX(PI / 2) * CreateTranslation(x, .899f, -.381f), Silver);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Tau / 8;
                Box(x + .014f * Cos(a), .899f + .014f * Sin(a), -.377f, .0036f, .0013f, .003f, Silver, a);
            }
            Disc(x, .899f, -.378f, .011f, .021f, i == 0 ? Ember : Carbon);
            Box(x, .906f, -.366f, .002f, .008f, .002f, Snow);
            Box(x, .861f, -.386f, .021f, .014f, .014f, i % 3 == 0 ? Ember : Silver);
        }
        for (int i = 0; i < 4; i++) Disc(-.086f + .293f * (i % 2), .841f + .183f * (i / 2), -.392f, .004f, .006f, Silver);
        Part(button, CreateScale(.041f, .053f, .041f) * CreateTranslation(-.019f, .857f, -.172f), Carbon);
        Part(boss, CreateScale(.016f, .211f, .016f) * CreateTranslation(-.019f, .728f, -.172f), Silver);
        interior = [.. parts.Select(p => new Batch(p.Key, [.. p.Value]))];
    }

    void Cockpit(Scene scene, Matrix4x4 frame)
    {
        Windscreen(scene, frame);
        var rear = Vector3.Transform(new Vector3(0, 1.36f, 2.19f), frame);
        var look = Vector3.TransformNormal(new Vector3(0, -.058f, 1), frame);
        scene.Views.Add(new CameraView(mirror, CreateLookAt(rear, rear + look, Vector3.TransformNormal(Vector3.UnitY, frame)) *
            CreatePerspectiveFieldOfView(.426f, 4, .085f, 275), rear));
        scene.Add(rearGlass, CreateTranslation(0, 1.47f, -.507f) * frame, Vector4.One);
        foreach (var part in interior!)
        {
            Instance[] instances = new Instance[part.Instances.Length];
            for (int i = 0; i < instances.Length; i++)
            {
                var src = part.Instances[i];
                instances[i] = new(src.Model * frame, src.Color);
            }
            if (car.Coupe) for (int i = 0; i < instances.Length; i++) if (instances[i].Color == Cobalt) instances[i] = instances[i] with { Color = new Vector4(.59f, .009f, .004f, 1) };
            scene.Batches.Add(new(part.Mesh, instances));
        }
        void Bar(Vector3 size, Vector3 p, Vector4 tint, Matrix4x4 parent) =>
            scene.Add(trim, CreateScale(size) * CreateTranslation(p) * parent, tint);
        void Needle(float x, float level) => Bar(new(.0028f, .035f, .002f), new(0, .016f, 0), Ember,
            CreateRotationZ(2.37f - 4.74f * level) * CreateTranslation(x, 1.045f, -.485f) * frame);
        Needle(-.465f, car.Rpm / 8500);
        Needle(-.203f, Math.Clamp(.16f + car.Accel * .093f + car.Rpm / 32000, 0, 1));
        void Digit(int n, float x, float y, float z, float scale, Vector4 tint) =>
            scene.Add(digits[n], CreateScale(scale) * CreateTranslation(x, y, z) * frame, tint);
        int speed = (int)Round(Abs(car.Speed) * 3.6f), metres = (int)Max(car.S, 0);
        for (int i = 0; i < 3; i++, speed /= 10) Digit(speed % 10, -.328f - i * .029f, 1.034f, -.498f, .87f, Snow);
        Digit(car.Speed < -.1f ? 10 : car.Gear == 0 ? 11 : car.Gear, -.286f, 1.025f, -.498f, 1.39f, Amber);
        for (int i = 0; i < 4; i++, metres /= 10) Digit(metres % 10, .133f - .045f * i, .952f, -.39f, 1.29f, Green);
        Bar(new(.006f, .006f, .005f), new(.019f, .953f, -.389f), Green, frame);
        for (int i = 0; i < 15; i++)
            scene.Add(led, CreateScale(.012f, .007f, .005f) * CreateTranslation(-.443f + .0156f * i, 1.109f, -.498f) * frame,
                car.Rpm > i * 530 ? i < 9 ? Green : i < 12 ? Amber : Ember : Coal);
        var steering = CreateRotationZ(-car.WheelAngle * 5.4f) * CreateRotationX(-.27f) * CreateTranslation(-.334f, 1.003f, -.295f) * frame;
        scene.Add(rim, steering, Vector4.One);
        Instance[] stitches = new Instance[120];
        for (int i = 0; i < stitches.Length; i++)
            stitches[i] = new(CreateRotationZ(1.22f) * CreateTranslation(0, .154f, .016f) * CreateRotationZ(i * Tau / 120) * steering, car.Coupe ? Ember : Amber);
        scene.Batches.Add(new(seam, stitches));
        scene.Add(dial, CreateScale(.75f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .027f) * steering, Silver);
        scene.Add(badge, CreateTranslation(0, -.009f, .030f) * steering, Amber);
        scene.Add(boss, CreateScale(.055f, .052f, .055f) * CreateRotationX(PI / 2) * steering, Coal);
        for (int i = 0; i < 3; i++)
        {
            var spoke = CreateRotationZ((i - 1) * PI / 2) * steering;
            scene.Add(wheelSpoke, CreateTranslation(0, -.098f, 0) * spoke, Silver);
            Bar(new(.024f, .071f, .013f), new(0, -.099f, 0), Carbon, spoke);
        }
        for (int i = 0; i < 6; i++) scene.Add(button, CreateScale(.004f) * CreateRotationZ(i * PI / 3) * CreateTranslation(.042f * Sin(i * PI / 3), .042f * Cos(i * PI / 3), .027f) * steering, Silver);
        foreach (int side in new[] { -1, 1 })
        {
            scene.Add(gloves[(side + 1) / 2], steering, new(.044f, .052f, .074f, 1));
            var wrist = Vector3.Transform(new Vector3(side * .209f, -.032f, .074f), steering);
            var elbow = Vector3.Transform(new Vector3(-.334f + side * .256f, .721f, .196f), frame);
            var dir = Vector3.Normalize(elbow - wrist);
            var right = Vector3.Normalize(Vector3.Cross(dir, Vector3.TransformNormal(Vector3.UnitY, frame)));
            var z = Vector3.Cross(right, dir);
            var axis = new Matrix4x4(right.X, right.Y, right.Z, 0, dir.X, dir.Y, dir.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
            float length = Vector3.Distance(wrist, elbow);
            void Cuff(float r, float offset, float width, Vector4 color) =>
                scene.Add(driverSleeve, CreateScale(r, width, r) * axis * CreateTranslation(wrist + offset * dir), color);
            scene.Add(suit, CreateScale(.061f, length - .055f, .061f) * axis * CreateTranslation(wrist + dir * (length * .5f + .0275f)), new(.042f, .047f, .057f, 1));
            Cuff(.041f, .034f, .081f, car.Coupe ? new(.36f, .022f, .009f, 1) : Cobalt);
            Cuff(.042f, .015f, .004f, Snow);
            Cuff(.043f, .07f, .017f, Coal);
            Cuff(.0435f, .057f, .004f, Amber);
            for (int i = 0; i < 3; i++)
                scene.Add(button, CreateScale(.017f, .003f, .004f) * CreateRotationZ(-side * .46f) * CreateTranslation(side * (.188f + i * .002f), .004f - i * .009f, .061f + i * .008f) * steering, i == 0 ? Amber : Snow);
            scene.Add(thumb, CreateTranslation(side * .115f, .01f, .005f) * steering, Coal);
            scene.Add(button, CreateScale(.021f, .048f, .022f) * CreateRotationZ(-side * .46f) * CreateTranslation(side * .139f, .062f, 0) * steering, Carbon);
            scene.Add(button, CreateScale(.011f, .011f, .006f) * CreateTranslation(side * .115f, .032f, .022f) * steering, side < 0 ? Ember : Green);
            scene.Add(button, CreateScale(.009f, .009f, .006f) * CreateTranslation(side * .115f, .003f, .022f) * steering, Amber);
        }

    }
}
