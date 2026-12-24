using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>What the instruments and windows of the bridge show.</summary>
/// <param name="Power">1 with power, 0 in the dark.</param>
/// <param name="Sheet">How hard water hit the windows.</param>
/// <param name="Since">Seconds since it did.</param>
/// <param name="Danger">Bearing of a wave to watch, from the bow to starboard, or NaN.</param>
internal readonly record struct Panel(float Speed, float Rudder, float Order, float Engine, float Heel, float Trim, float Wind, float Turning,
    float Power, float Rain, float Sheet, float Since, float Danger, Vector2 Place, Vector2 Way, float Time);

/// <summary>The room behind the windows: Art/bridge.py with its moving parts, instruments and wet glass.</summary>
internal sealed class Bridge
{
    /// <summary>Seconds a wiper needs there and back.</summary>
    private const float Stroke = 1.7f;
    /// <summary>What closes the room against the light outside casts shadows. The things in it do not.</summary>
    private readonly List<Mesh> _shell = [], _things = [];
    private readonly Mesh _glass, _radar, _chart, _conning, _dial, _night;
    private readonly Mesh[] _wheel, _lever, _wiper, _quadrant, _flask, _jug, _bottle, _glasses, _clip, _cord, _shade;
    private readonly Mesh _bulb;
    private readonly Mesh _marks;
    private readonly Radar _echo = new();

