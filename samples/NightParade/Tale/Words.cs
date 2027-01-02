using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>Everything that is written on the picture while one plays: lines, voices, keys, the scroll, and the page behind a hunt.</summary>
internal sealed class Words(ProjectGame game, Scene scene)
{
    /// <summary>NIGHT_SAY="line|voice" shows words in pictures of any stage, to look at how they sit.</summary>
    private static readonly string[]? Said = Environment.GetEnvironmentVariable("NIGHT_SAY")?.Split('|');
    /// <summary>The scroll in the hands. The arms draw it, and the words lie on it.</summary>
    public static readonly Scroll Scroll = new();
    private readonly Shelf _shelf = new();
    private readonly Ink _ink = new(); private Pages? _pages; private GoalMark? _marks;
    private float _health = 1, _guard = 1, _lost = 1, _bars, _paper; private int _papers = -1;
    private string _line = "", _voice = "", _ask = "";
    private long _lineAt, _voiceAt, _askAt, _was;

    /// <summary>Words come in within an eighth of a second and leave slowly.</summary>
    private static float Shown(long since, int left) => Math.Clamp(since / 8f, 0, 1) * Math.Clamp(left / 24f, 0, 1);

    /// <summary>How far the eyes of the hunter are closed by whatever closes them, from 0 to 1. Whoever plays it through asks this too: eyes that stay closed are a black picture.</summary>
    internal static float Closed(ProjectGame game) => MathF.Max(MathF.Max(MathF.Max(Evening.Lid(game, 1), Seat.Lid(game, 1)), MathF.Max(Yokai.Silk.Lid(game, 1), Goals.Lid(game, 1))), MathF.Max(Sites.All.Lid(game, 1), game.Hunter.Lid));
    /// <summary>How dark whoever lies on the ground sees it, and whoever has only just come to in the litter.</summary>
    private static float Falls(ProjectGame game) => game.Hunter.Act == Act.Down ? Math.Clamp((game.Hunter.Ticks - 60) / 80f, 0, 1) : 0;
    private static float Wakes(ProjectGame game) => game.Chapter == Chapter.Litter && game.Since < 110 ? Math.Clamp((110 - game.Since) / 70f, 0, 1) : 0;
    /// <summary>How much of the picture is covered by anything that lies over all of it. What is laid over the picture in <see cref="Draw"/> belongs in here, so that <see cref="Onlooker"/> notices when it stays.</summary>
    internal static float Covered(ProjectGame game) => MathF.Max(MathF.Max(Closed(game), Parade.Lid(game, 1)), MathF.Max(game.Hunter.Shut(0), MathF.Max(Falls(game), Wakes(game))));

