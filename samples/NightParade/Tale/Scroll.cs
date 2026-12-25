using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>
/// The picture scroll as one holds it: two rolls, the paper between them, and the hands around the rolls. The paper stands flat before the eyes,
/// so that <see cref="Page"/> can write on it with <see cref="Ink"/>, and only bends where it goes onto the rolls.
/// </summary>
internal sealed class Scroll
{
    /// <summary>Metres from the eyes, and the size of the open paper.</summary>
    public const float Away = .42f, High = .385f, Roll = .0205f;
    private static ShaderMaterial? _washi, _lacquer, _brass, _silk;
    private static Mesh? _rolled, _core, _cap, _band;
    private Mesh? _sheet; private float _sheetWide = -1;

    /// <summary>From 0, closed and out of sight, to 1, open.</summary>
    public float Open { get; private set; }
    /// <summary>How far the paper has been rolled on, in leaves.</summary>
    public float Along { get; private set; }
    /// <summary>Half of the visible paper in metres, and where its middle is now.</summary>
    public float Half { get; private set; }
    public Vector2 Middle { get; private set; }
    /// <summary>Half of the paper when it is wide open.</summary>
    public float Full { get; private set; } = .39f;
    /// <summary>Width of the picture by its height. The words tell it.</summary>
    public float Aspect = 16 / 9f;
    private float _was, _turned;
    public bool Seen => Open > .004f;
    /// <summary>Until here the hands put the sword away, and from here on they bring up the scroll.</summary>
    public const float Lift = .22f;

    private static float Ease(float t) => t * t * (3 - 2 * t);

    /// <summary>Lift it, unroll it, roll it on. Time is in seconds and only the picture knows it.</summary>
    public void Move(bool reading, int leaf, float time)
    {
        float pass = Math.Clamp(time - _was, 0, 1); _was = time;
        if (!Seen) Along = leaf;
        Open = Math.Clamp(Open + (reading ? pass / .65f : -pass / .32f), 0, 1);
        float before = Along; Along += (leaf - Along) * (1 - MathF.Exp(-pass * 6.5f)); if (MathF.Abs(leaf - Along) < .0005f) Along = leaf; _turned += (Along - before) * 9;
        Full = MathF.Min(.405f, Away * MathF.Tan(.61f) * Aspect - .115f);
        Half = float.Lerp(.035f, Full, Ease(Math.Clamp((Open - .45f) / .55f, 0, 1)));
        float up = Ease(Math.Clamp((Open - Lift) / .40f, 0, 1)), breath = MathF.Sin(time * 1.5f);
        Middle = new(.0012f * MathF.Sin(time * .9f), -.012f - .46f * (1 - up) + .0018f * breath);
    }

    private static void Make()
    {
        if (_washi != null) return;
        _washi = Matter.Of("washi", new Wear(.35f, .5f) { Tint = new(1, .86f, .62f, 1), Uneven = .7f, Relief = .8f, Both = true });
        _silk = Matter.Of("canvas", new Wear(.3f, .4f) { Tint = new(.10f, .13f, .24f, .15f), Both = true }, .35f);
        _lacquer = Matter.Of("lacquer", new Wear(.2f, .6f) { Tint = new(.30f, .035f, .02f, .2f) }); _brass = Matter.Of("brass", new Wear(.4f, .5f));
        _rolled = Matter.Dress(Solid.Cylinder(Roll, High, 28).Mesh, _washi); _core = Matter.Dress(Solid.Cylinder(.0092f, High + .075f, 20).Mesh, _lacquer);
        _cap = Matter.Dress(Solid.Cylinder(.0125f, .012f, 24).Mesh, _brass); _band = Matter.Dress(Solid.Cylinder(Roll * 1.012f, .015f, 28).Mesh, _silk);
    }

