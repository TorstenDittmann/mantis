using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>A house of the white valley. The carpenters are the same as everywhere on the island, but here somebody has had forty years for every board.</summary>
internal sealed class Dwelling
{
    public readonly Townhouse House; public readonly Homestead At; public readonly Vector3 Middle; private readonly float _round;
    private readonly House _near, _far, _day, _night, _dayFar, _nightFar, _shade; private readonly Func<Maker> _plain;

    /// <param name="dress">What stands before it and on it: first what one sees from afar, then what is small.</param>
    public Dwelling(Townhouse house, Vector3 at, float turn, Action<Townhouse, Maker, Maker> dress)
    {
        var h = House = house; At = new() { House = null!, At = at with { Y = 0 }, Turn = turn }; Middle = At.On(0, 0, 0); _round = Sqrt(h.X * h.X + h.Z * h.Z) + 1; int name = h.Seed;
        Draft<(Maker Shell, Maker Fine, Maker Day, Maker Night)> Build(bool coarse) => new(() =>
        {
            Maker shell = new(), fine = new(), day = new(), night = new(); h.Coarse = coarse; h.Build(shell, fine, day, night); if (coarse) (shell.Coarse, fine.Coarse) = (true, true); dress(h, shell, fine); if (coarse) fine = new(); return (shell, fine, day, night);
        });
        var near = Build(false); var far = Build(true); House Of(string part, Func<(Maker Shell, Maker Fine)> from) => new($"tokowa-{part}-{name}", (shell, fine, _) => { var (a, b) = from(); shell.Take(a); fine.Take(b); }, _round);
        _near = Of("near", () => (near.Value.Shell, near.Value.Fine)); _far = Of("far", () => (far.Value.Shell, new())); _day = Of("day", () => (near.Value.Day, new())); _night = Of("night", () => (near.Value.Night, new())); _dayFar = Of("day-far", () => (far.Value.Day, new())); _nightFar = Of("night-far", () => (far.Value.Night, new())); _shade = Of("shade", () => { var m = new Maker(); h.Shade(m); return (m, new()); });
        _near.Joined = _day.Joined = _night.Joined = float.PositiveInfinity; _far.Joined = _dayFar.Joined = _nightFar.Joined = _shade.Joined = 0; _plain = () => far.Value.Shell;
    }

    /// <summary>All houses of the village as one thing, for whoever comes down the valley.</summary>
    public sealed class Row(string id, Dwelling[] houses)
    {
        private House? _walls, _shades; private Vector3 _middle; private float _reach; private volatile bool _ready;
        public bool Far(Vector3 eye) { foreach (var h in houses) if (h.Close(eye)) return false; return true; }
        public void Ahead()
        {
            lock (this)
            {
                if (_ready) return; foreach (var h in houses) _middle += h.Middle / houses.Length; foreach (var h in houses) _reach = Max(_reach, Vector3.Distance(h.Middle, _middle) + h._round); Matrix4x4 In(Dwelling h) => h.At.Place * Matrix4x4.CreateTranslation(-_middle);
                _walls = new($"tokowa-row-{id}", (shell, _, _) => { foreach (var h in houses) shell.Join(h._plain(), In(h)); }, _reach) { Joined = 0 }; _shades = new($"tokowa-row-shade-{id}", (shell, _, _) => { foreach (var h in houses) { var m = new Maker(); h.House.Shade(m); shell.Join(m, In(h)); } }, _reach) { Joined = 0 };
                while (_walls.Ahead() || _shades.Ahead()) { } _ready = true;
            }
        }
        public void Draw(Canvas canvas) { Ahead(); var at = Matrix4x4.CreateTranslation(_middle); _walls!.Draw(canvas, at, RenderPass.Color); _shades!.Draw(canvas, at, RenderPass.Shadow); }
    }
    internal bool Close(Vector3 eye) => Vector3.Distance(eye, Middle) < _round + 3.2f;

    /// <summary>Everything of this house that takes long to make, one part after the other.</summary>
    public IEnumerable<Action> Parts() { foreach (var part in (House[])[_far, _near, _day, _night, _dayFar, _nightFar, _shade]) yield return () => { while (part.Ahead()) { } }; }

    /// <param name="joined">Its walls are drawn with those of its neighbours already.</param>
    public void Draw(Canvas canvas, bool lit, float glow, bool joined)
    {
        if (!canvas.Sees(Middle, _round * 1.5f, 700)) return; var at = At.Place; bool close = Close(canvas.Eye);
        (lit ? close ? _night : _nightFar : close ? _day : _dayFar).Draw(canvas, at, RenderPass.Color, light: lit ? glow : 1); if (joined) return;
        (close ? _near : _far).Draw(canvas, at, RenderPass.Color); _shade.Draw(canvas, at, RenderPass.Shadow);
    }
}