    public void Draw(float aspect, float hurt, float time)
    {
        _shelf.Follow(game);
        Scroll.Aspect = aspect;
        var h = game.Hunter; long now = game.Tick; var hud = _ink.Hud;
        Ink.Pad = game.OnController || Show.Pad; hud.Begin(aspect);
        float w = hud.Width, l = hud.Height, pass = Math.Clamp(now - _was, 0, 30) / 60f; _was = now;
        _ink.Axis = w / 2;
        if (now < _lineAt || now < _voiceAt) (_line, _voice, _ask) = ("", "", "");
        if (game.Line != _line) (_line, _lineAt) = (game.Line, now);
        if (game.Voice != _voice) (_voice, _voiceAt) = (game.Voice, now);

        // The world itself says that one is hurt: it closes in from the edges.
        float low = Math.Clamp((45 - h.Health) / 45, 0, 1);
        _ink.Edges(new(.24f, .008f, .006f, Math.Clamp(hurt * .38f + low * (.55f + .12f * MathF.Sin(now * .11f)), 0, .95f)));
        if (h.Choke > 0) _ink.Edges(new(0, .004f, .006f, Math.Clamp(1.1f * h.Choke + .10f * MathF.Sin(now * .16f) * h.Choke, 0, 1))); if (h.Shut(0) is > 0 and var shut) hud.Fill(new(0, 0, w, l), new(.004f, .006f, .006f, shut));
        if (Falls(game) is > 0 and var falls) hud.Fill(new(0, 0, w, l), new(.01f, .01f, .012f, falls));
        // Between the street and the forest lies the way there, behind a curtain. One hears the bearers before one sees anything.
        if (Closed(game) is > 0 and var lid) hud.Fill(new(0, 0, w, l), new(.01f, .01f, .012f, lid));
        // In the parade a lantern still comes through closed eyes, a little.
        if (Parade.Lid(game, 1) is > 0 and var eyes) hud.Fill(new(0, 0, w, l), new(.022f, .008f, .010f, .93f * eyes));
        if (Wakes(game) is > 0 and var wakes) hud.Fill(new(0, 0, w, l), new(.01f, .01f, .012f, wakes));
        if (Scroll.Seen) { Reads(w, l, time); if (game.LineTicks > 0 && game.Reading) _ink.Middle(game.Line, l - 28, 9.5f, Ink.Paper with { W = Shown(now - _lineAt, game.LineTicks) }); hud.AppendTo(scene); return; }
        if (!h.Seated && h.Act != Act.Down) hud.Panel(new(w / 2 - .9f, l / 2 - .9f, 1.8f, 1.8f), new(new(1, .97f, .9f, .6f), new(0, 0, 0, .35f), .3f, .9f));

        (_marks ??= new(game, scene, _ink)).Draw(w, l, pass, time);
        bool free = h.Act != Act.Down && (!h.Seated || game.Chapter == Chapter.Free), choice = free && game.Choosing;
        // Everything in the middle stands in the lowest fifth and grows upward: what one can do, what one sees, what somebody says.
        float bottom = l - 13, room = _bars > 0 ? 235 : 300; _ink.Axis = choice ? w / 2 : w / 2 - 58;
        // What somebody says and what one sees go before what the hands could do.
        bool says = game.VoiceTicks > 0 || game.LineTicks > 0 && !GoalMark.Has(game, game.Line);
        if (choice) bottom = Ends(w, l) - 5;
        else if (free)
        {
            string ask = game.Near is { Look: "camp" } ? "[look] Search the camp" : game.Near != null ? "[look] Look closer" : h.Lamp.Near && game.Chapter != Chapter.Clearing ? "[look] Take up the lantern" : game.Offer is { } offer ? "[look] " + offer.Text : game.Petting && h.Noise < .1f && game.Dog.Mood is Dogs.Heel or Dogs.Point ? "[look] Pet the dog" : "";
            if (ask != _ask) (_ask, _askAt) = (ask, now);
            if (ask != "" && !says) bottom = _ink.Middle(ask, bottom, 8.5f, Ink.Paper with { W = Math.Clamp((now - _askAt) / 8f, 0, 1) }) - 4;
        }
        if (Said is [var line, var voice]) { _shelf.Rows.Clear(); foreach (string said in new[] { voice, line }) if (said != "") _shelf.Rows.Add(new() { Text = said, Voice = said == voice, At = now - 60, Until = now + 60 }); }
        // The newest stands lowest. What is not read yet moves up for it, paler, and leaves when there was time enough.
        for (int i = 0; i < _shelf.Rows.Count; i++)
        {
            var row = _shelf.Rows[i]; if (!row.Voice && GoalMark.Has(game, row.Text)) continue; row.Y = float.IsNaN(row.Y) ? bottom : choice && row.Y > bottom ? bottom : row.Y + (bottom - row.Y) * MathF.Min(1, pass * 9); float shown = Shown(now - row.At, (int)Math.Min(999, row.Until - now)) * (i == 0 ? 1 : .76f);
            bottom = _ink.Middle(row.Text, row.Y, (row.Voice ? 10.5f : 9.5f) * (i == 0 ? 1 : .84f), (row.Voice ? Ink.Warm : Ink.Paper) with { W = shown }, room) - 5;
        }

        Bars(l, pass);
        if (game.Charms != _papers) { if (_papers >= 0) _paper = 5; _papers = game.Charms; }
        _paper = Math.Clamp(game.Rival != null || game.Chapter == Chapter.Den ? MathF.Max(_paper, 2) : _paper - pass, 0, 5);
        if (free && !choice && !h.Seated) Tools(w, l);
        // How far a knot is tied one sees in the ink on the scroll, see Great.Binding.
        if (game.Arrived is { } place && now - game.ArrivedAt is >= 0 and < 300 and var since) Arrival(place, since);
        else if (Heard.Newest(game) is ({ } told, >= 0 and < 280 and var ago)) Mentioned(told, ago);
        hud.AppendTo(scene);
    }

