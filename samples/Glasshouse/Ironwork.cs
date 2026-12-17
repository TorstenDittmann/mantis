using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static System.Numerics.Vector3;

namespace MantisProject;

internal sealed partial class Conservatory
{
    private const int Iron = 0x193238, Verdigris = 0x336561, Brass = 0xd49a43, Bronze = 0x785036;
    private const float Radius = 5.3f, Rise = 4.25f, Spring = 3.05f;
    private static Vector3 Roof(float step, float z, float inset = 0)
    {
        float a = MathF.PI * step / 20;
        return new((Radius - inset) * Cos(a), Spring + (Rise - inset) * Sin(a), z);
    }

    private void BuildHall()
    {
        // The main ribs sit below the glazing bars. Each bay has a lighter intermediate rib.
        for (int z = -12; z <= 12; z += 3)
        {
            foreach (int side in Signs)
            {
                var foot = new Vector3(side * Radius, 0, z);
                _round.Add(foot + 1.5f * UnitY, new(.29f, 3, .29f), Verdigris);
                _cube.Add(foot + .4f * UnitY, new(.43f, .8f, .45f), Iron);
                _cube.Add(foot + Spring * UnitY, new(.54f, .18f, .52f), Verdigris);
                foreach (float y in new[] { .8f, .87f, 2.66f, 2.87f, 3.16f })
                    _round.Add(foot + y * UnitY, new(.414f, .067f, .414f), Brass);
                if (z == 12) continue;
                for (int column = 0; column < 2; column++)
                {
                    var p = foot + 1.5f * column * UnitZ;
                    Bar(p, p + UnitY * Spring, .074f, Iron);
                    for (int row = 0; row < 2; row++)
                    {
                        var v = p + UnitY * (.75f + row * 1.15f);
                        Bar(v, v + 1.5f * UnitZ, .05f, Iron);
                        Panel(v, 1.5f * UnitZ, 1.15f * UnitY, row == 0 ? 0x22afa1 : 0x9de6df, .22f);
                    }
                }
            }

            for (int k = 0; k < 20; k++)
            {
                var p = Roof(k, z);
                var q = Roof(k + 1, z);
                Bar(p, q, .15f, Iron, .17f);
                Bar(Roof(k, z, .42f), Roof(k + 1, z, .42f), .09f, Verdigris, .13f);
                Bar(p, Roof(k, z, .42f), .06f, Bronze);
                // Roundels, keystones and brass edges in the spandrels.
                var x = Normalize(q - p);
                var y = Cross(UnitZ, x);
                var mid = (p + q) * .5f;
                Arc(mid + .207f * y, x * .158f, y * .158f, 10, .031f, Iron);
                Bar(p + UnitZ * .09f, q + UnitZ * .09f, .026f, Brass);
                if (z == 12) continue;
                Bar(p, p + 3 * UnitZ, k % 5 == 0 ? .098f : .052f, Iron);
                Bar(p + 1.5f * UnitZ, q + 1.5f * UnitZ, .048f, Verdigris);
                for (int m = 0; m < 2; m++)
                {
                    int color = k is 0 or 19 ? 0x34b3aa : k is 9 or 10 ? 0xffd489 : 0x85cfec;
                    Panel(p + 1.5f * m * UnitZ, q - p, 1.5f * UnitZ, color,
                        k is 0 or 19 ? .46f : Range(.13f, .26f));
                }
            }
            var joint = Roof(10, z, .33f);
            _cube.Add(joint, new(.26f, .58f, .29f), Brass);
            Bar(joint, joint - UnitY * .77f, .047f, Bronze);
            Lamp(joint - UnitY * .82f, .77f);
        }
        Fanlight();
        // Beyond the glass, layers of hazy cypresses give parallax to the exterior.
        var trees = new Shapes(new(_bulb.Mesh.Vertices, _bulb.Mesh.Indices));
        _cube.Add(new(0, -.65f, 0), new(72, .46f, 72), 0x4b7858);
        for (int i = 0; i < 115; i++)
        {
            var p = i < 50 ? new Vector3(Range(-29, 29), 0, Range(-32, -19)) :
                new Vector3(Signs[i % 2] * Range(9, 27), 0, Range(-18, 16));
            float h = Range(2.8f, 10);
            int color = _random.Next(2) == 0 ? 0x415f59 : 0x21464b;
            trees.Add(p + .42f * h * UnitY, new(h * .38f, h + 1, h * .38f), color);
        }
        _static.Add(new(trees.Mesh, trees.Items.ToArray()) { Passes = RenderPass.Color });
        foreach (int side in Signs)
        {
            _cube.Add(new(side * Radius, .21f, 0), new(.22f, 1.12f, 24), Verdigris);
            _cube.Add(new(side * Radius, .76f, 0), new(.25f, .057f, 24), Brass);
        }
    }

