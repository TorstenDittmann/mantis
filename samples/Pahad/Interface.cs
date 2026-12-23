using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Cards like cut paper, marigolds for the count, and short sentences where they matter.</summary>
internal sealed partial class Interface
{
    private static readonly Vector4 Paper = new(.985f, .95f, .875f, .97f), Ink = new(.26f, .16f, .1f, 1), Quiet = new(.26f, .16f, .1f, .66f), Gold = new(.97f, .58f, .09f, 1),
        Deep = new(.8f, .33f, .06f, 1), Leaf = new(.36f, .5f, .2f, 1), Edge = new(.62f, .45f, .28f, .38f), White = new(1, .98f, .93f, 1), Red = new(.76f, .2f, .13f, 1);
    // The height is always 360, so everything keeps its place around the middle of the view.
    private readonly Hud _hud = new(60, 360);
    private readonly TextStyle _text, _strong;
    private readonly Dictionary<Kind, Turntable> _pictures = Icons.Parts().ToDictionary(p => p.Key, p => new Turntable(p.Value));
    private readonly float[] _lift = new float[8];
    private float _tick, _spin;
    private int _frame;

    public Interface()
    {
        var files = Assets.Load(typeof(ProjectGame).Assembly);
        var face = new Typeface(new FontFamily(files.Font("latin"), files.Font("bold")), new FontFamily(files.Font("nepali")));
        _text = new(face, 9) { Color = Ink, Weight = 500 };
        _strong = new(face, 11) { Color = Ink, Weight = 700 };
    }

    private Vector2 Pixel(Vector2 at) => new(_hud.Width / 2 + at.X * 180, 180 - at.Y * 180);
    private HudRect Box(Spot s, float grow = 0) => new(_hud.Width / 2 + (s.X - s.HalfWidth) * 180 - grow, 180 - (s.Y + s.HalfHeight) * 180 - grow, s.HalfWidth * 360 + 2 * grow, s.HalfHeight * 360 + 2 * grow);
    private void Center(float x, float y, string text, TextStyle style, float width = 400) => _hud.Text(x - width / 2, y, text, style with { Align = TextAlign.Center }, width);
    private float Wide(string text, TextStyle style) => TextLayout.Create(text, style).Width;
    private static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static Vector4 Fade(Vector4 color, float by) => color with { W = color.W * by };

    private void Paper_(HudRect at, float radius, float shown = 1)
    {
        _hud.Panel(new(at.X + .5f, at.Y + 2, at.Width, at.Height), new(new(.16f, .08f, .03f, .26f * shown), default, 0, radius));
        _hud.Panel(at, new(Fade(Paper, shown), Fade(Edge, shown), .7f, radius));
    }

    private void Dot(Vector2 at, float radius, Vector4 color) => _hud.Panel(new(at.X - radius, at.Y - radius, 2 * radius, 2 * radius), new(color, default, 0, radius));