    /// <summary>Two pulls of the brush: life in vermilion, and under it, thinner, how long the arms still hold. What a blow took stays for a moment as a pale stain.</summary>
    private void Bars(float l, float pass)
    {
        var h = game.Hunter; bool fight = game.Rival != null; float health = h.Health / 100, guard = h.Guard / 100;
        _bars = Math.Clamp(_bars + (h.Act != Act.Down && !h.Seated && !game.Choosing && (fight || health < .99f || h.Swims || h.Rose < 400 && guard < .99f) ? 4 : -1.2f) * pass, 0, 1);
        _health += (health - _health) * MathF.Min(1, pass * 14); _guard += (guard - _guard) * MathF.Min(1, pass * 14);
        _lost = health > _lost ? health : MathF.Max(health, _lost - (_lost - health > .001f ? pass * .22f : 0));
        if (_bars <= 0) return;
        const float X = 22, Wide = 104, High = 8.5f; float y = l - 27;
        _ink.Pool(X + Wide / 2, y + 6, Wide * .72f, 18, .30f * _bars);
        _ink.Stroke(X, y, Wide, High, 1, new(.03f, .025f, .03f, .62f * _bars));
        _ink.Stroke(X, y, Wide, High, _lost, new(.88f, .70f, .56f, .75f * _bars));
        _ink.Stroke(X, y, Wide, High, _health, Ink.Vermilion with { W = _bars });
        _ink.Stroke(X + 1, y + 9.5f, Wide * .80f, 4.2f, 1, new(.03f, .025f, .03f, .5f * _bars));
        _ink.Stroke(X + 1, y + 9.5f, Wide * .80f, 4.2f, _guard, (h.Broken ? new Vector4(.45f, .44f, .43f, 1) : Ink.Paper) with { W = .92f * _bars });
    }

    /// <summary>What is ready to use, in the right corner. What one cannot use now is not there.</summary>
    private void Tools(float w, float l)
    {
        bool fight = game.Rival != null; float x = w - 22;
        void Put(string text, float strength = 1) { x -= _ink.Line(text, 0, 0, 7.5f, default, true); _ink.Line(text, x, l - 25, 7.5f, Ink.Paper with { W = .9f * strength }); x -= 13; }
        if (fight && game.Ape.Here && game.Pictures > 0 && game.Called == 0) Put("[scroll] Let the picture out");
        if (fight && Blade.Called.Of(game).Next(game) is { Length: > 0 } who) Put($"[guard] [scroll] Let {Blade.Called.Name(who)} out");
        if (game.Carried > 0 && game.Chapter == Chapter.Den) Put($"[rope] Bell rope ×{game.Carried}");
        // The papers in the sleeve are only counted when somebody is there, or when one more or one less is in it.
        if (game.Charms > 0 && _paper > 0) Put($"[charm] {(game.Named < 0 ? "Blank paper" : Nature.All[game.Named].Name)} ×{game.Charms}", MathF.Min(1, _paper));
        if (fight && game.Dog.Mood == Dogs.Fight) Put("[dog] Dog", game.Dog.Ready ? 1 : .35f);
    }

    /// <summary>The three endings, side by side, and none of them first.</summary>
    private float Ends(float w, float l)
    {
        (string Do, string Then)[] all = Sites.All.Choices(game) ?? game.Running?.Choices(game) ?? [("[fire] End it", "Its bone goes into your blade."), ("[scroll] Hold: bind it", "It will fight for you once."), ("[look] Ask what it wants", "It will remember you.")];
        bool small_ = all.All(a => a.Then == ""); float each = 118, top = l - (small_ ? 25 : 37), x = w / 2 - (small_ ? all.Sum(a => _ink.Line(a.Do, 0, 0, 9.5f, default, true) + 24) - 24 : each * all.Length) / 2; _ink.Pool(w / 2, top + 11, each * 1.9f, 34, .5f);
        foreach (var (act, then) in all)
        {
            _ink.Line(act, small_ ? x : x + (each - _ink.Line(act, 0, 0, 9.5f, default, true)) / 2, top, 9.5f, Ink.Paper);
            if (small_) { x += _ink.Line(act, 0, 0, 9.5f, default, true) + 24; continue; }
            if (then != "") { var small = Ink.Lay(then, 7.2f); _ink.Say(small, x + (each - small.Width) / 2, top + 14.5f, Ink.Faint with { W = .85f }); } x += each;
        }
        return top;
    }

