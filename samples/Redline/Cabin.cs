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
    Mesh driverSleeve = null!, suit = null!, cuff = null!;
    Mesh[] hubBadges = [];
    readonly RenderTexture mirror = new(512, 128);
    Batch[]? interior;
    Batch[] controls = [], standardWheel = [], classicWheel = [], sprintWheel = [], switchPods = [], inclinometer = [];
    float wheelTurn, previousWheelTurn;

    // The gloves follow the driver's input. Stability assistance at the
    // front tyres should not wrench the driver's hands from side to side.
    // Move at most 3.2 degrees per tick, even when changing direction.
    void TrackWheel()
    {
        if (car.Hits != last.Hits)
        {
            previousWheelTurn = wheelTurn = 0;
            return;
        }
        previousWheelTurn = wheelTurn;
        float lockAngle = 1.12f / (1 + .0011f * car.Speed * car.Speed);
        float target = car.Steer * lockAngle;
        wheelTurn += Math.Clamp((target - wheelTurn) * .28f, -.055f, .055f);
        if (target == 0 && Abs(wheelTurn) < .0005f) wheelTurn = 0;
    }

    // Called after the opening pass has loaded the font and the cloth maps.
    // Shared cabin meshes and water masks serve every stage and car.
    void PrepareCockpit()
    {
        Instruments(library!, cockpitFinish);
        PrepareRain();
    }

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
        // Fit the leather around the grip directly. Each station is a centre
        // and radius in millimetres, ending at a point on either end. A
        // stitched glove has separate panels at the roots of the fingers.
        List<Vertex> vertices = [];
        List<uint> indices = [];
        void Panel(ReadOnlySpan<Vector4> stations, Vector3 across, int sides, float width = 1)
        {
            int rings = stations.Length - 2;
            int start = vertices.Count;
            var points = new Vector3[rings * sides + 2];
            static Vector3 Centre(Vector4 v) => new(v.X, v.Y, v.Z);
            points[^2] = Centre(stations[0]);
            points[^1] = Centre(stations[^1]);
            for (int i = 0; i < rings; i++)
            {
                var station = stations[i + 1];
                var tangent = Vector3.Normalize(Centre(stations[i + 2]) - Centre(stations[i]));
                var axis = Vector3.Normalize(Vector3.Cross(across, tangent));
                var lateral = Vector3.Cross(tangent, axis) * width;
                for (int j = 0; j < sides; j++)
                {
                    float a = Tau * j / sides;
                    points[i * sides + j] = Centre(station) + station.W * (Cos(a) * axis + Sin(a) * lateral);
                }
            }
            void Stitch(int a, int b, int c)
            {
                indices.Add((uint)(start + a));
                indices.Add((uint)(start + b));
                indices.Add((uint)(start + c));
            }
            void Point(Vector3 p, Vector3 normal)
            {
                float x = p.X - 195;
                Vector2 uv = new(.5f + (x + .32f * p.Y) / 160, .5f - (p.Y + .55f * x) / 160);
                vertices.Add(new(p * .001f, Vector3.Normalize(normal), Vector4.One, uv));
            }
            for (int i = 0; i < rings; i++)
            for (int j = 0; j < sides; j++)
            {
                int here = i * sides + j, next = i * sides + (j + 1) % sides;
                int above = i == rings - 1 ? points.Length - 1 : here + sides;
                int below = i == 0 ? points.Length - 2 : here - sides;
                var around = points[next] - points[i * sides + (j + sides - 1) % sides];
                Point(points[here], Vector3.Cross(around, points[above] - points[below]));
                if (i == 0) Stitch(here, below, next);
                Stitch(here, next, above);
                if (i < rings - 1) Stitch(above, next, next + sides);
            }
            Point(points[^2], points[^2] - Centre(stations[1]));
            Point(points[^1], points[^1] - Centre(stations[^2]));
        }

        // The cuff covers the heel. Broaden the back across the knuckles,
        // then curl the thumb over the spoke, inside the ring of the wheel.
        Panel([new(213,-57,89,0), new(211,-50,85,23), new(209,-36,76,31),
            new(206,-22,66,32), new(201,-10,56,31), new(197,3,46,30),
            new(192,19,37,29), new(189,35,30,28), new(186,49,24,26),
            new(183,61,20,23), new(181,70,17,18), new(179,76,15,11),
            new(178,79,14,0)], Vector3.UnitX, 26, 1.11f);
        Panel([new(199,-17,56,0), new(191,-5,54,17), new(177,9,51,20),
            new(165,23,48,19), new(155,36,44,17), new(144,48,38,15),
            new(134,58,30,14), new(127,66,20,13), new(124,71,10,12),
            new(123,73,1,10), new(123,74,-3,7), new(123,74,-6,0)],
            new(.72f, .69f, 0), 18);
        for (int i = 0; i < 4; i++)
        {
            float y = 73 - i * 22, x = Sqrt(164 * 164 - y * y), r = 12.5f - i * .54f;
            Panel([new(x+9,y,25,0), new(x+18,y,29,r), new(x+27,y,27,r+1),
                new(x+34,y,21,r+1), new(x+38,y,12,r), new(x+39,y,2,r-1),
                new(x+36,y,-10,r), new(x+29,y,-21,r), new(x+19,y,-27,r-1),
                new(x+7,y,-30,r-2), new(x-4,y,-29,r-2), new(x-12,y,-23,r-2),
                new(x-16,y,-15,r-3), new(x-17,y,-11,r-5), new(x-17,y,-8,0)],
                -Vector3.UnitY, 12);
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
            if (Abs(panel - .024f) < .00065f && band > 0 && band < .036f)
                fabric = band % .004f < .0026f ? new(164, 151, 123) : new(23, 27, 34);
            // Bias-cut reinforcement and two embroidered chevrons follow
            // the knuckles on the back of each glove.
            if (panel < .021f && band is > .006f and < .031f)
            {
                float seam = band - .52f * Abs(x);
                if (seam is > .01f and < .014f or > .017f and < .021f)
                    fabric = new(45, 54, 67);
                else if (seam is > .022f and < .024f)
                    fabric = new(240, 159, 43);
            }
            if (Abs(x) > .028f && band > .015f)
            {
                float rib = Abs((band + .24f * Abs(x)) % .006f - .003f);
                fabric *= rib < .0009f ? .48f : 1.07f;
            }
            float thread = 1 + .075f * Sin(2 * (i % n - i / n));
            pixels[4 * i] = (byte)Min(255, fabric.X * thread);
            pixels[4 * i + 1] = (byte)(fabric.Y * thread);
            pixels[4 * i + 2] = (byte)(fabric.Z * thread);
            pixels[4 * i + 3] = 255;
        }
        var panelMap = new SurfaceMaps(new TextureMap(new Atlas(n, n, pixels), Anisotropy: 4), cloth?.Normal);
        // The wheel carries both hands as one rigid mesh. Reflect the
        // winding along with the normals so back-face culling still works.
        int count = vertices.Count, end = indices.Count;
        var flip = new Vector3(-1, 1, 1);
        for (int i = 0; i < count; i++)
        {
            var v = vertices[i];
            vertices.Add(v with { Position = v.Position * flip, Normal = v.Normal * flip });
        }
        for (int i = 0; i < end; i += 3)
        {
            indices.Add((uint)count + indices[i + 2]);
            indices.Add((uint)count + indices[i + 1]);
            indices.Add((uint)count + indices[i]);
        }
        var skin = new Mesh([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, .78f, NormalScale: .26f) };
        return Finishes.Apply(skin, panelMap, .095f);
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
        suit = Sleeve(twill);
        cuff = Gauntlet(twill);
        driverSleeve = Finishes.Apply(Paint(Solid.Cylinder(1, 1, 24)), twill, .195f);
        Mesh Label(string text, float size) => Solid.Text(text, font, size, .001f, true, 2).With(
            new(Vector4.One, 0, .68f, Emissive: new(.095f, .098f, .09f)));
        hubBadges = Garage.Select(model => Label(model.Code, .024f)).ToArray();
        // One printed face for the stationary legends. None of their
        // extruded sides or back faces is visible from the driver's seat.
        List<Vertex> lettering = [];
        List<uint> ink = [];
        // Read one phosphor colour per printed element. The two dark entries
        // give the LCD backing a cool falloff under the lip of its visor.
        var phosphors = new Atlas(8, 1,
        [
            3, 7, 12, 255,    12, 23, 29, 255,  115, 122, 126, 255, 106, 19, 9, 255,
            245, 76, 25, 255, 34, 54, 62, 255,  87, 135, 149, 255,  203, 222, 229, 255
        ]);
        static Vector2 Light(int swatch) => new((swatch + .5f) / 8, .5f);
        void Print(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int bottom, int top)
        {
            uint n = (uint)lettering.Count;
            lettering.Add(new(a, Vector3.UnitZ, Carbon, Light(bottom)));
            lettering.Add(new(b, Vector3.UnitZ, Carbon, Light(bottom)));
            lettering.Add(new(c, Vector3.UnitZ, Carbon, Light(top)));
            lettering.Add(new(d, Vector3.UnitZ, Carbon, Light(top)));
            ink.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
        }
        void Screen(float left, float right, float bottom, float top, float z)
        {
            float mid = float.Lerp(bottom, top, .73f);
            Vector3 a = new(left, mid - .006f, z), b = new(right, mid + .006f, z);
            Print(new(left, bottom, z), new(right, bottom, z), b, a, 1, 0);
            Print(a, b, new(right, top, z), new(left, top, z), 1, 0);
        }
        void Strip(float x, float y, float z, float w, float h, int tone)
        {
            Print(new(x, y, z), new(x + w, y, z), new(x + w, y + h, z), new(x, y + h, z), tone, tone);
        }
        void Legend(string text, float size, Vector3 position, Vector4 color)
        {
            var mesh = Label(text, size);
            var front = new uint[mesh.VertexCount];
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var v = mesh.Vertices[i];
                if (v.Normal.Z < .99f) continue;
                front[i] = (uint)lettering.Count;
                lettering.Add(v with { Position = position + v.Position, Color = color, UV = Light(color == Ember ? 4 : 2) });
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
        Part(bezel, CreateTranslation(.062f, .933f, -.402f), Coal);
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
            Part(pad, CreateTranslation(0, .15f, 0) * cage, new(.137f, .15f, .174f, 1));
            // Overlapping foam wrap with a stitched edge and retaining bands.
            Part(trim, CreateScale(.004f, .245f, .002f) * CreateTranslation(.017f, .15f, .0304f) * cage, Carbon);
            Part(trim, CreateScale(.001f, .246f, .002f) * CreateTranslation(.015f, .15f, .0315f) * cage, Silver);
            for (int i = 0; i < 2; i++)
            {
                var clamp = CreateTranslation(0, .025f + i * .25f, 0) * cage;
                Part(boss, CreateScale(.036f, .016f, .036f) * clamp, Carbon);
                Part(boss, CreateScale(.0365f, .0035f, .0365f) * clamp, Amber);
                Part(trim, CreateScale(.022f, .024f, .007f) * CreateTranslation(0, 0, .036f) * clamp, Carbon);
                Part(trim, CreateScale(.013f, .014f, .002f) * CreateTranslation(0, 0, .040f) * clamp, Silver);
                Part(trim, CreateScale(.009f, .007f, .003f) * CreateTranslation(0, 0, .041f) * clamp, Coal);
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
        parts.Add(Stitching(false), Identity, Vector4.One, RenderPass.Color);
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
        Part(boss, CreateScale(.017f, .013f, .017f) * CreateTranslation(0, 1.474f, -.368f), Silver);
        Part(trim, CreateScale(.031f, .008f, .022f) * CreateTranslation(0, -.044f, .005f) * inside, Carbon);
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
        Screen(-.398f, -.27f, 1.001f, 1.089f, -.4975f);
        Strip(-.316f, 1.006f, -.497f, .0014f, .061f, 5);
        Strip(-.393f, 1.069f, -.497f, .118f, .001f, 5);
        Legend("KM/H", .012f, new(-.357f, 1.01f, -.495f), Snow);
        Legend("GEAR", .011f, new(-.293f, 1.01f, -.495f), Snow);
        for (int i = 0; i < 15; i++)
            Strip(-.3375f + (i - 7) * .008f, 1.074f, -.496f, .007f, .006f, 5);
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
                Legend(number, .012f, new(x + .026f * Sin(a), 1.041f + .026f * Cos(a), -.492f), i > 6 ? Ember : Snow);
            }
            // Print the graduations and the red sector on the fixed dial.
            // Only the needle needs a separate moving part.
            Vector3 Mark(float angle, float r) => new(x + r * Sin(angle), 1.045f + r * Cos(angle), -.49f);
            int divisions = revs ? 34 : 32;
            float step = 4.74f / divisions;
            for (int j = 0; j <= divisions; j++)
            {
                float angle = -2.37f + step * j;
                bool major = j % 4 == 0, red = j >= 28;
                float half = major ? .041f : .02f, inner = major ? .032f : .0365f;
                Print(Mark(angle - half, inner), Mark(angle + half, inner),
                    Mark(angle + half, .0405f), Mark(angle - half, .0405f), red ? 3 : 6, red ? 4 : major ? 7 : 6);
                if (j < divisions)
                    Print(Mark(angle, .041f), Mark(angle + step, .041f),
                        Mark(angle + step, .043f), Mark(angle, .043f), red ? 4 : 6, red ? 3 : 5);
            }
            Legend(revs ? "x1000" : "BAR", .009f, new(x, 1.025f, -.492f), Silver);
            Disc(x, 1.045f, -.481f, .005f, .006f, Silver);
            Disc(x, 1.045f, -.477f, .0028f, .005f, Carbon);
        }
        Part(radio, CreateTranslation(.062f, .934f, -.476f), Carbon);
        Screen(-.079f, .203f, .939f, 1.02f, -.393f);
        Legend("TRIP   /   KM", .014f, new(.035f, 1.005f, -.39f), Snow);
        Strip(.104f, .944f, -.392f, .0016f, .071f, 5);
        Legend("HB", .011f, new(.129f, .958f, -.39f), Silver);
        Legend("DMG", .011f, new(.173f, .958f, -.39f), Silver);
        Legend("THROTTLE", .011f, new(.15f, 1.001f, -.39f), Snow);
        for (int i = 0; i < 10; i++)
            Strip(.113f + .0076f * i, .98f, -.392f, .006f, .014f, 5);
        Strip(.114f, .946f, -.392f, .03f, .007f, 5);
        Strip(.158f, .946f, -.392f, .03f, .007f, 5);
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
        parts.Add(new Mesh([.. lettering], [.. ink])
        {
            Material = new PbrMaterial(Vector4.One, 0, .62f, Vector3.One),
            Maps = new SurfaceMaps(Emissive: new TextureMap(phosphors, MinFilter: 9729)),
            Uv1 = new Vector2[lettering.Count]
        }, Identity, Vector4.One, RenderPass.Color);
        interior = parts.Build();
        parts.Clear();

        // Atlas Raid has a mechanical roll indicator in a hooded dash pod.
        // The horizon bar is drawn in Cockpit relative to the sprung body.
        Disc(0, 0, -.056f, .055f, .108f, Carbon);
        Box(0, -.04f, -.056f, .100f, .020f, .115f, Coal);
        Part(dial, CreateScale(1.08f) * CreateRotationX(PI / 2), Silver);
        Part(machined, CreateScale(.97f) * CreateRotationX(PI / 2), Coal);
        Box(0, .023f, 0, .003f, .009f, .002f, Snow);
        Box(0, -.023f, 0, .003f, .009f, .002f, Snow);
        for (int i = -3; i <= 3; i++)
        {
            float angle = i * PI / 18;
            foreach (int side in new[] { -1, 1 })
                Box(side * .039f * Cos(angle), side * .039f * Sin(angle),
                    0, i == 0 ? .009f : .006f, .003f, .002f, Abs(i) == 3 ? Ember : Snow, angle);
        }
        Disc(0, 0, .005f, .004f, .006f, Silver);
        inclinometer = parts.Build();
        parts.Clear();

        // Cast hub, pierced spokes, suede grips and leather centering stripe.
        var arm = Outline.Polygon([new(-.034f,-.033f), new(-.019f,-.083f), new(-.025f,-.162f),
            new(.025f,-.162f), new(.019f,-.083f), new(.034f,-.033f)]);
        // A thin bright edge catches the light around the pierced face of
        // the darker anodized spokes, including at the bottom of the wheel.
        var spoke = Solid.Extrude(arm.WithHole(Outline.Rectangle(.016f, .063f, .007f).Moved(0, -.094f)),
            .009f).With(new(Vector4.One, .69f, .4f));
        for (int i = -1; i <= 1; i++)
        {
            var position = CreateRotationZ(i * 1.49f);
            Part(spoke, position, Silver);
            Part(spoke, CreateScale(.89f, .985f, .32f) * CreateTranslation(0, 0, .0036f) * position,
                new(.073f, .088f, .105f, 1));
        }
        standardWheel = parts.Build();
        parts.Clear();
        // The Strada's pierced alloy wheel has no thumb controls.
        var drilled = arm.WithHole(Outline.Circle(.010f, 14).Moved(0, -.065f))
            .WithHole(Outline.Circle(.012f, 16).Moved(0, -.095f))
            .WithHole(Outline.Circle(.014f, 18).Moved(0, -.128f));
        var alloy = Solid.Extrude(drilled, .007f).With(new(Vector4.One, .74f, .33f));
        for (int i = -1; i <= 1; i++) Part(alloy, CreateRotationZ(i * 1.67f), new(.6f, .54f, .43f, 1));
        classicWheel = parts.Build();
        parts.Clear();
        // Twin lower spokes and a recessed shift strip on the Vortex.
        foreach (int side in new[] { -1, 1 })
        {
            Part(spoke, CreateRotationZ(side * 1.58f), Coal);
            Part(spoke, CreateScale(.62f, .97f, .8f) * CreateRotationZ(side * .59f), Silver);
        }
        var bridge = Paint(Solid.RoundedBox(new(.124f, .018f, .017f), .006f, 2));
        Part(bridge, CreateTranslation(0, .056f, .012f), Coal);
        Box(0, .056f, .021f, .103f, .010f, .002f, new(.003f, .006f, .007f, 1));
        foreach (int side in new[] { -1, 1 })
            Part(pivotNut, CreateScale(.38f) * CreateRotationX(PI / 2) * CreateTranslation(.056f * side, .056f, .021f), Silver);
        for (int i = -4; i <= 4; i++)
            Box(.011f * i, .056f, .0225f, .009f, .006f, .001f, new(.058f, .074f, .081f, 1));
        sprintWheel = parts.Build();
        parts.Clear();
        Part(SteeringRim(rubber), Identity, Vector4.One);
        parts.Add(Stitching(true), Identity, Vector4.One, RenderPass.Color);
        var hub = Solid.Turned([new(.045f,-.037f),new(.056f,-.009f),new(.056f,.012f),
            new(.051f,.018f),new(.034f,.018f),new(.033f,.024f),new(.029f,.027f)], 48).With(new(Vector4.One, .45f, .37f));
        Part(hub, CreateRotationX(PI / 2), Coal);
        Part(machined, CreateScale(.69f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .026f), Silver);
        Part(machined, CreateScale(1.124f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .015f), Silver);
        Box(-.011f, -.0155f, .0276f, .015f, .002f, .0008f, Amber);
        Box(.006f, -.0155f, .0276f, .016f, .002f, .0008f, Cobalt);
        for (int i = 0; i < 6; i++)
        {
            var bolt = CreateTranslation(.043f * Sin(i * PI / 3), .043f * Cos(i * PI / 3), .019f);
            Part(pivotNut, CreateScale(.91f, .42f, .91f) * CreateRotationX(PI / 2) * bolt, Carbon);
            Part(pivotNut, CreateScale(.7f) * CreateRotationX(PI / 2) * bolt, Silver);
            Part(pivotNut, CreateScale(.31f) * CreateRotationX(PI / 2) * CreateTranslation(0, 0, .002f) * bolt, Carbon);
        }
        Part(DriverGlove(twill), Identity, Vector4.One);
        controls = parts.Build();
        parts.Clear();
        var pod = Finishes.Apply(Paint(Solid.RoundedBox(new(.04f, .083f, .034f), .016f, 3)), twill, .13f);
        foreach (int side in new[] { -1, 1 })
        {
            Part(pod, CreateTranslation(side * .115f, .01f, .005f), Coal);
            Box(side * .115f, -.014f, .022f, .018f, .0017f, .002f, Silver);
            Box(side * .115f, -.020f, .021f, .011f, .0017f, .002f, Silver);
            for (int i = 0; i < 2; i++)
            {
                var cap = CreateTranslation(side * .115f, .032f - .029f * i, .022f);
                Part(pivotNut, CreateScale(1.54f, .68f, 1.54f) * CreateRotationX(PI / 2) * cap, Silver);
                Part(boss, CreateScale(.0103f, .005f, .0103f) * CreateRotationX(PI / 2) * cap, Carbon);
                Part(button, CreateScale(.0083f, .0083f, .005f) * CreateTranslation(0, 0, .002f) * cap,
                    i == 1 ? Amber : side < 0 ? Ember : Green);
            }
        }
        switchPods = parts.Build();
    }

    // Each display keeps seven fixed segments per digit. Recess an
    // inactive segment behind the face, keeping instance order stable.
    static Mesh Segment(Vector3 glow) => new([Glass(-.5f, 0, 0, 0), Glass(-.38f, -.5f, 0, 0),
        Glass(.38f, -.5f, 0, 0), Glass(.5f, 0, 0, 0), Glass(.38f, .5f, 0, 0), Glass(-.38f, .5f, 0, 0)],
        [0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5]) { Material = new PbrMaterial(Vector4.One, 0, .52f, glow) };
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
            var bar = CreateScale(length * .94f, length * .236f, 1) * CreateRotationZ(dx == 0 ? 0 : PI / 2)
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
        // Paint is linear in the renderer. Keep the much brighter screen
        // colours in the vehicle selector separate from the cage and suit.
        Vector4 paint = car.Model switch
        {
            1 => new(.59f, .009f, .004f, 1),
            2 => new(.79f, .71f, .54f, 1),
            3 => new(.49f, .83f, .005f, 1),
            4 => new(.86f, .132f, .008f, 1),
            _ => Cobalt
        };
        void Place(Batch[] parts, Matrix4x4 parent)
        {
            foreach (ref readonly var part in parts.AsSpan())
                foreach (ref readonly var src in part.Instances.AsSpan())
                    pieces.Add(part.Mesh, src.Model * parent, src.Color == Cobalt ? paint : src.Color, part.Passes);
        }
        Place(interior!, frame);
        if (car.Model == 4)
        {
            var gauge = CreateRotationY(-.28f) * CreateTranslation(.403f, 1.044f, -.5f) * frame;
            Place(inclinometer, gauge);
            float horizon = -float.Lerp(last.Roll, car.Roll, blend);
            pieces.Add(gear, CreateScale(.068f, .005f, 1) * CreateRotationZ(horizon)
                * CreateTranslation(0, 0, .003f) * gauge, Carbon, RenderPass.Color);
        }
        void Needle(float x, float level) => pieces.Add(redLed,
            CreateScale(.039f, .003f, 1) * CreateRotationZ(PI / 2) * CreateTranslation(0, .016f, 0) *
            CreateRotationZ(2.37f - 4.74f * Math.Clamp(level, 0, 1)) * CreateTranslation(x, 1.045f, -.485f) * frame, Ember, RenderPass.Color);
        // Follow the clutch, free revs and gear changes heard by the driver.
        Needle(-.449f, engineRpm / 8500);
        // The naturally aspirated Strada reads manifold pressure up to 1 bar.
        Needle(-.219f, car.Model == 2 ? .16f + .34f * load :
            load * Math.Clamp((engineRpm - 1100) / 3500, 0, 1) * .91f);
        int speed = (int)Round(Abs(car.Speed) * 3.6f), metres = (int)Max(car.S, 0);
        for (int i = 0; i < 3; i++, speed /= 10)
            Numeral(readout, speed % 10, -.333f - i * .024f, 1.045f, -.495f, .0186f, frame);
        Numeral(gear, car.Speed < -.1f ? 10 : car.Gear == 0 ? 11 : car.Gear, -.293f, 1.045f, -.495f, .021f, frame);
        var counter = car.Model switch { 2 => gear, 4 => readout, _ => trip };
        for (int i = 0; i < 5; i++, metres /= 10)
            Numeral(counter, metres % 10, .083f - .023f * i - (i >= 3 ? .004f : 0), .971f, -.39f, .0155f, frame);
        pieces.Add(counter, CreateScale(.004f, .004f, 1) * CreateTranslation(.0235f, .955f, -.39f) * frame, Carbon, RenderPass.Color);
        for (int i = 0; i < 15; i++)
        {
            float x = -.334f + (i - 7) * .008f;
            pieces.Add(i < 9 ? trip : i < 12 ? gear : redLed, CreateScale(.007f, .006f, 1)
                * CreateTranslation(x, 1.077f, engineRpm > (i + 1) * 490 ? -.495f : -.51f) * frame, Carbon, RenderPass.Color);
        }
        float pedal = Abs(float.Lerp(last.Pedal, car.Pedal, blend));
        for (int i = 0; i < 10; i++)
            pieces.Add(i < 8 ? trip : gear, CreateScale(.0058f, .014f, 1)
                * CreateTranslation(.116f + .0076f * i, .987f, pedal > (i + .5f) / 10 ? -.39f : -.409f) * frame,
                Carbon, RenderPass.Color);
        void Warning(float x, bool active) => pieces.Add(redLed, CreateScale(.03f, .007f, 1)
            * CreateTranslation(x, .9495f, active ? -.39f : -.409f) * frame, Carbon, RenderPass.Color);
        Warning(.129f, car.Slide);
        Warning(.173f, car.Damage > 0);
        var steering = CreateScale(.958f) * CreateRotationZ(-float.Lerp(previousWheelTurn, wheelTurn, blend))
            * CreateRotationX(-.27f) * CreateTranslation(-.334f, 1.014f, -.253f) * frame;
        Place(controls, steering);
        Place(car.Model switch { 2 => classicWheel, 3 => sprintWheel, _ => standardWheel }, steering);
        if (car.Model != 2) Place(switchPods, steering);
        if (car.Model == 3)
            for (int i = 0; i < 9; i++)
                pieces.Add(i < 5 ? trip : i < 7 ? gear : redLed, CreateScale(.009f, .006f, 1) *
                    CreateTranslation(.011f * (i - 4), .056f, engineRpm >= 3800 + i * 420 ? .024f : .018f) * steering,
                    Carbon, RenderPass.Color);
        pieces.Add(hubBadges[car.Model], CreateTranslation(0, -.009f, .028f) * steering,
            car.Model >= 2 ? paint : Amber, RenderPass.Color);
        Vector4 sleeve = car.Model switch { 1 => new(.47f, .022f, .009f, 1), 2 => new(.009f, .18f, .085f, 1), _ => paint };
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
            pieces.Add(cuff, axis * CreateTranslation(wrist), sleeve);
            Cuff(.041f, .007f, .006f, Snow);
            Cuff(.041f, .014f, .002f, Amber);
            Cuff(.043f, .043f, .015f, Carbon);
            Cuff(.044f, .043f, .002f, Amber);
        }
        pieces.AppendTo(scene);
    }
}