    /// <summary>A marigold: two rings of petals and a dark heart.</summary>
    private void Marigold(Vector2 at, float size, float shown = 1)
    {
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 8 - 2 * ring; i++)
            {
                float a = Tau * i / (8 - 2 * ring) + ring * .4f, r = size * (.62f - .3f * ring);
                Dot(at + new Vector2(Cos(a), Sin(a)) * r, size * (.36f - .06f * ring), Fade(ring == 0 ? Gold : new(1, .74f, .2f, 1), shown));
            }
        Dot(at, size * .24f, Fade(Deep, shown));
    }

    public void Draw(Scene scene, ProjectGame game, float aspect, float tick, CameraPose camera)
    {
        _tick = tick;
        _hud.Begin(aspect);
        var view = scene.ViewProjection;
        if (game.Raid is { } raid) Dream(game, raid);
        else switch (game.Phase)
        {
            case Phase.Title: Title(game); break;
            case Phase.Feast: Feast(game); break;
            default:
                if (game.Bare)
                {
                    float shown = Ease((game.Tick - game.BareTick) / 20f) * Ease((190 - game.Tick + game.BareTick) / 40f);
                    if (shown > 0) Hint(game.Touch ? "Tap to bring the cards back" : "Click to bring the cards back", 318, shown);
                    break;
                }
                Progress(game, view);
                Cards(game);
                Buttons(game);
                Bubble(game, view);
                Notes(game, view);
                Tell(game);
                if (game.Asking) Choose(game);
                if (game.BookOpen) Book(game);
                break;
        }
        _hud.AppendTo(scene);
        // The other sides of the cards' pictures, a few milliseconds at a time.
        if (++_frame % 3 == 0) foreach (var picture in _pictures.Values) if (picture.Prepare()) break;
    }

    private void Title(ProjectGame game)
    {
        float middle = _hud.Width / 2, fit = Min(1, _hud.Width / 330), shown = Ease((game.Since - 20) / 60f);
        var soft = new Vector4(.2f, .1f, .05f, .34f * shown);
        void Big(string text, float y, float size, Vector4 color)
        {
            var style = _strong with { Size = size * fit };
            Center(middle + .8f, y + 1.2f, text, style with { Color = soft }, 600);
            Center(middle, y, text, style with { Color = Fade(color, shown) }, 600);
        }
        Big("Pahad", 38, 62, White);
        Big("पहाड", 38 + 76 * fit, 21, new(1, .8f, .4f, 1));
        Big("A village in the hills of Nepal", 38 + 108 * fit, 13, White);
        string start = game.Touch ? "Tap to begin" : game.Pieces.Count > 0 ? "Click to go back to your village" : "Click to begin";
        float beat = Ease((game.Since - 70) / 40f), wide = Wide(start, _strong) + 34;
        Paper_(new(middle - wide / 2, 296, wide, 25), 12.5f, beat);
        Center(middle, 301.5f, start, _strong with { Color = Fade(Ink, beat) });
    }

    private Piece? Latest(ProjectGame game, out float age)
    {
        var last = game.Pieces.Count > 0 ? game.Pieces[^1] : null;
        age = last == null ? 1e6f : _tick - last.Tick;
        return last;
    }

    // One marigold leaves the roof, crosses the view, and falls apart into the ones that were earned.
    private const float Leaves = 26, Splits = 62, Lands = 82;

    private static readonly Vector4 Light = new(1, .86f, .45f, 1);

    /// <summary>The garland that fills up on the way to the next land, and to the festival after that.</summary>
    private void Progress(ProjectGame game, Matrix4x4 view)
    {
        var last = Latest(game, out float age);
        Vector2? from = last != null && age < Lands + 10 ? Project(new(last.At.X, last.Floor + 3.6f, last.At.Y), view) : null;
        if (game.Phase == Phase.Free)
        {
            string text = $"{game.Marigolds}", more = $"{game.Souls} people live here";
            float wide = 34 + Wide(text, _strong) + Wide(more, _text) + 14;
            Paper_(new(10, 10, wide, 24), 12);
            Marigold(new(24, 22), 6.5f * (1 + Hit(age - Lands) * .5f));
            _hud.Text(35, 14.8f, text, _strong);
            _hud.Text(43 + Wide(text, _strong), 16, more, _text with { Color = Quiet });
            Fly(from, new(24, 22), last?.Marigolds ?? 0, age, _ => new(24, 22));
            return;
        }
        int lands = game.Lands, start = lands >= 3 ? ProjectGame.Prices[2] : ProjectGame.Prices[lands - 1], to = lands >= 3 ? ProjectGame.Goal : ProjectGame.Prices[lands];
        int have = Math.Clamp(game.Marigolds - start, 0, to - start), all = to - start, fresh = last?.Marigolds ?? 0;
        float step = Min(10.5f, Min(_hud.Width - 44, 176) / all), petal = Min(4.4f, step * .54f), width = Max(132, step * all + 24);
        var gift = game.NextGift;
        Paper_(new(10, 10, width, gift != null ? 66 : 45), 9);
        // The number follows the flowers.
        int shown = Math.Min(game.Marigolds - (age < Lands ? fresh : 0), to);
        string left = $"{to - Math.Max(shown, start)}", goal = lands >= 3 ? "until the festival" : "until the mist lifts";
        _hud.Text(20, 14, left, _strong);
        _hud.Text(20 + Wide(left, _strong) + 4, 15.3f, goal, _text with { Color = Quiet });
        Vector2 Slot(int i)
        {
            float t = i / (float)Math.Max(all - 1, 1);
            return new(22 + (width - 24) * t, 37 + 5.5f * Sin(PI * t));
        }
        for (int i = 0; i < all - 1; i++) _hud.Line(Slot(i), Slot(i + 1), .5f, Edge);
        for (int i = 0; i < all; i++)
        {
            bool late = i >= have - fresh;
            float since = age - Lands - (i - (have - fresh)) * 3;
            if (i >= have || late && since < 0)
            {
                Dot(Slot(i), 1.7f, Edge);
                continue;
            }
            if (late && since < 40) Dot(Slot(i), 5 + since * .16f, Fade(Light, .7f * (1 - since / 40)));
            Marigold(Slot(i), petal * (late ? 1 + .8f * Hit(since) : 1));
        }
        if (gift is { } next)
        {
            int before = 0;
            foreach (var (people, _) in ProjectGame.Gifts) if (people < next.People) before = people;
            string count = $"{game.Souls} of {next.People} people";
            float wide = Wide(count, _text) + 6, x = 20 + wide, bar = width - wide - 36, full = Math.Clamp((game.Souls - before) / (float)(next.People - before), 0, 1);
            _hud.Text(20, 55, count, _text with { Color = Quiet });
            _hud.Panel(new(x, 59.4f, bar, 4.6f), new(Edge, default, 0, 2.3f));
            if (full > 0) _hud.Panel(new(x, 59.4f, Max(4.6f, bar * full), 4.6f), new(Leaf, default, 0, 2.3f));
            _hud.Image(new(x + bar, 50, 21, 21), _pictures[next.Gift].Still);
        }
        Fly(from, Slot(Math.Max(have - 1, 0)), fresh, age, i => Slot(Math.Clamp(have - fresh + i, 0, all - 1)));
    }

    private static float Hit(float t) => t is < 0 or > 30 ? 0 : Exp(-t * .13f) * Cos(t * .28f);

    private void Fly(Vector2? roof, Vector2 goal, int count, float age, Func<int, Vector2> slot)
    {
        if (roof is not { } from || count == 0 || age is < 10 or > Lands + 14) return;
        from = Vector2.Clamp(from, new(20, 40), new(_hud.Width - 20, 330));
        Vector2 top = from - new Vector2(0, 24), near = goal + new Vector2(10, 26);
        if (age < Splits)
        {
            float up = Ease((age - 10) / 14), t = Ease((age - Leaves) / (Splits - Leaves));
            var at = Vector2.Lerp(Vector2.Lerp(from, top, up), near, t) - new Vector2(0, 46 * Sin(PI * t));
            for (int k = 5; k > 0; k--)
            {
                float s = Ease((age - k * 1.7f - Leaves) / (Splits - Leaves));
                if (s > 0) Dot(Vector2.Lerp(top, near, s) - new Vector2(0, 46 * Sin(PI * s)), 4.5f - k * .7f, Fade(Light, .34f - k * .05f));
            }
            Dot(at, 13 * up, Fade(Light, .3f));
            Marigold(at, (9.5f - 2.5f * t) * up * (1 + .12f * Sin(age * .5f)));
            return;
        }
        for (int i = 0; i < count; i++)
        {
            float t = Math.Clamp((age - Splits - i * 3) / (Lands - Splits), 0, 1);
            if (t >= 1) continue;
            var fan = near + new Vector2((i - (count - 1) / 2f) * 12, 10 - 6 * Abs(i - (count - 1) / 2f));
            Marigold(Vector2.Lerp(Vector2.Lerp(near, fan, Min(1, t * 2)), Vector2.Lerp(fan, slot(i), Ease(t)), Ease(t)), 7 - 2.4f * t);
        }
    }

    private static Vector4 Tint(Card card) => card.Gold ? new(1, .85f, .45f, .98f) : card.Kind switch
    {
        Kind.House => new(.985f, .86f, .8f, .97f), Kind.Field => new(.98f, .92f, .68f, .97f), Kind.Tree => new(.87f, .94f, .77f, .97f), Kind.Tap => new(.79f, .9f, .94f, .97f),
        Kind.Stall => new(.78f, .92f, .87f, .97f), Kind.Shed => new(.94f, .87f, .75f, .97f), Kind.Stupa => new(.95f, .93f, .97f, .97f), _ => new(.9f, .83f, .94f, .97f)
    };

    private void Face(HudRect box, Card card, float name, float turn, float pop, float shown = 1)
    {
        _hud.Panel(new(box.X + .5f, box.Y + 2, box.Width, box.Height), new(new(.16f, .08f, .03f, .26f * shown), default, 0, 7));
        _hud.Panel(box, new(Fade(Tint(card), shown), card.Gold ? Fade(new(.86f, .55f, .1f, 1), shown) : Fade(Edge, shown), card.Gold ? 1.6f : .7f, 7));
        float size = (box.Height - name - 6.6f) * pop;
        // A narrow card is one that is turning over.
        float squeeze = box.Width / box.Height;
        if (size > 1) _hud.Image(new(box.X + (box.Width - size * squeeze) / 2, box.Y + 1.5f + (box.Height - name - 6.6f - size) / 2, size * squeeze, size), _pictures[card.Kind].At(turn), tint: new(1, 1, 1, shown));
        if (pop > .6f && squeeze > .9f) Center(box.X + box.Width / 2, box.Y + box.Height - name - 4.2f, Rules.Name(card.Kind), _strong with { Size = name * .9f, Color = Fade(Ink, shown) }, box.Width + 20);
    }

    /// <summary>The back of a card, at any angle and as narrow as a turning card needs.</summary>
    private void Back(Vector2 at, float half, float angle, float squeeze, bool gold, float shown = 1)
    {
        Span<Vector2> corners = stackalloc Vector2[20];
        Vector2 across = new(Cos(angle), Sin(angle)), down = new(-Sin(angle), Cos(angle));
        void Sheet(Span<Vector2> points, float size, Vector4 color, Vector2 off)
        {
            float round = size * .16f;
            for (int i = 0; i < 20; i++)
            {
                float a = (i / 5 + i % 5 / 4f) * PI / 2;
                Vector2 corner = new((i / 5 is 0 or 3 ? 1 : -1) * (size - round), (i / 5 < 2 ? 1 : -1) * (size - round));
                corner += new Vector2(Cos(a), Sin(a)) * round;
                points[i] = at + off + across * corner.X * squeeze + down * corner.Y;
            }
            _hud.Polygon(points, Fade(color, shown));
        }
        if (squeeze < .04f || half < .5f) return;
        Sheet(corners, half, new(.16f, .08f, .03f, .24f), new(.5f, 1.8f));
        Sheet(corners, half, gold ? new(.93f, .66f, .18f, 1) : new(.95f, .86f, .72f, 1), default);
        Sheet(corners, half * .9f, gold ? new(.8f, .42f, .08f, 1) : new(.7f, .17f, .13f, 1), default);
        Marigold(at, half * .5f * Max(squeeze, .5f), shown);
    }

    private void Cards(ProjectGame game)
    {
        int count = game.Hand.Count;
        float age = _tick - game.DealTick, name = count > 3 ? 7 : 8.6f, tray = _hud.Width / 2 + Panel.Tray(count).HalfWidth * 180 + 10;
        bool next = game.Phase == Phase.Build && _hud.Width >= 330;
        Vector2 stack = next ? new(tray + 11.5f, 337) : new(_hud.Width + 20, 330);
        // What nobody picked turns over and falls away.
        if (count == 3 && age < 60)
            for (int i = 0; i < game.Cleared.Length && i < 3; i++)
            {
                if (i == game.Used || !game.Dealt[i]) continue;
                var box = Box(Panel.Card(i, 3));
                float t = age - i * 3;
                var middle = new Vector2(box.X + box.Width / 2, box.Y + box.Height / 2 - 9 * Ease(t / 8));
                float turn = Math.Clamp((t - 4) / 12, 0, 1), wide = Abs(Cos(PI * turn));
                if (turn < .5f) Face(new(middle.X - box.Width * wide / 2, middle.Y - box.Height / 2, box.Width * wide, box.Height), game.Cleared[i], name, 0, 1);
                else
                {
                    float fall = Max(0, t - 10);
                    Back(middle + new Vector2((i - 1) * fall * .7f, .09f * fall * fall), box.Width / 2, (i == 0 ? -.03f : .03f) * fall, wide, game.Cleared[i].Gold);
                }
            }
        for (int i = 0; i < count; i++)
        {
            var spot = Panel.Card(i, count);
            var box = Box(spot);
            var card = game.Hand[i];
            float t = count == 3 && i < game.Dealt.Length && game.Dealt[i] ? age - 20 - i * 9 : 1000;
            if (t < 34)
            {
                if (t < 0) continue;
                // From the row beside the cards, in an arc, and face up at the end.
                float way = Ease(t / 30), flip = Math.Clamp((t - 18) / 16, 0, 1), wide = Abs(Cos(PI * flip)), half = float.Lerp(11, box.Width / 2, way);
                var at = Vector2.Lerp(stack, new(box.X + box.Width / 2, box.Y + box.Height / 2), way) - new Vector2(0, 62 * Sin(PI * way));
                if (flip < .5f) Back(at, half, (1 - way) * -1.1f * Cos(t * .09f), wide, card.Gold);
                else Face(new(at.X - half * wide, at.Y - half, 2 * half * wide, 2 * half), card, name, 0, 0);
                continue;
            }
            bool held = i == game.Held, hot = game.Over && !game.Touch && spot.Contains(game.Pointer);
            float pop = t < 1000 ? Max(0, 1 - Exp(-(t - 34) * .16f) * Cos((t - 34) * .3f)) : 1, land = t < 60 ? 3.5f * Exp(-(t - 34) * .2f) : 0;
            _lift[i] += ((held ? 8 : hot ? 3.5f : 0) - _lift[i]) * .25f;
            if (held) _spin += .0052f;
            box = box with { Y = box.Y - _lift[i] + land };
            float spin = held ? _spin : t is > 34 and < 74 ? Ease((t - 34) / 40) : 0;
            if (card.Gold)
            {
                float beat = .5f + .5f * Sin(_tick * .06f);
                _hud.Panel(new(box.X - 3, box.Y - 3, box.Width + 6, box.Height + 6), new(Fade(Light, .22f + .2f * beat), default, 0, 10));
            }
            Face(box, card, name, spin, pop);
            if (held) _hud.Panel(new(box.X - 1.5f, box.Y - 1.5f, box.Width + 3, box.Height + 3), new(default, new(.84f, .2f, .13f, 1), 2.2f, 8.5f));
            // The others step back while one is in the hand.
            else if (game.Held >= 0 && !hot) _hud.Panel(box, new(new(.93f, .88f, .8f, .42f), default, 0, 7));
            if (card.Gold && t is > 34 and < 90) Petals(new(box.X + box.Width / 2, box.Y + box.Height / 2), t - 34);
        }
        if (!next) return;
        _hud.Text(tray + 2, 312.8f, "Next", _text with { Size = 8.4f, Color = new(.2f, .1f, .05f, .5f) });
        _hud.Text(tray + 1.5f, 312, "Next", _text with { Size = 8.4f, Color = White });
        int k = 0;
        foreach (var kind in game.Coming)
        {
            float t = age - 34 - k * 7, flip = Math.Clamp(t / 16, 0, 1), wide = Abs(Cos(PI * flip));
            Vector2 at = new(tray + 26 * k + 11.5f + 26 * (1 - Ease((age - 20 - k * 4) / 16)), 337.5f);
            if (flip < .5f) Back(at, 11.5f, 0, wide, false, Ease((age - 16) / 12));
            else
            {
                _hud.Panel(new(at.X - 11.5f * wide, at.Y - 11.5f, 23 * wide, 23), new(Tint(new(kind)), Edge, .7f, 5));
                _hud.Image(new(at.X - 10 * wide, at.Y - 10, 20 * wide, 20), _pictures[kind].Still);
            }
            k++;
        }
    }

    private void Petals(Vector2 from, float age)
    {
        for (int i = 0; i < 18; i++)
        {
            float a = i * 2.4f, out_ = (1 - Exp(-age * .07f)) * (38 + i % 5 * 9), shown = Ease((56 - age) / 30);
            var at = from + new Vector2(Cos(a), Sin(a) * .8f) * out_ + new Vector2(Sin(age * .12f + i) * 3, .012f * age * age);
            float turn = age * .1f + i;
            Vector2 along = new Vector2(Cos(turn), Sin(turn)) * 3.4f, side = new Vector2(-Sin(turn), Cos(turn)) * 1.7f;
            _hud.Polygon([at - along, at + side, at + along, at - side], Fade(i % 3 == 0 ? Deep : i % 3 == 1 ? Gold : new(1, .78f, .25f, 1), shown));
        }
    }

    private void Buttons(ProjectGame game)
    {
        void Round(Spot spot, bool on, Action<Vector2, Vector4> sign)
        {
            var box = Box(spot);
            bool hot = on && game.Over && !game.Touch && spot.Contains(game.Pointer);
            Paper_(box, box.Width / 2, on ? 1 : .45f);
            sign(new(box.X + box.Width / 2, box.Y + box.Height / 2), hot ? Deep : on ? Ink : Quiet);
        }
        Round(Panel.Undo, game.Pieces.Count > 0, (c, ink) =>
        {
            _hud.Arc(c + new Vector2(.4f, .6f), 3.4f, -PI * .8f, PI * 1.45f, 1.2f, ink);
            _hud.Polygon([c + new Vector2(-5.3f, .2f), c + new Vector2(-3.6f, -3.9f), c + new Vector2(-.9f, -.2f)], ink);
        });
        if (game.Held >= 0)
            Round(Panel.Turn, true, (c, ink) =>
            {
                _hud.Arc(c, 3.5f, -PI * .35f, PI * 1.5f, 1.2f, ink);
                _hud.Polygon([c + new Vector2(.4f, -5.6f), c + new Vector2(4.7f, -4), c + new Vector2(1.2f, -1.2f)], ink);
            });
        Round(Panel.Book, true, (c, ink) =>
        {
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                _hud.Polyline([c + new Vector2(0, -2.6f), c + new Vector2(side * 2.6f, -3.8f), c + new Vector2(side * 5.2f, -3), c + new Vector2(side * 5.2f, 3), c + new Vector2(side * 2.6f, 2.2f), c + new Vector2(0, 3.6f)], 1, ink, cap: LineCap.Round);
            _hud.Line(c + new Vector2(0, -2.6f), c + new Vector2(0, 3.6f), 1, ink);
        });
        if (game.Found > 0)
        {
            var book = Box(Panel.Book);
            float since = Latest(game, out float age) is { New: true } ? age - 60 : 100;
            Vector2 at = new(book.X + book.Width - 1, book.Y + 1.5f);
            Dot(at, 4.9f * (1 + .6f * Hit(since)), Red);
            Center(at.X, at.Y - 4, $"{game.Found}", _strong with { Size = 6.2f, Color = White }, 30);
        }
        Round(Panel.Eye, true, (c, ink) =>
        {
            _hud.Arc(c + new Vector2(0, 3.4f), 6, -PI * .83f, PI * .66f, 1, ink);
            _hud.Arc(c - new Vector2(0, 3.4f), 6, PI * .17f, PI * .66f, 1, ink);
            Dot(c, 1.9f, ink);
        });
        if (game.Phase == Phase.Free)
            Round(Panel.Hour, true, (c, ink) =>
            {
                Dot(c, 2.4f, ink);
                for (int i = 0; i < 8; i++)
                {
                    var way = new Vector2(Cos(i * PI / 4), Sin(i * PI / 4));
                    _hud.Line(c + way * 3.6f, c + way * 5.3f, 1, ink, LineCap.Round);
                }
            });
    }

    private Vector2? Project(Vector3 at, Matrix4x4 view)
    {
        var p = Vector4.Transform(new Vector4(at, 1), view);
        return p.W <= .1f ? null : new((p.X / p.W * .5f + .5f) * _hud.Width, (.5f - p.Y / p.W * .5f) * _hud.Height);
    }

    /// <summary>What the piece in the hand would earn here, and why.</summary>
    private void Bubble(ProjectGame game, Matrix4x4 view)
    {
        if (game.Spot is not { } spot || game.Held < 0) return;
        var kind = game.Hand[game.Held].Kind;
        float high = kind switch { Kind.Field => 1.6f, Kind.Tap => 3, Kind.Stall => 3.4f, Kind.Shed => 3.9f, Kind.House => 5, Kind.Stupa => 5.6f, Kind.Tree => 6.6f, _ => 7.6f };
        if (Project(Hill.On(spot, high), view) is not { } at) return;
        if (game.Refusal is { } refusal)
        {
            // A red cross over the piece, and why.
            float wide = Wide(refusal, _strong with { Size = 9.5f }) + 18, x = Math.Clamp(at.X, wide / 2 + 6, Max(wide / 2 + 6, _hud.Width - wide / 2 - 6)), y = Math.Clamp(at.Y, 92, 262);
            float shake = game.Said.Text == refusal ? Sin(_tick * 1.4f) * 3 * Ease((18 - _tick + game.Said.Tick) / 18) : 0;
            Dot(new(x + shake, y - 14), 12, White);
            Dot(new(x + shake, y - 14), 10.4f, Red);
            foreach (int side in (ReadOnlySpan<int>)[-1, 1]) _hud.Line(new(x + shake - 3.7f * side, y - 17.7f), new(x + shake + 3.7f * side, y - 10.3f), 2.4f, White, LineCap.Round);
            Paper_(new(x - wide / 2, y + 1, wide, 18), 9);
            Center(x, y + 4.2f, refusal, _strong with { Size = 9.5f, Color = Red });
            return;
        }
        {
            bool find = game.Chance is { } chance && (game.Known >> (int)chance.Find & 1) == 0;
            int flowers = game.Promise.Marigolds;
            string text = game.Promise.Why;
            float wide = Max(Wide(text, _text) + 18, flowers * 11 + 16), tall = find ? 42 : 32;
            float x = Math.Clamp(at.X, wide / 2 + 6, Max(wide / 2 + 6, _hud.Width - wide / 2 - 6)), y = Math.Clamp(at.Y - tall - 5, 82, 240);
            Paper_(new(x - wide / 2, y, wide, tall), 8);
            for (int i = 0; i < flowers; i++) Marigold(new(x + (i - (flowers - 1) / 2f) * 11, y + 9.5f), 4.6f);
            if (find) Center(x, y + 16.4f, "Something new", _strong with { Size = 8, Color = Deep });
            Center(x, y + tall - 14.5f, text, _text);
        }
    }

    private void Notes(ProjectGame game, Matrix4x4 view)
    {
        float middle = _hud.Width / 2;
        // The praise grows out of the roof, stays for a moment and rises away.
        if (Latest(game, out float age) is { } last && age is >= 8 and < 130 && Project(new(last.At.X, last.Floor + 3.2f, last.At.Y), view) is { } from)
        {
            float shown = Ease((age - 8) / 8) * Ease((130 - age) / 34), t = age - 8, size = 13 * (1 - Exp(-t * .17f) * Cos(t * .22f)), rise = 10 + 14 * Ease(t / 30) + Max(0, age - 90) * .5f;
            string text = last is { New: true, Find: { } find } ? Finds.Name(find) : game.Said.Tick == last.Tick ? game.Said.Text : "";
            float half = text.Length > 0 && size > 1 ? Wide(text, _strong with { Size = size }) / 2 : 0;
            float x = Math.Clamp(from.X, Min(half + 8, middle), Max(_hud.Width - half - 8, middle)), y = Math.Clamp(from.Y, _hud.Width < 470 ? 156 : 128, 250) - rise;
            if (half > 0)
            {
                foreach (var (dx, dy) in (ReadOnlySpan<(float, float)>)[(-.7f, 0), (.7f, 0), (0, -.7f), (.5f, 1)])
                    Center(x + dx, y + dy, text, _strong with { Size = size, Color = new(.25f, .1f, .03f, .5f * shown) }, 600);
                Center(x, y, text, _strong with { Size = size, Color = Fade(new(1, .93f, .74f, 1), shown) }, 600);
            }
        }
        if (_tick - game.LandTick - 76 is >= 0 and < 190 and var since)
            Banner(middle, 92, "The mist lifts", game.Lands == 2 ? "There is room up the hill and over the bridge" : "The whole hill is yours to build on", Ease(since / 30) * Ease((190 - since) / 40));
        // The first steps, one at a time.
        string? help = game.Phase == Phase.Free ? (game.Since < 420 ? "Every piece is yours now. The sun button changes the hour." : null) : game.Pieces.Count switch
        {
            0 when game.Held < 0 => "Pick a card",
            0 when game.Spot == null => "Now find it a place by the old tree",
            0 when game.Refusal == null => game.Touch ? "Let go to build" : "Click to build. R turns it, the right button puts it back",
            1 when game.Held < 0 && Tickless(game) => "Pick one card of three. The other two move on",
            2 when game.Held < 0 && Tickless(game) => "Pieces that stand close together change each other",
            3 when game.Held < 0 && Tickless(game) => game.Touch ? "Two fingers turn and zoom the view" : "Drag to move the view. The wheel zooms and the right button turns it",
            _ => null
        };
        if (help == null) return;
        Hint(help, 232);
    }

    // The next hint waits until the marigolds have landed.
    private bool Tickless(ProjectGame game) => _tick - game.Pieces[^1].Tick > 110 && !game.Asking && !game.BookOpen;

    private void Hint(string text, float y, float shown = 1)
    {
        float middle = _hud.Width / 2, fit = Min(1, (_hud.Width - 30) / Wide(text, _text)), wide = Wide(text, _text) * fit + 20;
        Paper_(new(middle - wide / 2, y, wide, 19), 9.5f, .94f * shown);
        Center(middle, y + 3.4f, text, _text with { Size = 9 * fit, Color = Fade(Ink, shown) }, 700);
    }

    /// <summary>News slides in at the top: a new find, a gift, what the village is known for.</summary>
    private void Tell(ProjectGame game)
    {
        foreach (var news in game.Told)
        {
            float age = _tick - news.Tick, end = News.Length;
            // The next one takes over.
            foreach (var other in game.Told) if (other.Tick > news.Tick) end = Min(end, other.Tick - news.Tick);
            if (age < 0 || age >= end) continue;
            float shown = Ease(age / 16) * Ease((end - age) / 16), fit = Min(1, (_hud.Width - 60) / Max(1, Wide(news.Detail, _text)));
            float wide = Max(Wide(news.Head, _strong), Wide(news.Detail, _text) * fit) + 50, y = (_hud.Width < 470 ? 82 : 10) - 26 * (1 - shown), x = (_hud.Width - wide) / 2;
            // Beside the garland, which is at most 214 wide.
            if (_hud.Width >= 470) x = Max(x, 222);
            Paper_(new(x, y, wide, 36), 10, shown);
            float size = 30 * (1 - Exp(-age * .12f) * Cos(age * .25f));
            if (size > 1) _hud.Image(new(x + 21 - size / 2, y + 18 - size / 2, size, size), _pictures[news.Kind].At(Ease(age / 70)), tint: new(1, 1, 1, shown));
            _hud.Text(x + 40, y + 4.5f, news.Head, _strong with { Color = Fade(Deep, shown) });
            _hud.Text(x + 40, y + 19.5f, news.Detail, _text with { Size = 9 * fit, Color = Fade(Ink, shown) });
        }
    }

    private void Choose(ProjectGame game)
    {
        float middle = _hud.Width / 2, since = _tick - game.LandTick - 270;
        _hud.Panel(new(-2, -2, _hud.Width + 4, 364), new(new(.16f, .08f, .04f, .4f * Ease(since / 20)), default, 0, 0));
        Banner(middle, 80, "What is your village known for?", "One piece comes as a gift, and earns more from now on", Ease(since / 24));
        for (int i = 0; i < ProjectGame.Fames.Length; i++)
        {
            var spot = Panel.Choice(i);
            bool hot = game.Over && spot.Contains(game.Pointer);
            float t = since - 8 - i * 7;
            if (t < 0) continue;
            var box = Box(spot, hot ? 2 : 0) with { };
            box = box with { Y = box.Y + 60 * Exp(-t * .14f) * Cos(t * .16f) };
            var (kind, name, _) = ProjectGame.Fames[i];
            Paper_(box, 9, Ease(t / 10));
            _hud.Panel(box, new(Fade(Tint(new(kind)), Ease(t / 10)), hot ? Gold : Edge, hot ? 2 : .7f, 9));
            float size = box.Width - 4;
            _hud.Image(new(box.X + 2, box.Y + 2, size, size), _pictures[kind].At(hot ? _tick / 190 : 0));
            Center(box.X + box.Width / 2, box.Y + box.Height - 18, name, _strong with { Color = hot ? Deep : Ink });
        }
    }

    private void Book(ProjectGame game)
    {
        _hud.Panel(new(-2, -2, _hud.Width + 4, 364), new(new(.16f, .08f, .04f, .4f), default, 0, 0));
        int across = _hud.Width < 420 ? 2 : 4, down = Finds.Count / across;
        float wide = Min(_hud.Width - 16, 520), tall = 300, x0 = (_hud.Width - wide) / 2, cell = (wide - 16) / across, row = (tall - 46) / down;
        Paper_(new(x0, 30, wide, tall), 12);
        Center(_hud.Width / 2, 38, "The village book", _strong with { Size = 15 });
        Center(_hud.Width / 2, 56, $"{game.Found} of {Finds.Count} finds", _text with { Color = Quiet });
        for (int i = 0; i < Finds.Count; i++)
        {
            bool known = (game.Known >> i & 1) != 0;
            float x = x0 + 8 + i % across * cell, y = 72 + i / across * row, picture = Min(row - 6, 40);
            _hud.Panel(new(x + 2, y + 2, cell - 4, row - 4), new(known ? Tint(new(Finds.Picture((Find)i))) : new(.3f, .2f, .1f, .07f), Edge, .5f, 6));
            if (!known)
            {
                Center(x + cell / 2, y + row / 2 - 8, "?", _strong with { Size = 13, Color = Edge }, cell);
                continue;
            }
            _hud.Image(new(x + 5, y + (row - picture) / 2, picture, picture), _pictures[Finds.Picture((Find)i)].Still);
            var style = _text with { Size = across == 2 ? 7.4f : 8.2f };
            var text = TextLayout.Create(Finds.Name((Find)i), style, cell - picture - 14);
            _hud.Text(text, x + picture + 8, y + (row - text.Height) / 2);
        }
    }

    private void Banner(float middle, float y, string heading, string detail, float shown)
    {
        if (shown <= 0) return;
        float fit = Min(1, (_hud.Width - 16) / Max(Wide(heading, _strong with { Size = 27 }), Wide(detail, _text with { Size = 11 }) + 1));
        foreach (var (off, color) in (ReadOnlySpan<(float, Vector4)>)[(1, new(.16f, .08f, .04f, .5f * shown)), (0, Fade(White, shown))])
        {
            Center(middle + off, y + off, heading, _strong with { Size = 27 * fit, Color = color }, 700);
            Center(middle + off * .7f, y + 36 * fit + off * .7f, detail, _text with { Size = 11 * fit, Color = color }, 700);
        }
    }

    private void Feast(ProjectGame game)
    {
        float middle = _hud.Width / 2;
        // The sign for i stands before its letter here, because text layout does not reorder Devanagari.
        Banner(middle, 34, "ितहार", "", Ease((game.Since - 90) / 50f) * Ease((470 - game.Since) / 60f) * .95f);
        string fame = game.Fame >= 0 ? ProjectGame.Fames[game.Fame].Feast : "at the end of the year";
        Banner(middle, 70, "Tihar, the evening of lights", $"{game.Souls} people live here now, in a village {fame}", Ease((game.Since - 110) / 50f) * Ease((470 - game.Since) / 60f));
        float shown = Ease((game.Since - ProjectGame.MarchEnd - 60) / 40f);
        if (shown <= 0) return;
        bool hot = game.Over && Panel.Continue.Contains(game.Pointer);
        var box = Box(Panel.Continue, hot ? 1 : 0);
        Paper_(box, box.Height / 2, shown);
        Center(middle, box.Y + box.Height / 2 - 7.5f, "Keep building", _strong with { Color = Fade(hot ? Deep : Ink, shown) });
    }
}
