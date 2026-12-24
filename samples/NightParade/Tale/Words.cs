using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>Everything that is written on the picture while one plays: lines, voices, keys, the scroll, and the page behind a hunt.</summary>
internal sealed class Words(ProjectGame game, Scene scene)
{
    /// <summary>NIGHT_SAY="line|voice" shows words in pictures of any stage, to look at how they sit.</summary>
    private static readonly string[]? Said = Environment.GetEnvironmentVariable("NIGHT_SAY")?.Split('|');
    private readonly Ink _ink = new();
    private float _health = 1, _guard = 1, _lost = 1, _bars;
    private string _line = "", _voice = "", _ask = "";
    private long _lineAt, _voiceAt, _askAt, _was;

    /// <summary>Words come in within an eighth of a second and leave slowly.</summary>
    private static float Shown(long since, int left) => Math.Clamp(since / 8f, 0, 1) * Math.Clamp(left / 24f, 0, 1);

    public void Draw(float aspect, float hurt)
    {
        var h = game.Hunter; long now = game.Tick; var hud = _ink.Hud;
        hud.Begin(aspect);
        float w = hud.Width, l = hud.Height, pass = Math.Clamp(now - _was, 0, 30) / 60f; _was = now;
        if (now < _lineAt || now < _voiceAt) (_line, _voice, _ask) = ("", "", "");
        if (game.Line != _line) (_line, _lineAt) = (game.Line, now);
        if (game.Voice != _voice) (_voice, _voiceAt) = (game.Voice, now);

        // The world itself says that one is hurt: it closes in from the edges.
        float low = Math.Clamp((45 - h.Health) / 45, 0, 1);
        _ink.Edges(new(.24f, .008f, .006f, Math.Clamp(hurt * .75f + low * (.55f + .12f * MathF.Sin(now * .11f)), 0, .95f)));
        if (h.Act == Act.Down) hud.Fill(new(0, 0, w, l), new(.01f, .01f, .012f, Math.Clamp((h.Ticks - 60) / 80f, 0, 1)));
        if (game.Chapter == Chapter.Page && game.Since > 110) { End(w, l); hud.AppendTo(scene); return; }
        if (game.Reading) { Scroll(w, l); hud.AppendTo(scene); return; }
        if (!h.Seated && h.Act != Act.Down) hud.Panel(new(w / 2 - .9f, l / 2 - .9f, 1.8f, 1.8f), new(new(1, .97f, .9f, .6f), new(0, 0, 0, .35f), .3f, .9f));

        bool free = h.Act != Act.Down && !h.Seated, choice = free && game.Choosing;
        // Everything in the middle stands in the lowest fifth and grows upward: what one can do, what one sees, what somebody says.
        float bottom = l - 13;
        if (choice) bottom = Ends(w, l) - 5;
        else if (free)
        {
            string ask = game.Near is { Look: "camp" } ? "[look] Search the camp" : game.Near != null ? "[look] Look closer" : h.Lamp.Near && game.Chapter != Chapter.Clearing ? "[look] Take up the lantern" : game.Offer is { } offer ? "[look] " + offer.Text : game.Petting && h.Noise < .1f && game.Dog.Mood is Dogs.Heel or Dogs.Point ? "[look] Pet the dog" : "";
            if (ask != _ask) (_ask, _askAt) = (ask, now);
            if (ask != "") bottom = _ink.Middle(ask, bottom, 8.5f, Ink.Paper with { W = Math.Clamp((now - _askAt) / 8f, 0, 1) }) - 4;
        }
        if (Said is [var line, var voice]) { bottom = _ink.Middle(line, bottom, 9.5f, Ink.Paper) - 5; _ink.Middle(voice, bottom, 10.5f, Ink.Warm, 340); }
        if (game.LineTicks > 0) bottom = _ink.Middle(game.Line, bottom, 9.5f, Ink.Paper with { W = Shown(now - _lineAt, game.LineTicks) }) - 5;
        if (game.VoiceTicks > 0) _ink.Middle(game.Voice, bottom, 10.5f, Ink.Warm with { W = Shown(now - _voiceAt, game.VoiceTicks) }, 340);

        Bars(l, pass);
        if (free && !choice) Tools(w, l);
        if (game.Bound > 0) _ink.Stroke(w / 2 - 60, l * .56f, 120, 9, game.Bound, Ink.Vermilion);
        if (game.Arrived is { } place && now - game.ArrivedAt is >= 0 and < 300 and var since) Arrival(place, since);
        hud.AppendTo(scene);
    }

    /// <summary>Two pulls of the brush: life in vermilion, and under it, thinner, how long the arms still hold. What a blow took stays for a moment as a pale stain.</summary>
    private void Bars(float l, float pass)
    {
        var h = game.Hunter; bool fight = game.Rival != null; float health = h.Health / 100, guard = h.Guard / 100;
        _bars = Math.Clamp(_bars + (h.Act != Act.Down && !h.Seated && !game.Choosing && (fight || health < .99f) ? 4 : -1.2f) * pass, 0, 1);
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
        if (game.Carried > 0 && game.Chapter == Chapter.Den) Put($"[rope] Bell rope ×{game.Carried}");
        if (game.Charms > 0) Put($"[charm] {(game.Named < 0 ? "Blank paper" : Nature.All[game.Named].Name)} ×{game.Charms}");
        if (fight && game.Dog.Mood == Dogs.Fight) Put("[dog] Dog", game.Dog.Ready ? 1 : .35f);
    }

