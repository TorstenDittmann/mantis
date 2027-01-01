using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The task, the score, how even each cut was and the result.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(.99f, .97f, .92f, 1), Quiet = new(.99f, .97f, .92f, .68f), Gold = new(1, .78f, .32f, 1),
        Shade = new(.05f, .055f, .06f, .58f), Edge = new(1, .97f, .9f, .14f);
    private readonly Hud _hud = new(640, 360);
    private readonly List<Vector2> _labels = [];
    private readonly TextStyle _title, _label, _heading;

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _title = new(face, 16) { Color = Ink, Weight = 600 };
        _label = new(face, 11) { Color = Ink, Weight = 500 };
        _heading = new(face, 28) { Color = Ink, Weight = 600 };
    }

    private void Centered(float middle, float y, string text, TextStyle style, float width = 500) =>
        _hud.Text(middle - width / 2, y, text, style with { Align = TextAlign.Center }, width);

    public void Draw(Scene scene, ProjectGame game, CameraPose camera, float aspect, float blend)
    {
        _hud.Begin(aspect);
        if (game.Now == Phase.Over) Result(game);
        else
        {
            Task(game);
            Score(game);
        }
        var view = camera.ViewProjection(aspect);
        _labels.Clear();
        foreach (var note in game.Notes)
            if (game.Tick - note.Tick is >= 0 and < 85 and var age) Float(note, (age + blend) / 85, view);
        if (game.Now == Phase.Play)
        {
            var aim = game.AimAt(blend) / MathF.Tan(camera.FieldOfView / 2);
            float x = _hud.Width * (.5f + .5f * aim.X / aspect), y = _hud.Height * (.5f - .5f * aim.Y), size = game.Swinging ? 4 : 7;
            _hud.Panel(new(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2), new(default, Shade, 1.4f, size / 2 + 1));
            _hud.Panel(new(x - size / 2, y - size / 2, size, size), new(game.Swinging ? Ink : default, Ink, 1.1f, size / 2));
        }
        _hud.AppendTo(scene);
    }

    private void Task(ProjectGame game)
    {
        // The corners at the bottom stay free of flying fruit.
        float y = _hud.Height - 60;
        _hud.Panel(new(18, y, 206, 44), new(Shade, Edge, .6f, 5));
        _hud.Text(28, y + 5, game.Here.Goal, _title);
        var here = game.Targets.Where(t => t.Course == game.Here).ToArray();
        int all = game.CourseIndex == 0 ? Yard.Tosses.Length : here.Length;
        string left = game.Left < 0 ? "" : $", {(game.Left + 59) / 60} seconds left";
        int count = here.Count(t => t.Judged);
        _hud.Text(28, y + 25, $"{count} of {all}{left}", _label with { Color = Quiet });
        if (all > 0 && count > 0) _hud.Panel(new(26, y + 42, 190f * count / all, 1.5f), new(Gold));
        if (game.CourseIndex != 0 || game.Targets.Any(t => t.Judged) || game.StepsHere >= 420) return;
        _hud.Panel(new(_hud.Width / 2 - 165, 20, 330, 24), new(Shade, Edge, .6f, 5));
        Centered(_hud.Width / 2, 25, "Drag to cut, or hold Space and move with WASD.", _label);
    }

    private void Score(ProjectGame game)
    {
        float right = _hud.Width - 18, y = _hud.Height - 60;
        _hud.Panel(new(right - 116, y, 116, 44), new(Shade, Edge, .6f, 5));
        _hud.Text(right - 116, y + 4, $"{game.Score}", _title with { Align = TextAlign.Right }, 106);
        _hud.Text(right - 116, y + 25, game.Best > 0 ? $"Best {game.Best}" : "Points", _label with { Align = TextAlign.Right, Color = Quiet }, 106);
    }

    /// <summary>Both shares and the points over the place of the cut.</summary>
    private void Float(Note note, float t, Matrix4x4 view)
    {
        var p = Vector4.Transform(new Vector4(note.Point, 1), view);
        if (p.W <= .1f) return;
        float x = _hud.Width * (.5f + .5f * p.X / p.W), y = _hud.Height * (.5f - .5f * p.Y / p.W) - 58 - 14 * t;
        // Five fruit can share one pass. Keep each result on screen and give it a clear row.
        x = Math.Clamp(x, 44, _hud.Width - 44);
        y = Math.Clamp(y, 10, _hud.Height - 90);
        bool down = y < (_hud.Height - 80) / 2;
        _labels.Sort(static (a, b) => a.Y.CompareTo(b.Y));
        for (int i = 0; i < _labels.Count; i++)
        {
            var label = _labels[down ? i : _labels.Count - 1 - i];
            if (Math.Abs(label.X - x) < 81 && Math.Abs(label.Y - y) < 30) y = label.Y + (down ? 30 : -30);
        }
        _labels.Add(new(x, y));
        // The first moment belongs to the cut.
        float shown = Math.Clamp(t * 14 - .4f, 0, 1) * Math.Clamp((1 - t) * 4, 0, 1);
        bool perfect = note.Share >= ProjectGame.Perfect;
        Vector4 Faded(Vector4 color) => color with { W = color.W * shown };
        // Halves that round to 50 without being perfect would read as a mistake.
        float share = perfect ? 50 : MathF.Floor(note.Share * 1000) / 10;
        string text = perfect ? "Perfect half" : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{share:0.#} : {100 - share:0.#}");
        _hud.Panel(new(x - 39, y, 78, 27), new(Faded(Shade), Faded(perfect ? Gold : Edge), perfect ? 1 : .6f, 5));
        Centered(x, y + 2, text, _label with { Color = Faded(perfect ? Gold : Ink), Weight = 600 }, 200);
        Centered(x, y + 14.5f, note.Chain > 1 ? $"+{note.Points}   {note.Chain} in a row" : $"+{note.Points}", _label with { Size = 8.5f, Color = Faded(Quiet) }, 200);
    }

    private void Result(ProjectGame game)
    {
        float shown = Math.Clamp((game.Since - 10) / 24f, 0, 1);
        if (shown <= 0) return;
        Vector4 Faded(Vector4 color) => color with { W = color.W * shown };
        float middle = _hud.Width / 2, y = _hud.Height * .3f + 8 * (1 - shown);
        _hud.Panel(new(middle - 140, y, 280, 116), new(Faded(Shade with { W = .74f }), Faded(Edge), .6f, 8));
        Centered(middle, y + 10, $"{game.Score} points", _heading with { Color = Faded(game.Record ? Gold : Ink) });
        int cut = game.Targets.Count(t => t.Judged), perfect = game.Perfects;
        Centered(middle, y + 49, $"{cut} of {Yard.Count} cut, {(perfect == 1 ? "one" : perfect)} of them perfect", _label with { Size = 12.5f, Color = Faded(Ink) });
        Centered(middle, y + 67, game.Record ? "Your best run so far" : $"Your best is {game.Best}", _label with { Size = 12.5f, Color = Faded(Ink) });
        Centered(middle, y + 92, "Cut to start again", _label with { Color = Faded(Quiet) });
    }
}