    private void Fanlight()
    {
        var hub = new Vector3(0, Spring, -12);
        _cube.Add(new(0, .21f, -12), new(Radius * 2, 1.25f, .23f), Verdigris);
        _cube.Add(new(0, .85f, -12), new(Radius * 2, .07f, .32f), Brass);
        _cube.Add(new(0, 2.35f, -12), new(Radius * 2, .063f, .09f), Iron);
        for (int i = -6; i < 6; i++)
        {
            var p = hub + UnitX * (i * Radius / 6);
            Bar(p, p - Spring * UnitY, .093f, Iron);
            var arch = p + UnitX * (Radius / 12) - .7f * UnitY;
            Arc(arch, UnitX * (Radius / 12), UnitY * .7f, 12, .05f, Verdigris, 0, MathF.PI);
            Arc(arch + UnitY * .28f, UnitX * .186f, UnitY * .255f, 12, .045f, Brass);
            Panel(p, UnitX * Radius / 6, -Spring * UnitY, 0x49bbb5, .37f);
        }
        Bar(hub - Radius * UnitX, hub + Radius * UnitX, .14f, Iron);
        for (int j = 1; j <= 3; j++)
            Arc(hub, j * 1.26f * UnitX, j * 1.26f * UnitY, 40, .081f, Verdigris, 0, MathF.PI);

        for (int i = 0; i < 20; i++)
        {
            var u = new Vector3(Cos(i * MathF.PI / 20), Sin(i * MathF.PI / 20), 0);
            var v = new Vector3(Cos((i + 1) * MathF.PI / 20), Sin((i + 1) * MathF.PI / 20), 0);
            Bar(hub, Roof(i, -12), .043f, Iron);
            for (int j = 0; j < 4; j++)
            {
                var a = hub + u * (j * 1.26f);
                var b = hub + v * (j * 1.26f);
                var c = j == 3 ? Roof(i + 1, -12) : b + v * 1.26f;
                var d = j == 3 ? Roof(i, -12) : a + u * 1.26f;
                int color = j switch { 0 => 0xffcb6a, 1 => 0x48cbc2, 2 => 0x3096ad, _ => 0xe99a48 };
                _panes.Add(new(a, b, c, d, Rgb(color, i % 2 == 0 ? .65f : .43f), Tile.Glass));
            }
            var spoke = (u + v) * .5f;
            Arc(hub + 3.15f * spoke, Cross(UnitZ, spoke) * .234f, spoke * .62f, 14, .045f, Brass);
        }
    }

    private void Lamp(Vector3 at, float scale)
    {
        _bulb.Add(at, new Vector3(.26f, .42f, .26f) * scale, 0xffc278);
        foreach (int side in Signs)
            _round.Add(at + side * .196f * scale * UnitY, new Vector3(.28f, .067f, .28f) * scale, Bronze);
        _glows.Add((at, scale * 1.4f));
    }

