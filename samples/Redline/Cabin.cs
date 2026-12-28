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
        boss = Paint(Solid.Cylinder(1, 1, 40)),
        dial = Solid.Torus(.046f, .0043f, 48, 8).With(new(Vector4.One, .61f, .38f)),
        pillar = Paint(Solid.Cylinder(.031f, 1.24f, 20)),
        button = Paint(Solid.Sphere(1, 16, 8)),
        surround = Paint(Solid.RoundedBox(new(.365f, .143f, .123f), .029f)),
        radio = Paint(Solid.RoundedBox(new(.325f, .207f, .154f), .014f));
    readonly InstanceBatcher pieces = new();
    Mesh driverSleeve = null!, suit = null!, gt = null!, badge = null!;
    readonly RenderTexture mirror = new(512, 128);
    Batch[]? interior;
    Batch[] controls = [];

    // Work in the driver's local frame. Limit travel to a few centimetres
    // and interpolate the previous physics sample, even above 60 Hz.
    static Vector3 DriverEye(Car before, Car current, float blend)
    {
        float Travel(float a, float b, float scale) => Math.Clamp(float.Lerp(a, b, blend) * scale, -.022f, .022f);
        float shock = .018f * float.Lerp(before.Impact, current.Impact, blend);
        return new(-.334f - Travel(before.SideForce, current.SideForce, .0021f),
            1.267f - Travel(before.HeaveRate, current.HeaveRate, .006f) - shock,
            .274f + Travel(before.Accel, current.Accel, .002f) - shock);
    }

    static Mesh DriverGlove(SurfaceMaps? cloth)
    {
        // Each finger follows a knuckle, a folded middle joint and a
        // fingertip hooked around the grip. The thumb crosses the spoke.
        var palm = Sculpture.Capsule(new(.187f, .06f, .02f), new(.193f, .001f, .038f), .024f, .032f)
            .Join(Sculpture.Capsule(new(.192f, .03f, .036f), new(.209f, -.032f, .074f), .027f, .036f), .016f)
            .Join(Sculpture.Path([new(.174f,.008f,.043f), new(.148f,.041f,.04f), new(.126f,.066f,.022f),
                new(.124f,.072f,.005f)], [.021f, .016f, .013f, .011f], .004f), .01f);
        for (int i = 0; i < 4; i++)
        {
            float y = .073f - i * .022f, x = Sqrt(.164f * .164f - y * y), r = .012f - i * .0005f;
            var finger = Sculpture.Path([new(x+.029f,y,.028f), new(x+.04f,y,.003f),
                new(x+.028f,y,-.024f), new(x-.004f,y,-.029f), new(x-.015f,y,-.016f)],
                [r + .003f, r, r, r - .001f, r - .002f], .003f);
            palm = palm.Join(finger, .003f);
        }
        // Project the sewn panel and its two stripes on the back of the
        // glove. Keep the cloth normal map on the independent second UV.
        const int n = 256;
        var pixels = new byte[n * n * 4];
        for (int i = 0; i < n * n; i++)
        {
            float x = ((i % n + .5f) / n - .5f) * .16f;
            float y = (.5f - (i / n + .5f) / n) * .16f;
            float band = y + .14f * Abs(x);
            float panel = Abs(x) + Max(0, Abs(band - .02f) - .006f);
            Vector3 fabric = Abs(x) > .029f ? new(73, 79, 89) :
                band is > .004f and < .033f && panel < .022f ? new(173, 174, 170) :
                band is > -.003f and < .001f or > -.007f and < -.005f ? new(242, 164, 41) :
                band is > .037f and < .039f ? new(161, 161, 155) : new(37, 44, 57);
            float thread = 1 + .075f * Sin(2 * (i % n - i / n));
            pixels[4 * i] = (byte)Min(255, fabric.X * thread);
            pixels[4 * i + 1] = (byte)(fabric.Y * thread);
            pixels[4 * i + 2] = (byte)(fabric.Z * thread);
            pixels[4 * i + 3] = 255;
        }
        var panelMap = new SurfaceMaps(new TextureMap(new Atlas(n, n, pixels), Anisotropy: 4), cloth?.Normal);
        var skin = Solid.Sculpted(palm, 40).With(new(Vector4.One, 0, .78f, NormalScale: .26f));
        var vertices = skin.Vertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            var v = vertices[i];
            var p = v.Position;
            float x = p.X - .195f;
            vertices[i] = v with { UV = new(.5f + (x + .32f * p.Y) / .16f, .5f - (p.Y + .55f * x) / .16f) };
        }
        return Finishes.Apply(Geometry.RemoveDegenerateTriangles(skin), panelMap, .095f);
    }

    static Vertex Glass(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(u, v));
    // Both mirrors use the same live picture. The left one crops the
    // nearside verge without asking the renderer for a third camera.
    Mesh MirrorPane(float width, float height, float radius, float uSpan, float vSpan)
    {
        var pane = Solid.Extrude(Outline.Rectangle(width, height, radius), .001f).Mesh;
        var vertices = pane.Vertices.Select(v => v with
        {
            UV = new(1 - (.5f + v.Position.X / width) * uSpan, .5f - v.Position.Y / height * vSpan)
        }).ToArray();
        return new(vertices, pane.Indices)
        {
            Material = new PbrMaterial(new(0, 0, 0, 1), 0, .29f, new(.216f, .242f, .259f)),
            Maps = new SurfaceMaps(Emissive: new TextureMap(mirror.Image)),
            Uv1 = new Vector2[vertices.Length]
        };
    }

    void Instruments(Assets assets, SurfaceMaps? twill)
    {
        if (interior != null) return;
        var font = assets.Font("race");
        var rubber = Finishes.Find(typeof(ProjectGame).Assembly, "rubber");
        var dash = Finishes.Apply(Solid.RoundedBox(new(1.8f, .347f, .542f), .076f, 5)
            .With(new(Vector4.One, .08f, .76f, NormalScale: .18f)), twill, .18f);
        var rightGlove = DriverGlove(twill);
        var flip = new Vector3(-1, 1, 1);
        var mirrored = rightGlove.Vertices.Select(v => v with { Position = v.Position * flip, Normal = v.Normal * flip }).ToArray();
        var winding = rightGlove.Indices.ToArray();
        for (int i = 0; i < winding.Length; i += 3) (winding[i], winding[i + 1]) = (winding[i + 1], winding[i]);
        var leftGlove = new Mesh(mirrored, winding) { Maps = rightGlove.Maps, Material = rightGlove.Material, Uv1 = rightGlove.Uv1 };
        suit = Sleeve(twill);
        driverSleeve = Finishes.Apply(Paint(Solid.Cylinder(1, 1, 24)), twill, .195f);
        Mesh Label(string text, float size) => Solid.Text(text, font, size, .001f, true, 2).With(
            new(Vector4.One, 0, .68f, Emissive: new(.095f, .098f, .09f)));
        badge = Label("RS", .024f);
        gt = Label("GT", .024f);
        // One printed face for the stationary legends. None of their
        // extruded sides or back faces is visible from the driver's seat.
        List<Vertex> lettering = [];
        List<uint> ink = [];
        void Legend(string text, float size, Vector3 position, Vector4 color)
        {
            var mesh = Label(text, size);
            var front = new uint[mesh.VertexCount];
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var v = mesh.Vertices[i];
                if (v.Normal.Z < .99f) continue;
                front[i] = (uint)lettering.Count;
                lettering.Add(v with { Position = position + v.Position, Color = color });
            }
            for (int i = 0; i < mesh.IndexCount; i += 3)
            {
                if (mesh.Vertices[mesh.Indices[i]].Normal.Z < .99f) continue;
                for (int k = 0; k < 3; k++) ink.Add(front[mesh.Indices[i + k]]);
            }
        }
        // Keep the cabin and steering assembly in local coordinates and
        // instance each mesh once across both groups at draw time.
        var parts = new InstanceBatcher();
        void Part(Mesh mesh, Matrix4x4 model, Vector4 tint) => parts.Add(mesh, model, tint);
        void Box(float x, float y, float z, float w, float h, float d, Vector4 tint, float angle = 0) =>
            Part(trim, CreateScale(w, h, d) * CreateRotationZ(angle) * CreateTranslation(x, y, z), tint);
        void Disc(float x, float y, float z, float radius, float depth, Vector4 color) =>
            Part(boss, CreateScale(radius, depth, radius) * CreateRotationX(PI / 2) * CreateTranslation(x, y, z), color);
        var machined = Solid.Torus(.046f, .0022f, 42, 6).With(new(Vector4.One, .84f, .27f));
        var bezel = Solid.RoundedBox(new(.306f, .189f, .016f), .007f, 3).With(new(Vector4.One, .53f, .32f));
        Part(bezel, CreateTranslation(.062f, .933f, -.398f), Coal);
        var shelf = Finishes.Apply(Solid.RoundedBox(new(.339f, .021f, .163f), .009f, 3)
            .With(new(Vector4.One, .17f, .42f, NormalScale: .16f)), twill, .1675f);
        Part(shelf, CreateRotationX(.053f) * CreateTranslation(.065f, 1.04f, -.457f), Coal);
        var dashRoll = Paint(Solid.Tube(Curve.Through([new(-.831f, .90f, -.405f), new(-.642f, .997f, -.415f),
            new(-.46f, .982f, -.46f), new(.075f, .99f, -.445f), new(.578f, .984f, -.418f), new(.828f, .90f, -.408f)]), .011f, sides: 8));
        Part(dashRoll, Identity, Carbon);
        Part(dashRoll, CreateScale(1, 1, .996f) * CreateTranslation(0, -.013f, 0), Coal);
        var pad = Finishes.Apply(Paint(Solid.Cylinder(.035f, .29f, 24)), twill, .11f);
        foreach (int side in new[] { -1, 1 })
        {
            var cage = CreateRotationX(.695f) * CreateTranslation(.686f * side, 1.172f, -.54f);
            Part(pad, CreateTranslation(0, .15f, 0) * cage, new(.085f, .093f, .115f, 1));
            for (int i = 0; i < 2; i++)
            {
                var clamp = CreateTranslation(0, .025f + i * .25f, 0) * cage;
                Part(boss, CreateScale(.036f, .016f, .036f) * clamp, Carbon);
                Part(boss, CreateScale(.0365f, .0035f, .0365f) * clamp, Amber);
            }
            for (int i = 0; i < 9; i++)
                Box(side * .617f, .991f, -.554f - i * .021f, .252f, .013f, .012f, Carbon);
        }
        Part(dash, CreateTranslation(0, .825f, -.689f), new(.092f, .099f, .107f, 1));
        // One curved, flocked visor with a rolled lip around the display.
        var brow = Curve.Through([new(-.54f,.986f,-.485f),new(-.513f,1.089f,-.449f),
            new(-.467f,1.117f,-.442f),new(-.334f,1.122f,-.438f),new(-.201f,1.117f,-.442f),
            new(-.155f,1.089f,-.449f),new(-.128f,.986f,-.485f)]);
        var visor = Outline.Polygon([new(-.211f,-.06f),new(-.191f,.047f),new(-.164f,.072f),new(-.113f,.081f),
            new(0,.085f),new(.113f,.081f),new(.164f,.072f),new(.191f,.047f),new(.211f,-.06f),
            new(.19f,-.06f),new(.176f,.036f),new(.153f,.055f),new(.112f,.063f),new(0,.067f),
            new(-.112f,.063f),new(-.153f,.055f),new(-.176f,.036f),new(-.19f,-.06f)]);
        Part(Finishes.Apply(Paint(Solid.Extrude(visor, .156f)), twill, .13f), CreateTranslation(-.334f, 1.044f, -.551f), Coal);
        Part(Finishes.Apply(Paint(Solid.Tube(brow, .011f, sides: 12)), rubber, .81f), Identity, Carbon);
        Part(Paint(Solid.Tube(brow, .0014f, sides: 6)), CreateTranslation(0, .003f, .0105f), Silver);
        var seam = Paint(Solid.Capsule(.00095f, .006f, 5, 1));
        for (int i = 0; i < 132; i++)
            Part(seam, CreateRotationZ(1.54f) * CreateTranslation(-.66f + i * .01f, .965f, -.426f), Amber);
        for (int i = 0; i < 2; i++)
        {
            var x = .299f + .131f * i;
            Disc(x, .921f, -.424f, .057f, .02f, Carbon);
            Part(dial, CreateScale(1.11f) * CreateRotationX(PI / 2) * CreateTranslation(x, .921f, -.409f), Silver);
            for (int j = -3; j <= 3; j++)
                Box(x, .921f + .012f * j, -.406f, 2 * Sqrt(.046f * .046f - .012f * .012f * j * j), .0045f, .012f, Coal);
            Box(x, .921f, -.395f, .025f, .008f, .017f, Silver);
        }
        Legend("FUEL     MAP      AUX      FAN      IGN      PUMP", .012f, new(.061f, .922f, -.382f), Snow);
        for (int i = 0; i < 2; i++)
            Part(Paint(Solid.Tube(Curve.Through([new(.187f+i*.014f,.94f,-.431f),new(.241f+i*.01f,.91f,-.38f),
                new(.22f+i*.015f,.829f,-.332f),new(.175f,.748f,-.372f)]), .004f)), Identity, i == 0 ? Carbon : Ember);
        Box(0, .891f, -1.392f, 1.77f, .061f, 1.18f, Cobalt);
        Box(0, .93f, -1.51f, .38f, .023f, .4f, Carbon);
        Box(0, 1.596f, -.24f, 1.79f, .168f, .405f, Carbon);
        var inside = CreateScale(.83f) * CreateRotationY(-.23f) * CreateTranslation(0, 1.419f, -.364f);
        Part(Paint(Solid.RoundedBox(new(.293f, .082f, .042f), .016f)), inside, Coal);
        Part(MirrorPane(.272f, .064f, .011f, 1, 1), CreateTranslation(0, 0, .0215f) * inside, Vector4.One);
        Part(boss, CreateScale(.012f, .12f, .012f) * CreateTranslation(0, 1.49f, -.368f), Carbon);
        var left = CreateRotationX(-.086f) * CreateRotationY(.57f) * CreateTranslation(-.939f, 1.073f, -.45f);
        Part(Paint(Solid.RoundedBox(new(.204f, .118f, .087f), .042f)), left, Cobalt);
        Part(Paint(Solid.RoundedBox(new(.19f, .102f, .034f), .017f)), CreateTranslation(0, 0, .032f) * left, Carbon);
        Part(MirrorPane(.169f, .083f, .019f, .431f, .85f), CreateTranslation(0, 0, .0495f) * left, Vector4.One);
        var mount = Curve.Through([new(-.786f,.924f,-.436f),new(-.808f,.975f,-.47f),
            new(-.866f,1.006f,-.48f),new(-.937f,1.04f,-.464f)]);
        Part(Paint(Solid.Tube(mount, .026f, sides: 12, width: t => 1.26f - .71f * t)), Identity, Carbon);
        Box(0, .946f, -.436f, 1.63f, .005f, .01f, Silver);
        Box(.429f, .81f, -.411f, .46f, .091f, .012f, Coal);
        Legend("REDLINE     MOTORSPORT", .027f, new(.42f, .803f, -.403f), Snow);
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
        // Both scales match the sweeps of the needles. The second meter
        // indicates estimated boost from engine speed and throttle load.
        Part(surround, CreateTranslation(-.334f, 1.043f, -.572f), Coal);
        Box(-.334f, 1.045f, -.507f, .348f, .118f, .008f, Carbon);
        Box(-.334f, 1.044f, -.5f, .128f, .082f, .005f, new(.003f, .006f, .009f, 1));
        Legend("KM/H         GEAR", .011f, new(-.334f, 1.014f, -.495f), Snow);
        foreach (float x in new[] { -.449f, -.219f })
        {
            bool revs = x < -.334f;
            Disc(x, 1.045f, -.498f, .046f, .006f, Carbon);
            Part(dial, CreateRotationX(PI / 2) * CreateTranslation(x, 1.045f, -.493f), Coal);
            Part(machined, CreateRotationX(PI / 2) * CreateTranslation(x, 1.045f, -.488f), Silver);
            for (int i = 0; i <= 8; i += revs ? 1 : 2)
            {
                float a = -2.37f + 4.74f * i / (revs ? 8.5f : 8);
                string number = revs ? i.ToString() : (i / 4f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                Legend(number, .011f, new(x + .027f * Sin(a), 1.041f + .027f * Cos(a), -.492f), i > 6 ? Ember : Snow);
            }
            for (int j = 0; j <= (revs ? 34 : 32); j++)
            {
                float angle = -2.37f + 4.74f * j / (revs ? 34 : 32);
                Box(x + .037f * Sin(angle), 1.045f + .037f * Cos(angle), -.49f, .0016f,
                    j % 4 == 0 ? .008f : .0035f, .002f, j > 27 ? Ember : Snow, -angle);
            }
            Legend(revs ? "x1000" : "BAR", .008f, new(x, 1.025f, -.492f), Silver);
            Disc(x, 1.045f, -.481f, .005f, .006f, Silver);
            Disc(x, 1.045f, -.477f, .0028f, .005f, Carbon);
        }
        Part(radio, CreateTranslation(.062f, .934f, -.476f), Carbon);
        Box(.062f, .98f, -.397f, .306f, .092f, .008f, new(.005f, .011f, .013f, 1));
        Legend("TRIP   /   KM", .016f, new(.002f, 1.006f, -.39f), Snow);
        Legend("HB", .01f, new(.124f, 1.001f, -.39f), Silver);
        Legend("DMG", .01f, new(.157f, 1.001f, -.39f), Silver);
        var knob = Solid.Turned([new(.0125f,0),new(.0125f,.009f),new(.0105f,.011f),new(.01f,.021f),
            new(.008f,.022f)], 20).With(new(Vector4.One, .27f, .48f));
        var pivotNut = Solid.Cylinder(.008f, .005f, 6).With(new(Vector4.One, .76f, .39f));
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
            var shaft = CreateRotationX(PI / 2) * CreateTranslation(x, .899f, -.382f);
            Part(knob, shaft, i == 0 ? Ember : Coal);
            float angle = Sin(i * 2.41f) * 1.4f;
            Box(x - .005f * Sin(angle), .899f + .005f * Cos(angle), -.359f, .0017f, .008f, .002f, Snow, angle);
            Part(pivotNut, CreateRotationX(PI / 2) * CreateTranslation(x, .858f, -.386f), Silver);
            Part(boss, CreateScale(.003f, .022f, .003f) * CreateRotationX(.77f) * CreateTranslation(x, .866f, -.376f), Silver);
            Part(button, CreateScale(.0045f, .006f, .0045f) * CreateTranslation(x, .874f, -.368f), i % 3 == 0 ? Ember : Carbon);
        }
        for (int i = 0; i < 4; i++) Disc(-.086f + .293f * (i % 2), .841f + .183f * (i / 2), -.392f, .004f, .006f, Silver);
        Part(button, CreateScale(.041f, .053f, .041f) * CreateTranslation(-.019f, .857f, -.172f), Carbon);
        Part(boss, CreateScale(.016f, .211f, .016f) * CreateTranslation(-.019f, .728f, -.172f), Silver);
        parts.Add(new Mesh([.. lettering], [.. ink]) { Material = badge.Material }, Identity, Vector4.One, RenderPass.Color);
        interior = parts.Build();
        parts.Clear();

        // Cast hub, pierced spokes, suede grips and leather centering stripe.
        var arm = Outline.Polygon([new(-.034f,-.033f), new(-.019f,-.083f), new(-.025f,-.162f),
            new(.025f,-.162f), new(.019f,-.083f), new(.034f,-.033f)])
            .WithHole(Outline.Rectangle(.016f, .063f, .007f).Moved(0, -.094f));
        var spoke = Solid.Extrude(arm, .009f).With(new(Vector4.One, .73f, .38f));
        for (int i = -1; i <= 1; i++) Part(spoke, CreateRotationZ(i * 1.49f), Silver);
        Part(SteeringRim(rubber), Identity, Vector4.One);
        for (int i = 0; i < 120; i++)
        {
            float a = i * Tau / 120;
            float swell = Exp(-18 * Pow(Cos(a) - .32f, 2));
            float grip = .0184f + .007f * swell + .003f * Pow(Abs(Sin(a)), 8);
            float radius = .164f - grip * .46f - .003f * swell;
            var stitch = CreateRotationZ(i % 2 == 0 ? 1.13f : 2.01f) * CreateRotationZ(-a) *
                CreateTranslation(radius * Sin(a), radius * Cos(a) + .012f * Pow(Max(0, -Cos(a)), 12), grip * .89f);
            Part(seam, stitch, Amber);
        }
        var hub = Solid.Turned([new(.045f,-.037f),new(.056f,-.009f),new(.056f,.012f),
            new(.051f,.018f),new(.034f,.018f),new(.033f,.024f),new(.029f,.027f)], 48).With(new(Vector4.One, .45f, .37f));
        Part(hub, CreateRotationX(PI / 2), Coal);
        Part(machined, CreateScale(.69f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .026f), Silver);
        for (int i = 0; i < 6; i++)
        {
            var bolt = CreateTranslation(.043f * Sin(i * PI / 3), .043f * Cos(i * PI / 3), .019f);
            Part(pivotNut, CreateScale(.7f) * CreateRotationX(PI / 2) * bolt, Silver);
            Part(pivotNut, CreateScale(.31f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .002f) * bolt, Carbon);
        }
        var pod = Finishes.Apply(Paint(Solid.RoundedBox(new(.04f, .083f, .034f), .016f, 3)), twill, .13f);
        foreach (int side in new[] { -1, 1 })
        {
            Part(side < 0 ? leftGlove : rightGlove, Identity, Vector4.One);
            Part(pod, CreateTranslation(side * .115f, .01f, .005f), Coal);
            for (int i = 0; i < 2; i++)
            {
                var cap = CreateTranslation(side * .115f, .032f - .029f * i, .022f);
                Part(machined, CreateScale(.239f) * CreateRotationX(PI / 2) * cap, Silver);
                Part(button, CreateScale(.009f, .009f, .006f) * cap, i == 1 ? Amber : side < 0 ? Ember : Green);
            }
        }
        controls = parts.Build();
    }

    // Each display keeps seven fixed segments per digit. Recess an
    // inactive segment behind the face, keeping instance order stable.
    static Mesh Segment(Vector3 glow) => Solid.Extrude(Outline.Polygon([new(-.5f,0),new(-.38f,-.5f),
        new(.38f,-.5f),new(.5f,0),new(.38f,.5f),new(-.38f,.5f)]), .001f).With(new(Vector4.One, 0, .52f, glow));
    readonly Mesh readout = Segment(new(.78f, .88f, .96f)), trip = Segment(new(.12f, .78f, .5f)),
        gear = Segment(new(1.21f, .5f, .05f)), redLed = Segment(new(1.28f, .064f, .004f));

    void Numeral(Mesh mesh, int digit, float x, float y, float z, float length, Matrix4x4 frame)
    {
        ReadOnlySpan<int> masks = [63, 6, 91, 79, 102, 109, 125, 7, 127, 111, 80, 84]; // 0–9, r, n
        for (int i = 0; i < 7; i++)
        {
            int dx = i is 1 or 2 ? 1 : i is 4 or 5 ? -1 : 0;
            int dy = i switch { 0 => 2, 1 or 5 => 1, 2 or 4 => -1, 3 => -2, _ => 0 };
            bool lit = (masks[digit] & (1 << i)) != 0;
            var bar = CreateScale(length * .95f, length * .213f, 1) * CreateRotationZ(dx == 0 ? 0 : PI / 2)
                * CreateTranslation(x + dx * length * .5f, y + dy * length * .5f, lit ? z : z - .016f);
            pieces.Add(mesh, bar * frame, Carbon, RenderPass.Color);
        }
    }

    int mirrorTick = -2;
    void Cockpit(Scene scene, Matrix4x4 frame, float blend)
    {
        pieces.Clear();
        Windscreen(scene, frame, (float)TickAt(blend) / 60);
        // The material holds the most recent image between rear-camera draws.
        // Cap only the browser mirror at 30 Hz, refreshing immediately on cuts.
        if (!OperatingSystem.IsBrowser() || _detail == Detail.Ultra || Tick < mirrorTick || Tick - mirrorTick >= 2)
        {
            mirrorTick = Tick;
            var rear = Vector3.Transform(new Vector3(0, 1.36f, 2.19f), frame);
            var look = Vector3.TransformNormal(new Vector3(0, -.058f, 1), frame);
            scene.Views.Add(new CameraView(mirror, CreateLookAt(rear, rear + look, Vector3.TransformNormal(Vector3.UnitY, frame)) *
                CreatePerspectiveFieldOfView(.426f, 4, .085f, 135), rear));
        }
        void Place(Batch[] parts, Matrix4x4 parent)
        {
            foreach (ref readonly var part in parts.AsSpan())
                foreach (ref readonly var src in part.Instances.AsSpan())
                    pieces.Add(part.Mesh, src.Model * parent, car.Coupe && src.Color == Cobalt ? new(.59f, .009f, .004f, 1) : src.Color, part.Passes);
        }
        Place(interior!, frame);
        void Needle(float x, float level) => pieces.Add(redLed,
            CreateScale(.036f, .0024f, 1) * CreateRotationZ(PI / 2) * CreateTranslation(0, .016f, 0) *
            CreateRotationZ(2.37f - 4.74f * Math.Clamp(level, 0, 1)) * CreateTranslation(x, 1.045f, -.485f) * frame, Ember, RenderPass.Color);
        float rpm = float.Lerp(last.Rpm, car.Rpm, blend);
        Needle(-.449f, rpm / 8500);
        Needle(-.219f, Math.Clamp(car.Pedal, 0, 1) * Math.Clamp((rpm - 1100) / 3500, 0, 1) * .91f);
        int speed = (int)Round(Abs(car.Speed) * 3.6f), metres = (int)Max(car.S, 0);
        for (int i = 0; i < 3; i++, speed /= 10)
            Numeral(readout, speed % 10, -.334f - i * .023f, 1.046f, -.495f, .016f, frame);
        Numeral(gear, car.Speed < -.1f ? 10 : car.Gear == 0 ? 11 : car.Gear, -.297f, 1.046f, -.495f, .0195f, frame);
        for (int i = 0; i < 4; i++, metres /= 10)
            Numeral(trip, metres % 10, .121f - .042f * i, .971f, -.39f, .022f, frame);
        pieces.Add(trip, CreateScale(.006f, .006f, 1) * CreateTranslation(.015f, .949f, -.39f) * frame, Carbon, RenderPass.Color);
        for (int i = 0; i < 15; i++)
        {
            float x = -.334f + (i - 7) * .008f;
            pieces.Add(i < 9 ? trip : i < 12 ? gear : redLed, CreateScale(.007f, .004f, 1)
                * CreateTranslation(x, 1.077f, rpm > (i + 1) * 490 ? -.495f : -.51f) * frame, Carbon, RenderPass.Color);
        }
        void Warning(float x, bool active) => pieces.Add(redLed, CreateScale(.024f, .007f, 1)
            * CreateTranslation(x, 1.012f, active ? -.39f : -.409f) * frame, Ember, RenderPass.Color);
        Warning(.124f, car.Slide);
        Warning(.157f, car.Damage > 0);
        var steering = CreateScale(.958f) * CreateRotationZ(-float.Lerp(last.WheelAngle, car.WheelAngle, blend) * 5.4f)
            * CreateRotationX(-.27f) * CreateTranslation(-.334f, 1.014f, -.253f) * frame;
        Place(controls, steering);
        pieces.Add(car.Coupe ? gt : badge, CreateTranslation(0, -.009f, .028f) * steering, Amber, RenderPass.Color);
        for (int side = -1; side <= 1; side += 2)
        {
            var wrist = Vector3.Transform(new Vector3(side * .209f, -.032f, .074f), steering);
            var elbow = Vector3.Transform(new Vector3(-.334f + side * .256f, .721f, .196f), frame);
            var dir = Vector3.Normalize(elbow - wrist);
            var right = Vector3.Normalize(Vector3.Cross(dir, Vector3.TransformNormal(Vector3.UnitY, frame)));
            var z = Vector3.Cross(right, dir);
            var axis = new Matrix4x4(right.X, right.Y, right.Z, 0, dir.X, dir.Y, dir.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
            float length = Vector3.Distance(wrist, elbow);
            void Cuff(float r, float offset, float width, Vector4 color) =>
                pieces.Add(driverSleeve, CreateScale(r, width, r) * axis * CreateTranslation(wrist + offset * dir), color);
            pieces.Add(suit, CreateScale(.061f, length - .055f, .061f) * axis * CreateTranslation(wrist + dir * (length * .5f + .0275f)), new(.042f, .047f, .057f, 1));
            Cuff(.041f, .034f, .081f, car.Coupe ? new(.36f, .022f, .009f, 1) : Cobalt);
            Cuff(.042f, .015f, .004f, Snow);
            Cuff(.043f, .07f, .017f, Coal);
            Cuff(.0435f, .057f, .004f, Amber);
        }
        pieces.AppendTo(scene);
    }
}
