using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Opening;

namespace MantisProject.Homes;

/// <summary>
/// The market town. Its street comes in from the east and ends at the old maple. S runs along the street, from the maple toward the gate, and L across it,
/// to the south. Houses are drawn a few at a time, and by night with lamps behind their paper.
/// </summary>
internal static class Momiji
{
    private static readonly Vector2 Way = Vector2.Normalize(new(90, -18));
    private static Place Place => Isle.Of("momiji");
    /// <summary>A point of the town on the land.</summary>
    public static Vector3 On(float s, float l, float up = 0) => Ground.On(Place.At + new Vector3(Way.X * s - Way.Y * l, 0, Way.Y * s + Way.X * l), up);
    /// <summary>The turn of something whose front looks along the street to the gate (0), to the south (1), to the maple (2) or to the north (3).</summary>
    public static float Toward(float quarters) => (float)Math.Atan2(Way.X, Way.Y) - quarters * PI / 2;

    private const float Half = 4.3f;
    private sealed record Lot(Townhouse House, Homestead At);
    private static Lot North(float s, Townhouse h) => new(h, Stand(s, -Half - 1.1f - h.Z, 1)); private static Lot South(float s, Townhouse h) => new(h, Stand(s, Half + 1.1f + h.Z, 3));
    private static Homestead Stand(float s, float l, float quarters) => new() { House = null!, At = On(s, l) with { Y = 0 }, Turn = Toward(quarters) };

    /// <summary>Who lives where. Each row is drawn as one.</summary>
    private static readonly Lazy<(string Name, Lot[] Lots)[]> Rows = new(() =>
    [
        ("gate-north", [North(50, new(11, [Shop, Shop, Wall]) { Boards = Looks.Sootboard, Deep = 3 }), North(41.6f, new(12, [Bars, Door, Bars]) { Wall = Looks.Lime, Tall = true, Curtain = null }), North(33, new(13, [Shop, Shop, Door, Bars]) { Curtain = Looks.Indigo, CurtainTint = new(1.2f), Mark = 1 })]),
        ("gate-south", [South(49, new(21, [Bars, Bars, Door, Wall])), South(39.4f, new(22, [Shop, Shop, Shop, Door, Bars]) { Tall = true, Boards = Looks.Sootboard, Curtain = Looks.Indigo, Mark = 0 }), South(30.2f, new(23, [Door, Bars, Bars]) { Wall = Looks.Lime, Deep = 5 })]),
        ("maple-north", [North(24.4f, new(14, [Bars, Bars, Door]) { Boards = Looks.Sootboard }), North(14.4f, new(15, [Bars, Shop, Shop, Door, Bars]) { Tall = true, Curtain = Looks.Persimmon, Mark = 2, Wall = Looks.Lime })]),
        ("maple-south", [South(22.6f, new(24, [Shop, Door, Bars]) { Curtain = Looks.Plum, Mark = 3, Deep = 3 }), South(14.6f, new(25, [Bars, Door, Bars, Bars]) { Tall = true })]),
        ("headman", [new Lot(new(31, [Bars, Bars, Bars, Door, Bars, Bars, Wall]) { Tall = true, Wall = Looks.Lime, Deep = 5 }, Stand(-19, 1.5f, 0)), new Lot(new(32, [Bars, Shop, Door]) { Curtain = Looks.Indigo, Mark = 4 }, Stand(-15, -13.5f, .35f)), new Lot(new(33, [Door, Bars, Bars]), Stand(-14, 16.5f, -.35f))]),
    ]);

    private sealed class Row(string name, Lot[] lots)
    {
        public readonly Vector3 Middle = lots.Aggregate(Vector3.Zero, (a, l) => a + l.At.On(0, 0, 0)) / lots.Length;
        private readonly Lazy<(Maker Shell, Maker Fine, Maker Day, Maker Night)> _made = null!;
        public readonly House Walls = null!, Day = null!, Night = null!;
        public Row(string name, Lot[] lots, int _) : this(name, lots)
        {
            _made = new(() => { Maker shell = new(), fine = new(), day = new(), night = new(); foreach (var lot in lots) { foreach (var m in (Maker[])[shell, fine, day, night]) m.At = lot.At.Place * Matrix4x4.CreateTranslation(-Middle); lot.House.Build(shell, fine, day, night); } return (shell, fine, day, night); });
            Maker Into(Maker into, Func<Maker> from) => into.Take(from()); Walls = new("row-" + name, (shell, fine, _) => { Into(shell, () => _made.Value.Shell); Into(fine, () => _made.Value.Fine); }, 14); Day = new("row-day-" + name, (shell, _, _) => Into(shell, () => _made.Value.Day), 14); Night = new("row-night-" + name, (shell, _, _) => Into(shell, () => _made.Value.Night), 14);
        }
        public IEnumerable<Lot> Lots => lots; public string Name => name;
    }
    private static readonly Lazy<Row[]> All = new(() => [.. Rows.Value.Select(r => new Row(r.Name, r.Lots, 0))]);