    // The sheet from roll to roll. It leaves each roll at its back and comes forward to the flat part. Its light ripples a little, its shape does not.
    private Mesh Sheet()
    {
        if (_sheet != null && MathF.Abs(_sheetWide - Half) < .0004f) return _sheet;
        const int Nx = 72, Ny = 14; var points = new Vertex[(Nx + 1) * (Ny + 1)]; var corners = new List<uint>();
        float reach = Half - Roll * .6f;
        for (int j = 0; j <= Ny; j++) for (int i = 0; i <= Nx; i++)
        {
            float u = i / (float)Nx * 2 - 1, x = u * reach, y = (.5f - j / (float)Ny) * High, near = Math.Clamp((reach - MathF.Abs(x)) / .045f, 0, 1), z = -.012f * (1 - near) * (1 - near), slope = .53f * (1 - near) * MathF.Sign(x);
            var normal = Vector3.Normalize(new(slope + .05f * MathF.Sin(x * 31 + y * 5) + .03f * MathF.Sin(x * 77 - y * 13), .03f * MathF.Sin(y * 27 + x * 9), 1));
            points[j * (Nx + 1) + i] = new(new(x, y, z), normal, Vector4.One, new(x + .31f, -y));
        }
        for (uint j = 0; j < Ny; j++) for (uint i = 0; i < Nx; i++) { uint a = j * (Nx + 1) + i, b = a + 1, c = a + Nx + 1, d = c + 1; corners.AddRange([a, c, b, b, c, d]); }
        _sheetWide = Half; return _sheet = new Mesh(points, [.. corners]) { Shading = _washi };
    }

    /// <summary>Draw it with the hands that hold it. <paramref name="eyes"/> goes from the space of the eyes to the world.</summary>
    public void Draw(Canvas canvas, Limbs limbs, in Matrix4x4 eyes)
    {
        Make(); var middle = new Vector3(Middle, -Away); var at = eyes;
        void Put(Mesh mesh, Matrix4x4 local) => canvas.Scene.Batches.Add(new(mesh, [new(local * at, Vector4.One)]) { FirstPerson = true, Layers = Limbs.Layer });
        Put(Sheet(), Matrix4x4.CreateTranslation(middle));
        foreach (int s in (int[])[-1, 1])
        {
            var roll = middle + new Vector3(s * (Half + Roll * .35f), 0, -.004f); var turn = Matrix4x4.CreateRotationY(-s * Half * 40 + _turned);
            Put(_rolled!, turn * Matrix4x4.CreateTranslation(roll)); Put(_core!, turn * Matrix4x4.CreateTranslation(roll));
            foreach (int e in (int[])[-1, 1]) { Put(_cap!, turn * Matrix4x4.CreateTranslation(roll + new Vector3(0, e * (High / 2 + .034f), 0))); Put(_band!, turn * Matrix4x4.CreateTranslation(roll + new Vector3(0, e * (High / 2 - .009f), 0))); }
        }
        Vector3 Held(int s) => middle + new Vector3(s * (Half + Roll * .35f), -.085f, -.004f);
        limbs.Rods(canvas.Scene, eyes, Held(1), Held(-1), Roll);
    }

    /// <summary>At night one reads by the lantern, which is lifted a little for it. Its light falls on the paper and the hands alone.</summary>
    public void Light(Canvas canvas, Vector3 eye, Vector3 right, Vector3 up, Vector3 front, bool reading, float hour)
    {
        // The eyes still see by the last daylight at dusk, and then the same flame would be far too bright.
        float late = Math.Clamp((hour > 12 ? hour - 18 : 6.1f - hour) / 1.8f, 0, 1), t = canvas.Time, beat = float.Lerp(.14f, 1, late * late) * (1 + .05f * MathF.Sin(t * 11) + .03f * MathF.Sin(t * 23));
        canvas.Lights.Add(LocalLight.Point(eye - right * .20f + up * .13f - front * .16f, new Vector3(1, .62f, .32f) * .088f * beat * (reading ? 1 : Ease(Open)), 1.8f) with { Scatter = 0, Layers = Limbs.Layer });
    }
}