    public Bridge()
    {
        var room = Models.Split("bridge", "room");
        Mesh Take(string material, string surface, MaterialState state = default)
        {
            var part = room.Single(p => p.Material == material);
            room.Remove(part);
            return Models.With(part.Mesh, Models.Assets.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), state));
        }
        _glass = Take("glass", "glass", new() { Blend = MaterialBlend.Premultiplied, DepthWrite = false, Cull = MaterialCull.None, Fog = false, Order = 5 });
        _glass = Models.With(_glass, _glass.Shading!.With("foam", Ocean.Foam));
        _radar = Take("radar", "radar");
        _radar = Models.With(_radar, _radar.Shading!.With("echo", new TextureMap(_echo.Picture, WrapS: 33071, WrapT: 33071, MinFilter: 9729)));
        _chart = Take("chart", "chart");
        _chart = Models.With(_chart, _chart.Shading!.With("picture", new TextureMap(Chart.Draw(), WrapS: 33071, WrapT: 33071, Anisotropy: 4)));
        _conning = Take("conning", "conning");
        _dial = Take("dial", "dial");
        _night = Take("night", "glow", new() { Fog = false });
        foreach (var part in room) (part.Material is "wall" or "floor" or "trim" or "desk" ? _shell : _things).Add(part.Mesh);
        (_wheel, _lever, _wiper) = (Models.Part("bridge", "wheel"), Models.Part("bridge", "lever"), Models.Part("bridge", "wiper"));
        var quadrant = Models.Split("bridge", "quadrant");
        _marks = Models.With(quadrant.Single(p => p.Material == "night").Mesh, _night.Shading!);
        _quadrant = [.. quadrant.Where(p => p.Material != "night").Select(p => p.Mesh)];
        (_flask, _jug, _bottle) = (Models.Part("bridge", "flask"), Models.Part("bridge", "jug"), Models.Part("bridge", "bottle"));
        (_glasses, _clip, _cord) = (Models.Part("bridge", "glasses"), Models.Part("bridge", "clip"), Models.Part("bridge", "cord"));
        var lamp = Models.Split("bridge", "lamp");
        _bulb = Models.With(lamp[^1].Mesh, _night.Shading!);
        _shade = [.. lamp.SkipLast(1).Select(p => p.Mesh)];
    }

    /// <summary>Hooks in the ceiling: the lamp over the console, the lamp over the chart table, and the cord of a handset.</summary>
    public static readonly Vector3 Lamp = new(-62.62f, 30.93f, -.86f), Table = new(-70.4f, 30.93f, 4.6f), Cord = new(-62.70f, 30.93f, 1.12f);

    /// <summary>Which way something hangs, in the ship's own frame.</summary>
    public static Vector3 Down(in Swing before, in Swing now, float blend)
    {
        var lean = Vector2.Lerp(before.Lean, now.Lean, blend);
        return Vector3.Normalize(new(lean.Y, -1, lean.X));
    }

    public void Append(Scene scene, Matrix4x4 at, in Panel panel, in Unrest before, in Unrest now, float blend, ReadOnlySpan<Echo> echoes)
    {
        void Solid(IEnumerable<Mesh> meshes, Matrix4x4 local, RenderPass pass = RenderPass.Color)
        {
            Instance[] here = [new(local * at, Vector4.One)];
            foreach (var mesh in meshes) scene.Batches.Add(new(mesh, here) { Passes = pass });
        }
        void Lit(Mesh mesh, Matrix4x4 local, Vector4 a, Vector4 b = default, RenderPass pass = RenderPass.Color) =>
            scene.Batches.Add(new(mesh, [new(local * at, a)]) { Data = [b], Passes = pass });

        Solid(_shell, Identity, RenderPass.Both);
        Solid(_things, Identity);
        Solid(_wheel, CreateRotationX(-panel.Rudder * 2.4f) * CreateRotationZ(.42f) * CreateTranslation(-63.70f, 29.17f, 0));
        var throttle = CreateTranslation(-63.05f, 29.02f, .36f);
        Solid(_quadrant, throttle);
        Lit(_marks, throttle, new(.2f + .8f * panel.Power));
        Solid(_lever, CreateRotationZ(-panel.Order * .9f) * throttle);

        // What swings.
        void Hang(Mesh[] meshes, Vector3 hook, Vector3 down, float twist)
        {
            var axis = Vector3.Cross(-Vector3.UnitY, down);
            var lean = axis.Length() is > 1e-4f and var s ? CreateFromAxisAngle(axis / s, MathF.Asin(MathF.Min(s, 1))) : Identity;
            Solid(meshes, CreateRotationY(twist) * lean * CreateTranslation(hook));
        }
        Vector3 over = Down(before.Lamp, now.Lamp, blend), table = Down(before.Table, now.Table, blend), wire = Down(before.Cord, now.Cord, blend);
        Hang(_shade, Lamp, over, 0);
        Hang(_shade, Table, table, 1);
        Hang(_cord, Cord, wire, 2.6f * wire.X + 3.4f * wire.Z);
        var warm = new Vector4(1.7f, .95f, .38f, 1) * (panel.Power + .004f);
        foreach (var (hook, down) in new[] { (Lamp, over), (Table, table) })
        {
            var axis = Vector3.Cross(-Vector3.UnitY, down);
            Lit(_bulb, (axis.Length() is > 1e-4f and var s ? CreateFromAxisAngle(axis / s, MathF.Asin(MathF.Min(s, 1))) : Identity) * CreateTranslation(hook), warm);
        }

        // What rolls and slides.
        Span<float> z = stackalloc float[Unrest.Rovers];
        for (int i = 0; i < z.Length; i++) z[i] = float.Lerp(before.Loose[i].At, now.Loose[i].At, blend);
        Solid(_flask, CreateRotationX(z[0] / .052f) * CreateTranslation(-62.04f, 28.937f, z[0]));
        Solid(_jug, CreateRotationX(z[1] / .055f) * CreateTranslation(-62.04f, 28.940f, z[1]));
        var slope = CreateRotationZ(.26f);
        Solid(_glasses, CreateRotationY(.7f * z[2]) * slope * CreateTranslation(-63.13f, 28.955f, z[2]));
        Solid(_clip, CreateRotationY(.35f * MathF.Sin(2 * z[3])) * slope * CreateTranslation(-63.16f, 28.945f, z[3]));
        Solid(_bottle, CreateRotationX(1.6f + .8f * MathF.Sin(z[4] * 2.3f)) * CreateRotationY(.25f * MathF.Sin(z[4] * 1.1f)) * CreateTranslation(-66.6f, 28.12f, z[4]));

        // The blades of the middle windows. glass.glsl wipes the drops at the same places.
        const float Wide = 2 * 15.8f / 17;
        float side = panel.Power > 0 ? .5f - .5f * MathF.Cos(panel.Time / Stroke * MathF.Tau) : 0;
        var tilt = CreateRotationZ(-MathF.Atan2(.56f, 1.8f));
        for (int i = 5; i <= 11; i++)
            Solid(_wiper, tilt * CreateTranslation(-61.29f, 29.82f, -15.8f + Wide * (i + .06f + .88f * side)));

        float power = panel.Power, dusk = .12f + .88f * power;
        Lit(_dial, Identity, new(panel.Speed / 25 - .5f, panel.Rudder, panel.Engine, panel.Heel / .7f), new(panel.Trim / .5f, panel.Wind / 60 - 1, panel.Turning, .25f * dusk));
        _echo.Draw(panel, echoes);
        Vector4 map = new(panel.Place, panel.Way.X, panel.Way.Y);
        bool danger = float.IsFinite(panel.Danger);
        Lit(_radar, Identity, new(danger ? 1 : 0, danger ? panel.Danger : 0, 0, power), map);
        Lit(_chart, Identity, new(0, 0, 0, power), map);
        Lit(_conning, Identity, new(panel.Speed, panel.Rudder, 0, power), map);
        Lit(_night, Identity, new(.75f * power + .02f));
        Lit(_glass, Identity, new(panel.Rain, power > 0 ? Stroke : 0, panel.Sheet, 0), new(.05f * power, .008f * power, .003f * power, panel.Since), RenderPass.Transparent);
    }
}