    public static void Solids(Plan plan) { foreach (var (_, lots) in Rows.Value) foreach (var lot in lots) lot.House.Solids(lot.At, plan); }

    /// <summary>The lamps beside the doors: where they hang, and whether they burn. The nearest ones throw light.</summary>
    private static readonly Lazy<Vector3[]> Lamps = new(() => [.. Rows.Value.SelectMany(r => r.Lots).Select(l => l.At.On((Array.IndexOf(l.House.Front, Door) + (Array.IndexOf(l.House.Front, Door) > l.House.Front.Length / 2 ? 0 : 1)) * Townhouse.Ken - l.House.X, 1.86f, l.House.Z + .52f))]);
    private static readonly House Lamp = new("door-lamp", (shell, fine, _) => LampOf(shell, Looks.Pane), 1), Burning = new("door-lamp-lit", (shell, fine, _) => LampOf(shell, Looks.Lit), 1);
    private static void LampOf(Maker m, Look paper)
    {
        const float r = .135f, h = .20f; Vector3 At(float u, float v) { float a = u * Tau, y = (v * 2 - 1) * h, w = r * Sqrt(Max(.16f, 1 - .78f * Pow(y / h, 2))) + .004f * Abs(Sin(v * 12 * PI)); return new(w * Cos(a), y, w * Sin(a)); }
        m.Sheet(paper, At, 28, 48, Vector3.UnitY, (u, v) => new(u * .85f, v * .42f), (u, v) => { float d = Abs(u * 2 % 1 - .5f); bool mark = d < .11f && Abs(v - .5f) < .20f && Sin(v * 60) > -.2f; return new((mark ? new Vector3(.10f, .05f, .03f) : Vector3.One) * (.55f + .6f * Exp(-Pow((v - .38f) * 3.2f, 2))), 1); }, (u, v, n) => { var o = At(u, v) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Black, new(0, s * h - .010f, 0), [new(.052f, 0), new(.064f, .002f), new(.065f, .020f), new(.052f, .022f)], null, 20); m.Cord(Looks.Rope, .004f, new Vector3(0, h, 0), new Vector3(.004f, h + .12f, 0), new Vector3(0, h + .24f, 0)); m.Tube(Looks.Iron, [new(-.05f, h, 0), new(0, h + .06f, 0), new(.05f, h, 0)], _ => .003f, null, 5);
    }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        var middle = On(0, 0); if (Environment.GetEnvironmentVariable("NIGHT_WHERE") is { } file) File.WriteAllText(file, $"{middle.Y}"); // DEBUG
        float far = Vector3.Distance(canvas.Eye, middle); if (far > 620) return; bool lit = game.Hour is > 17.1f or < 5.4f;
        foreach (var row in All.Value) { var at = Matrix4x4.CreateTranslation(row.Middle); row.Walls.Draw(canvas, at); (lit ? row.Night : row.Day).Draw(canvas, at); }
        if (far > 160) return; var lamps = Lamps.Value; for (int i = 0; i < lamps.Length; i++) { float sway = .05f * Sin(canvas.Time * 1.3f + i * 2.1f); (lit ? Burning : Lamp).Draw(canvas, Matrix4x4.CreateTranslation(0, -.44f, 0) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateRotationY(Toward(1) + i) * Matrix4x4.CreateTranslation(lamps[i] + new Vector3(0, .44f, 0)), RenderPass.Color, true, i); }
        if (!lit) return; int n = 0; foreach (var p in lamps.OrderBy(p => Vector3.DistanceSquared(p, canvas.Eye))) { if (n++ >= 9 || Vector3.Distance(p, canvas.Eye) > 60) break; float t = canvas.Time + p.X; canvas.Lights.Add(LocalLight.Point(p, new Vector3(1, .56f, .24f) * .42f * (1 + .05f * Sin(t * 9) + .03f * Sin(t * 21)), 9, n <= 2) with { Scatter = .3f, Falloff = 1.4f }); }
    }
}