    /// <summary>The three endings, side by side, and none of them first.</summary>
    private float Ends(float w, float l)
    {
        (string Do, string Then)[] all = [("[fire] End it", "Its bone goes into your blade."), ("[scroll] Hold: bind it", "It will fight for you once."), ("[look] Ask what it wants", "It will remember you.")];
        float each = 118, top = l - 37, x = w / 2 - each * 1.5f; _ink.Pool(w / 2, top + 11, each * 1.9f, 34, .5f);
        foreach (var (act, then) in all)
        {
            _ink.Line(act, x + (each - _ink.Line(act, 0, 0, 9.5f, default, true)) / 2, top, 9.5f, Ink.Paper);
            var small = Ink.Lay(then, 7.2f); _ink.Say(small, x + (each - small.Width) / 2, top + 14.5f, Ink.Faint with { W = .85f }); x += each;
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

    private void Scroll(float w, float l)
    {
        Vector4 ink = Ink.Black, pale = new(.36f, .30f, .24f, 1), red = new(.62f, .11f, .06f, 1); var hud = _ink.Hud;
        hud.Fill(new(0, 0, w, l), new(0, 0, 0, .5f));
        float x = w / 2 - 290, y = 26, wide = 580, high = l - 52;
        hud.Fill(new(x - 8, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1)); hud.Fill(new(x + wide, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1));
        hud.Fill(new(x, y, wide, high), new(.83f, .77f, .64f, 1));
        _ink.Write("What it left", x + 20, y + 12, 15, red);
        float line = y + 38;
        var signs = game.Trail.Signs.Where(s => s.Read && s.Telling).ToArray();
        foreach (var s in signs) line += _ink.Write(s.Text, x + 20, line, 9.5f, ink, 235) + 7;
        if (signs.Length == 0) _ink.Write("Nothing yet that says what it is.", x + 20, line, 9.5f, pale);
        _ink.Write("What the old books know", x + 285, y + 12, 15, red);
        line = y + 38;
        for (int i = 0; i < Nature.All.Length; i++)
        {
            var n = Nature.All[i]; float from = line; string body = n.Book + " " + n.Weak; float tall = Ink.Lay(body, 9, 262, false, 1.3f).Height;
            if (i == game.Focus) hud.Fill(new(x + 279, from - 3, 284, tall + 24), new(.72f, .62f, .44f, 1));
            _ink.Write($"{n.Name}, {n.Called}", x + 285, line, 11.5f, i == game.Named ? red : ink); line += 17;
            line += _ink.Write(body, x + 285, line, 9, ink, 262) + 9;
        }
        string foot = !game.Camped ? "You need paper and a brush to write a name. ~ [scroll] Close" : game.Charms < 3 && game.Named >= 0 ? "The ink is dry. ~ [scroll] Close" : "[look] Write this name on your three papers ~ [scroll] Close";
        _ink.Line(foot, x + 20, l - 19, 8.5f, Ink.Paper);
    }

    private void End(float w, float l)
    {
        float t = Math.Clamp((game.Since - 110) / 60f, 0, 1);
        _ink.Hud.Fill(new(0, 0, w, l), new(.012f, .012f, .018f, .8f * t));
        if (t < 1) return;
        var n = game.Nature; float since = game.Since - 170;
        var (sign, head, told, left) = game.Verdict switch
        {
            Verdict.Killed => ("殺", $"You killed the {n.Name}", "The women walk home behind you and nobody speaks. In the year's last parade there will be one more, and it will be angry.", $"Bone for the blade. It bites {12 * game.Bones} percent deeper."),
            Verdict.Bound => ("封", $"The {n.Name} is in the scroll", "The ink is still wet and it breathes. You can feel its weight on your back.", "[scroll] lets it out once, in a fight of your choice."),
            _ => ("和", $"You settled it with the {n.Name}", $"{n.Grievance} {n.Settled}", "It will remember you once, when you fall.")
        };
        float x = w / 2 - 130, y = 66;
        _ink.Column(Written.Beast(n.Name), w / 2 - 188, 62, 46, Ink.Paper, since / 60);
        _ink.Column(sign, w / 2 - 188, 74 + Written.Beast(n.Name).Length * 47, 26, Ink.Vermilion, (since - 40) / 40);
        _ink.Say(head, x, y, 19, Ink.Paper); y += 34;
        var body = Ink.Lay(told, 11, 330); _ink.Say(body, x, y, Ink.Warm); y += body.Height + 10;
        _ink.Line(left, x, y, 9.5f, Ink.Paper); y += 26;
        string named = game.Named < 0 ? $"You never named it. It was a {n.Name}." : game.RightName ? "You gave it its right name." : $"You called it {Nature.All[game.Named].Name}. It was a {n.Name}.";
        foreach (string s in new[] { named, $"Signs read: {game.Trail.Read} of {game.Trail.Telling}", $"{game.Clock / 3600}:{game.Clock / 60 % 60:00} on its trail, {(game.Falls == 0 ? "and never down" : game.Falls == 1 ? "down once" : $"down {game.Falls} times")}", game.Verdict == Verdict.Killed ? $"The village owes you {game.Fee} mon." : game.Verdict == Verdict.Bound ? $"The village owes you {game.Fee / 2} mon. There is no body." : "The village owes you nothing, it will say." })
        { _ink.Say(s, x, y, 8.8f, Ink.Faint); y += 14; }
        if (game.Since <= 200) return;
        _ink.Middle("Behind the den the slope climbs to a ridge. Up there it is getting light.", l - 40, 10.5f, Ink.Warm);
        const string Go = "[fire] Out onto the ridge ~ [scroll] Hunt another beast"; _ink.Line(Go, (w - _ink.Line(Go, 0, 0, 8.5f, default, true)) / 2, l - 28, 8.5f, Ink.Paper);
    }
}

