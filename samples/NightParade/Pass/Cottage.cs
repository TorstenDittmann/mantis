using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>A house of the winter village: the carpenters of the whole island build alike, and what makes it a house of the pass is what lies on it and hangs from it.</summary>
internal sealed class Cottage
{
    public readonly Townhouse House; public readonly Homestead At; public readonly Vector3 Middle; private readonly float _round;
    private readonly House _near, _far, _day, _night, _dayFar, _nightFar, _shade; private readonly Lazy<Mesh> _snow; private readonly Func<Maker> _plain; private readonly Func<float, float, float>? _warm;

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
            foreach (int s in (int[])[-1, 1]) Snow.Icicles(fine, new(-side, Roof(eave) - .06f, s * (eave + .15f)), new(side, Roof(eave) - .06f, s * (eave + .15f)), .75f, name + s); Snow.Icicles(fine, new(-h.X - .3f, Townhouse.First + .02f, h.Z + 1.42f), new(h.X + .3f, Townhouse.First + .02f, h.Z + 1.42f), .40f, name + 5, .14f); return (shell, fine, day, night);
        });
        var near = Build(false); var far = Build(true); House Of(string part, Func<(Maker Shell, Maker Fine)> from) => new($"yunomori-{part}-{name}", (shell, fine, _) => { var (a, b) = from(); shell.Take(a); fine.Take(b); }, _round);
        _near = Of("near", () => (near.Value.Shell, near.Value.Fine)); _far = Of("far", () => (far.Value.Shell, new())); _day = Of("day", () => (near.Value.Day, new())); _night = Of("night", () => (near.Value.Night, new())); _dayFar = Of("day-far", () => (far.Value.Day, new())); _nightFar = Of("night-far", () => (far.Value.Night, new())); _shade = Of("shade", () => { var m = new Maker(); h.Shade(m); return (m, new()); });
        _near.Joined = _day.Joined = _night.Joined = float.PositiveInfinity; _far.Joined = _dayFar.Joined = _nightFar.Joined = _shade.Joined = 0; _plain = () => far.Value.Shell; _warm = warm; _snow = new(() => { var snow = new Snow(); Lie(snow, Turned); return snow.Done(.45f); });
        if (Row.Of(name) is { } row) { row.Houses.Add(this); Row.All.Houses.Add(this); }
    }

    private Matrix4x4 Turned => At.Place * Matrix4x4.CreateTranslation(-At.Place.Translation);
    /// <summary>The snow on its two roofs. It is turned while it is made, since its shader reads the slope in the directions of the world.</summary>
    private void Lie(Snow snow, Matrix4x4 at, Func<float, float, float>? left = null)
    {
        var h = House; snow.At = at; uint seed = 900 + (uint)h.Seed * 7; const float over = .10f; float eave = h.Z + 1.02f, side = h.X + .62f; const float out_ = .24f;
        // It is thickest at the eaves, where it creeps out over the edge and curls.
        float Full(float x, float z) => (1 + .95f * Exp(-Pow((eave - Abs(z)) / .60f, 2))) * Min(_warm?.Invoke(x, z) ?? 1, left?.Invoke(x, z) ?? 1); snow.Load(-side - over - .10f, side + over + .10f, -eave - out_, eave + out_, (x, z) => h.Lies(x, Sqrt(z * z + .06f)) - .05f, .52f, seed, Full, .42f);
        // On the small roof over the doors lies what has slid down from the large one.
        snow.Load(-h.X - .62f, h.X + .62f, h.Z + .06f, h.Z + 1.54f, (_, z) => Townhouse.First + .58f - .324f * (z - h.Z), .34f, seed + 4);
    }

    /// <summary>Houses that stand together are one thing from afar: one mesh for each material, one for their snow, and one for their shadow.</summary>
    private sealed class Row(string id)
    {
        public readonly List<Cottage> Houses = []; private House? _walls, _shades; private Mesh? _load; private Vector3 _middle; private float _reach; private volatile bool _ready;
        private static readonly Row Fields = new("fields"), Upper = new("upper"), Lower = new("lower"), End = new("end"); public static readonly Row All = new("all"); public static Row[] Each => [Fields, Upper, Lower, End, All];
        public static Row? Of(int seed) => seed switch { 66 or 67 or 69 => Fields, 62 or 70 => Upper, 64 or 65 => Lower, 63 or 68 => End, _ => null };
        public static Row? Drawn(Cottage house, Vector3 eye) => Of(house.House.Seed) is not { } row ? null : All.Far(eye) ? All : row.Far(eye) ? row : null;
        private bool Far(Vector3 eye) { foreach (var h in Houses) if (h.Close(eye)) return false; return true; }

        /// <summary>Joins the houses. It is done beside the game while one is still far away, see <see cref="Coming"/>, or else in the first picture that needs it.</summary>
        public void Ready()
        {
            if (_ready) return; lock (this)
            {
                if (_ready) return;
                foreach (var h in Houses) _middle += h.At.Place.Translation / Houses.Count; foreach (var h in Houses) _reach = Max(_reach, Vector3.Distance(h.Middle, _middle) + h._round);
                Matrix4x4 In(Cottage h) => h.At.Place * Matrix4x4.CreateTranslation(-_middle); var snow = new Snow(); foreach (var h in Houses) h.Lie(snow, In(h)); _load = snow.Done(.32f);
                _walls = new($"yunomori-row-{id}", (shell, _, _) => { foreach (var h in Houses) shell.Join(h._plain(), In(h)); }, _reach); _shades = new($"yunomori-row-shade-{id}", (shell, _, _) => { foreach (var h in Houses) { var m = new Maker(); h.House.Shade(m); shell.Join(m, In(h)); } }, _reach); _ready = true;
            }
        }
        public void Ahead() { Ready(); while (_walls!.Ahead() || _shades!.Ahead()) { } }

        public void Draw(Canvas canvas, Cottage asks)
        {
            if (asks != Houses[0]) return; Ready();
            if (!canvas.Sees(_middle, _reach * 1.5f, 700)) return; var at = Matrix4x4.CreateTranslation(_middle); _walls!.Draw(canvas, at, RenderPass.Color); _shades!.Draw(canvas, at, RenderPass.Shadow);
            // Where a load has slid down each roof shows its own snow.
            foreach (var h in Houses) if (h.Torn) { foreach (var each in Houses) each.White(canvas, false); return; }
            canvas.Scene.Batches.Add(new(_load!, [new(at, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-snow-" + id, Passes = RenderPass.Color, Layers = Shades.Fine });
        }
    }
    // The snow from which loads have slid, see Skies/Thaw.cs, and the next one that is being made.
    private (long Key, Mesh? Snow) _torn; private (long Key, System.Threading.Tasks.Task<Mesh> Made)? _tears;
    private bool Torn => _torn.Snow != null;
    /// <summary>Makes the snow with gaps in it beside the game, before anybody sees it. <paramref name="left"/> is what remains at a place, from 0 to 1, along the house and away from its ridge.</summary>
    internal void Tears(long key, Func<float, float, float> left) { if (_torn.Key == key && Torn || _tears is { } on && on.Key == key) return; _tears = (key, Backstage.Run(() => { var snow = new Snow(); Lie(snow, Turned, left); return snow.Done(.6f); })); }
    /// <summary>Shows the snow with these gaps as soon as it is there. Without <paramref name="left"/> it is whole again.</summary>
    internal void Tear(long key, Func<float, float, float>? left)
    {
        if (left == null) { _torn = default; return; } Tears(key, left); if (_tears is not { } on || on.Key != key || Torn && _torn.Key == key) return; if (Show.Still) on.Made.Wait(); if (on.Made.IsCompleted) _torn = (key, on.Made.GetAwaiter().GetResult());
    }
    private void White(Canvas canvas, bool close) => canvas.Scene.Batches.Add(new(_torn.Snow ?? _snow.Value, [new(Matrix4x4.CreateTranslation(At.Place.Translation), Vector4.One)]) { StaticTransforms = true, Id = "yunomori-snow-" + House.Seed, Passes = close ? RenderPass.Both : RenderPass.Color, ShadowCascades = close ? 0b0011 : 0, Layers = Shades.Fine });
    private bool Close(Vector3 eye) => Vector3.Distance(eye, Middle) < _round + 10;

    /// <summary>How high the roof is, some way from the ridge.</summary>
    public float Roof(float z) => House.Plate + .17f + House.Rise(z);

    /// <summary>The rows that these houses are from afar, one after the other. All houses stand already.</summary>
    public static IEnumerable<Action> Rows() => Row.Each.Where(r => r.Houses.Count > 0).Select(r => (Action)r.Ahead);
    /// <summary>Everything of this house that takes long to make, one part after the other.</summary>
    public IEnumerable<Action> Parts()
    {
        foreach (var part in (House[])[_far, _near, _day, _night, _dayFar, _nightFar, _shade]) yield return () => { while (part.Ahead()) { } }; yield return () => _ = _snow.Value;
    }

    public void Draw(Canvas canvas, bool lit, float glow)
    {
        var row = Row.Drawn(this, canvas.Eye); row?.Draw(canvas, this); if (!canvas.Sees(Middle, _round * 1.5f, 700)) return; var at = At.Place; bool close = Close(canvas.Eye);
        (lit ? close ? _night : _nightFar : close ? _day : _dayFar).Draw(canvas, at, RenderPass.Color, light: lit ? glow : 1); if (row != null) return;
        (close ? _near : _far).Draw(canvas, at, RenderPass.Color); _shade.Draw(canvas, at, RenderPass.Shadow); White(canvas, close);
    }
}
