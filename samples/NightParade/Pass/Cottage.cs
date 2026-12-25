using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>A house of the winter village: the carpenters of the whole island build alike, and what makes it a house of the pass is what lies on it and hangs from it.</summary>
internal sealed class Cottage
{
    public readonly Townhouse House; public readonly Homestead At; public readonly Vector3 Middle; private readonly float _round;
    private readonly House _near, _far, _day, _night, _dayFar, _nightFar, _shade; private readonly Lazy<Mesh> _snow;

    /// <param name="dress">What stands before it and on it, besides the house itself.</param>
    /// <param name="warm">What a warm place leaves of the snow on its roof, from 0 to 1.</param>
    public Cottage(Townhouse house, Vector3 at, float turn, Action<Maker, Maker>? dress = null, Func<float, float, float>? warm = null)
    {
        var h = House = house; At = new() { House = null!, At = at with { Y = 0 }, Turn = turn }; Middle = At.On(0, 0, 0); _round = Sqrt(h.X * h.X + h.Z * h.Z) + 1; int name = h.Seed; float eave = h.Z + 1.02f, side = h.X + .62f;
        Draft<(Maker Shell, Maker Fine, Maker Day, Maker Night)> Build(bool coarse) => new(() =>
        {
            Maker shell = new(), fine = new(), day = new(), night = new(); h.Coarse = coarse; h.Build(shell, fine, day, night);
            // The leaf that is open has been pushed behind the other one.
            if (h.Opens && !coarse) for (int i = 0; i < h.Front.Length; i++) if (h.Front[i] == Opening.Door) { foreach (var m in (Maker[])[shell, day, night]) m.At = Matrix4x4.CreateTranslation(.80f, 0, -.035f); h.Leaf(shell, day, night, i, 0); foreach (var m in (Maker[])[shell, day, night]) m.At = Matrix4x4.Identity; }
            if (coarse) return (shell, new(), day, night); if (dress != null) dress(shell, fine); else Dress.House(h, shell, fine);
            foreach (int s in (int[])[-1, 1]) Snow.Icicles(fine, new(-side, Roof(eave) - .04f, s * eave), new(side, Roof(eave) - .04f, s * eave), .75f, name + s); Snow.Icicles(fine, new(-h.X - .3f, Townhouse.First + .02f, h.Z + 1.10f), new(h.X + .3f, Townhouse.First + .02f, h.Z + 1.10f), .40f, name + 5, .14f); return (shell, fine, day, night);
        });
        var near = Build(false); var far = Build(true); House Of(string part, Func<(Maker Shell, Maker Fine)> from) => new($"yunomori-{part}-{name}", (shell, fine, _) => { var (a, b) = from(); shell.Take(a); fine.Take(b); }, _round);
        _near = Of("near", () => (near.Value.Shell, near.Value.Fine)); _far = Of("far", () => (far.Value.Shell, new())); _day = Of("day", () => (near.Value.Day, new())); _night = Of("night", () => (near.Value.Night, new())); _dayFar = Of("day-far", () => (far.Value.Day, new())); _nightFar = Of("night-far", () => (far.Value.Night, new())); _shade = Of("shade", () => { var m = new Maker(); h.Shade(m); return (m, new()); });
        _snow = new(() =>
        {
            var snow = new Snow(); uint seed = 900 + (uint)name * 7; float over = .10f; float Ridge(float z) => Roof(Sqrt(z * z + .10f)); snow.Load(-side - over, side + over, -eave - over, eave + over, (_, z) => Ridge(z), .46f, seed, warm);
            // On the small roof over the doors lies what has slid down from the large one.
            snow.Load(-h.X - .40f, h.X + .40f, h.Z + .06f, h.Z + 1.20f, (_, z) => Townhouse.First + .33f - .23f * (z - h.Z), .30f, seed + 4); return snow.Done();
        });
    }
    /// <summary>How high the roof is, some way from the ridge.</summary>
    public float Roof(float z) => House.Plate + .17f + (House.Z - Abs(z)) * .40f;

    public void Draw(Canvas canvas, bool lit, float glow)
    {
        if (!canvas.Sees(Middle, _round * 1.5f, 700)) return; var at = At.Place; bool close = Vector3.Distance(canvas.Eye, Middle) < _round + 10; (close ? _near : _far).Draw(canvas, at, RenderPass.Color);
        (lit ? close ? _night : _nightFar : close ? _day : _dayFar).Draw(canvas, at, RenderPass.Color, light: lit ? glow : 1); _shade.Draw(canvas, at, RenderPass.Shadow); canvas.Scene.Batches.Add(new(_snow.Value, [new(at, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-snow-" + House.Seed, ShadowCascades = close ? 0b0011 : 0, Layers = Shades.Fine });
    }
}