    private void Walkway()
    {
        _cube.Add(new(0, -.34f, 0), new(13, .32f, 24), 0x213736);
        _cube.Add(new(0, -.09f, 3), new(3.2f, .15f, 18), 0x363634);
        var stone = new Shapes(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Street });
        int[] limestone = [0xa7957c, 0xb9a78e, 0xa99d89, 0x938978];
        for (int row = -8; row < 20; row++)
        {
            float z = row * .6f + .3f;
            for (int col = -2; col <= 2; col++)
            {
                float x = col * .48f;
                stone.Add(new(x, -.038f, z), new(.469f, .075f, .588f), limestone[_random.Next(4)]);
                if (col == 0 && row % 2 == 0)
                {
                    _cube.Add(new(x, .001f, z), new(.27f, .005f, .27f), Verdigris, MathF.PI / 4);
                    _cube.Add(new(x, .004f, z), new(.15f, .005f, .15f), Brass, MathF.PI / 4);
                }
            }
            foreach (int side in Signs)
            {
                stone.Add(new(side * 1.33f, -.04f, z), new(.25f, .08f, .587f), Iron);
                _cube.Add(new(side * 1.33f, .002f, z), new(.1f, .005f, .1f), Brass, MathF.PI / 4);
                stone.Add(new(side * 1.59f, -.06f, z), new(.24f, .15f, .59f), 0x82705a);
            }
        }
        _static.Add(new(stone.Mesh, stone.Items.ToArray()));
        foreach (int side in Signs)
        {
            _cube.Add(new(1.46f * side, .005f, 3), new(.032f, .02f, 18), Brass);
            _cube.Add(new(2.71f * side, .08f, 0), new(.24f, .47f, 24), Bronze);
            _cube.Add(new(2.71f * side, .32f, 0), new(.29f, .07f, 24), 0xbf9b71);
            _cube.Add(new(4.1f * side, .02f, 0), new(2.6f, .42f, 24), 0x2e3829);
            for (int i = -1; i <= 3; i++)
            {
                var p = new Vector3(1.59f * side, 0, 3 * i - .54f);
                _round.Add(p + UnitY * .32f, new(.13f, .64f, .13f), Iron);
                _round.Add(p + UnitY * .16f, new(.22f, .32f, .22f), Verdigris);
                _round.Add(p + UnitY * .36f, new(.2f, .1f, .2f), Brass);
                Lamp(p + UnitY * .82f, 1);
            }
        }
        var water = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Water };
        _static.Add(new(water, [new(CreateScale(5.6f, .04f, 24) * CreateTranslation(0, -.117f, 0),
            Rgb(0x1e8c84))]) { Passes = RenderPass.Color });
    }

    private Mesh _armillary = null!;

    private void BuildInstrument()
    {
        foreach (var (diameter, y, height, color) in new[]
        {
            (3.45f, .04f, .37f, Iron), (3.16f, .24f, .1f, Brass), (2.99f, .31f, .1f, Verdigris),
            (1.36f, .49f, .34f, Iron), (1.12f, .7f, .15f, Brass), (.69f, 1f, .61f, Verdigris),
            (1.28f, 1.27f, .13f, Bronze), (1.22f, 1.38f, .10f, Brass)
        })
            _round.Add(new(0, y, Center.Z), new(diameter, height, diameter), color);
        Arc(Center, UnitX * 1.43f, UnitY * 1.43f, 72, .104f, Brass, depth: .16f);
        Arc(Center, UnitX * 1.55f, UnitY * 1.55f, 72, .043f, Verdigris);
        for (int i = 0; i < 60; i++)
        {
            float a = i * MathF.Tau / 60;
            var radial = new Vector3(Sin(a), Cos(a), 0);
            bool major = i % 5 == 0;
            var p = Center + .093f * UnitZ;
            Bar(p + radial * 1.46f, p + radial * (major ? 1.32f : 1.397f), major ? .046f : .018f, Bronze);
            if (major) _bulb.Add(p + radial * 1.52f, new(.089f), 0xffbc6b);
        }
        for (int i = 0; i < 18; i++)
            _round.Add(Center + Radial(i * MathF.Tau / 18) * .36f - UnitY * 1.89f, new(.047f, .49f, .047f), Brass);
        _bulb.Add(Center, new(1.06f), 0xffd188);
        _glows.Add((Center, 4.8f));

        // Bake the orbiting hoops into one rigid mesh, with a local origin at the sun.
        int start = _cube.Items.Count;
        var axis = new Vector3(.36f, .93295f, 0);
        var equator = Cross(axis, UnitZ);
        Bar(-axis * 1.47f, axis * 1.47f, .063f, Bronze);
        for (int i = 0; i < 3; i++)
        {
            float latitude = i * .55f - .55f;
            float size = 1.25f * Cos(latitude);
            Arc(axis * (1.25f * Sin(latitude)), size * equator, size * UnitZ, 60, i == 1 ? .077f : .04f, Brass);
        }
        Arc(Zero, axis * 1.25f, (UnitZ + equator) * .884f, 60, .062f, Verdigris);
        Arc(Zero, axis * 1.25f, (UnitZ - equator) * .884f, 60, .062f, Brass);
        var hoops = new Triangles();
        for (int i = start; i < _cube.Items.Count; i++) hoops.Append(_cube.Items[i]);
        _cube.Items.RemoveRange(start, _cube.Items.Count - start);
        _armillary = hoops.Finish();
    }
}