    /// <summary>The name of a place, when one comes there for the first time. The brush needs a moment for it.</summary>
    private void Arrival(Place place, long since)
    {
        string signs = Written.Place(place.Id); float leave = Math.Clamp((300 - since) / 50f, 0, 1), size = signs.Length > 3 ? 27 : 33, x = 52, y = 48;
        _ink.Pool(x, y + signs.Length * size / 2 + 8, 62, signs.Length * size * .5f + 50, .34f * leave);
        float down = _ink.Column(signs, x, y, size, Ink.Paper with { W = leave }, since / 70f);
        float name = Math.Clamp((since - 55) / 30f, 0, 1) * leave; if (name <= 0) return;
        var said = Ink.Lay(place.Name, 9.5f); _ink.Stroke(x - 11, y + down + 11, 22, 3, name, Ink.Vermilion with { W = name });
        _ink.Say(said, MathF.Max(20, x - said.Width / 2), y + down + 18, Ink.Paper with { W = name });
    }

    /// <summary>Somebody has named a place where one has not been. The brush puts it on the map, small, and the paper is put away again.</summary>
    private void Mentioned(Place place, long since)
    {
        string signs = Written.Place(place.Id); float leave = Math.Clamp((280 - since) / 40f, 0, 1), x = 46, y = 50; _ink.Pool(x, y + signs.Length * 10 + 6, 50, signs.Length * 10 + 38, .28f * leave);
        float down = _ink.Column(signs, x, y, 20, Ink.Faint with { W = .9f * leave }, since / 60f), name = Math.Clamp((since - 40) / 30f, 0, 1) * leave; if (name <= 0) return;
        var said = Ink.Lay(place.Name, 8.2f); _ink.Say(said, MathF.Max(20, x - said.Width / 2), y + down + 10, Ink.Faint with { W = name });
    }

    /// <summary>What the hands can do with the open scroll. The scroll itself is in <see cref="Pages"/>.</summary>
    private void Reads(float w, float l, float time)
    {
        _pages ??= new(game, _ink); _pages.Draw(Scroll, time); if (!game.Reading || Scroll.Open < .9f) return;
        if (game.Fresh != "" && game.FreshTicks < Pages.Stamps + 40) return;
        if (game.Chapter == Chapter.Page) { _ink.Middle("[fire] Out onto the ridge", l - 13, 8.5f, Ink.Paper); return; }
        string first = "";
        if (game.Leafed == Leaves.Names && Leaves.Riddle(game) is { } riddle) first = riddle.Bar != "" ? riddle.Bar + " ~ " : riddle.Written == game.Focus ? "" : "[look] Write this name ~ ";
        if (game.Leafed == Leaves.Map && Leaves.Known(game) is { Length: > 0 } known && game.Chapter == Chapter.Free) first = known[Math.Clamp(game.Spotted, 0, known.Length - 1)].Id == game.Fact("goal.pick") ? "[look] Not there now ~ " : "[look] Go there next ~ ";
        if (game.Leafed == Leaves.Work && Jobs.Of(game) is { Length: > 0 } rows) first = rows[Math.Clamp(game.Worked, 0, rows.Length - 1)].Id == Jobs.Want(game) ? "[look] Leave it for now ~ " : "[look] Do this next ~ ";
        if (game.Leafed is Leaves.Map or Leaves.Work) first += game.Leafed == Leaves.Map ? "[move] Contracts ~ " : "[move] Choose ~ ";
        _ink.Middle(first + "[scroll] Roll it up", l - 13, 8.5f, Ink.Paper);
    }
}