/// <summary>Something that the radar sees: a place on the map and its size in meters.</summary>
internal readonly record struct Echo(Vector2 Place, float Size, float Strength);

/// <summary>Paints the echoes into a picture, with the bow up. Art/display.glsl adds the beam and the rings.</summary>
internal sealed class Radar
{
    private const int Size = 128;
    /// <summary>The edge of the picture lies this far away, in meters.</summary>
    public const float Range = 1600;
    public Atlas Picture { get; } = new(Size, Size, new byte[Size * Size * 4]);
    private readonly float[] _values = new float[Size * Size];

    public void Draw(in Panel panel, ReadOnlySpan<Echo> echoes)
    {
        Array.Clear(_values);
        foreach (var echo in echoes)
        {
            var to = echo.Place - panel.Place;
            Vector2 p = new(Vector2.Dot(to, new(-panel.Way.Y, panel.Way.X)), -Vector2.Dot(to, panel.Way));
            p = (p / Range * .5f + new Vector2(.5f)) * Size;
            float radius = MathF.Max(echo.Size / Range * .5f * Size, .8f);
            for (int y = Math.Max(0, (int)(p.Y - radius - 1)); y <= Math.Min(Size - 1, (int)(p.Y + radius + 1)); y++)
                for (int x = Math.Max(0, (int)(p.X - radius - 1)); x <= Math.Min(Size - 1, (int)(p.X + radius + 1)); x++)
                {
                    float d = Vector2.Distance(p, new(x + .5f, y + .5f));
                    ref float v = ref _values[y * Size + x];
                    v = MathF.Max(v, echo.Strength * Math.Clamp(radius + .7f - d, 0, 1));
                }
        }
        for (int i = 0; i < _values.Length; i++) Picture.Pixels[i * 4] = (byte)(MathF.Min(_values[i], 1) * 255);
        Picture.MarkPixelsChanged();
    }
}

/// <summary>The sea chart on the second screen: 5,600 by 2,800 meters, with the route to North Haven.</summary>
internal static class Chart
{
    public const int Wide = 1024, High = 512;
    public static readonly Vector2 Corner = new(-400, -1400), Span = new(5600, 2800);

    public static Atlas Draw()
    {
        var pixels = new byte[Wide * High * 4];
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                var at = Corner + new Vector2((x + .5f) / Wide, (y + .5f) / High) * Span;
                float land = Harbour.Land(at);
                Vector3 c = land > 0 ? new(.62f, .50f, .24f) : land > -140 ? new(.18f, .36f, .46f) : land > -420 ? new(.09f, .21f, .30f) : new(.035f, .09f, .15f);
                if (MathF.Abs(land) < 7) c = new(.9f, .8f, .5f);
                // The way in: a dashed line.
                if (MathF.Abs(at.Y - Harbour.Route(at.X)) < 5 && at.X > 0 && at.X < Harbour.Berth.X && (int)(at.X / 40) % 2 == 0) c = new(.75f, .2f, .5f);
                int i = (y * Wide + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)(c.X * 255), (byte)(c.Y * 255), (byte)(c.Z * 255), 255);
            }
        return new(Wide, High, pixels);
    }
}
