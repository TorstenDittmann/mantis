using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>Everything that is written on the picture while one plays: lines, voices, the scroll, and the page behind a hunt.</summary>
internal sealed class Words(ProjectGame game, Scene scene)
{
    private readonly Hud _hud = new(640, 360);
    private readonly Typeface _ui = new(Assets.Load(typeof(ProjectGame).Assembly).Font("ui")), _text = new(Assets.Load(typeof(ProjectGame).Assembly).Font("text")), _voice = new(Assets.Load(typeof(ProjectGame).Assembly).Font("voice"));
    private static readonly Vector4 Paper = Canvas.Paper;

    private void Middle(float y, string text, TextStyle style, float width = 420)
    {
        var layout = TextLayout.Create(text, style, width);
        float x = (_hud.Width - layout.Width) / 2;
        _hud.Fill(new(x - 9, y - 4, layout.Width + 18, layout.Height + 8), new(0, 0, 0, .42f * style.Color.W));
        _hud.Text(layout, x, y);
    }

    private static string Keys(string text) => text.Replace("[fire]", "(left mouse)").Replace("[guard]", "(right mouse)").Replace("[step]", "(direction + space)").Replace("[thrust]", "(forward + left mouse)").Replace("[dog]", "(Q)").Replace("[rope]", "(G)");

    public void Draw(float aspect, float hurt)
    {
        var h = game.Hunter; var ape = game.Ape;
        _hud.Begin(aspect);
        float w = _hud.Width, l = _hud.Height;
        Vector4 white = new(.95f, .94f, .9f, 1), soft = new(.8f, .8f, .78f, .8f);
        if (hurt > 0) _hud.Fill(new(0, 0, w, l), new(.35f, 0, 0, hurt * .4f));
        if (h.Health < 45) { float low = (1 - h.Health / 45) * .35f; _hud.Fill(new(0, 0, w, 26), new(.3f, 0, 0, low)); _hud.Fill(new(0, l - 26, w, 26), new(.3f, 0, 0, low)); }
        if (h.Act == Act.Down) _hud.Fill(new(0, 0, w, l), new(0, 0, 0, Math.Clamp((h.Ticks - 60) / 80f, 0, 1)));
        if (game.Chapter == Chapter.Page && game.Since > 110) { End(w, l, white, soft); _hud.AppendTo(scene); return; }
        if (game.Reading) { Scroll(w, l); _hud.AppendTo(scene); return; }
        if (!h.Seated && h.Act != Act.Down) _hud.Fill(new(w / 2 - 1, l / 2 - 1, 2, 2), new(1, 1, 1, .7f));

        if (game.LineTicks > 0) Middle(l - 74, Keys(game.Line), new(_ui, 11) { Color = white with { W = Math.Clamp(game.LineTicks / 20f, 0, 1) } });
        if (game.VoiceTicks > 0) Middle(l * (game.Chapter == Chapter.Judge ? .06f : .19f), game.Voice, new(_voice, 16) { Color = new Vector4(1, .93f, .78f, 1) with { W = Math.Clamp(game.VoiceTicks / 25f, 0, 1) } }, 460);

        if (h.Act != Act.Down && !h.Seated)
        {
            var small = new TextStyle(_ui, 8.5f) { Color = soft };
            bool fight = game.Rival != null;
            if (fight || h.Health < 99) { _hud.Meter(new(24, l - 26, 118, 5), h.Health / 100, new(0, 0, 0, .5f), new(.75f, .16f, .12f, 1)); }
            if (fight) _hud.Meter(new(24, l - 18, 118, 3), h.Guard / 100, new(0, 0, 0, .5f), h.Broken ? new(.4f, .4f, .4f, 1) : new(.8f, .8f, .74f, 1));
            var have = new List<string>();
            if (fight && game.Dog.Mood == Dogs.Fight) have.Add(game.Dog.Ready ? "Q  Dog" : "Q  Dog ...");
            if (game.Charms > 0) have.Add($"F  {(game.Named < 0 ? "Blank paper" : Nature.All[game.Named].Name)} x{game.Charms}");
            if (game.Carried > 0 && game.Chapter == Chapter.Den) have.Add($"G  Rope x{game.Carried}");
            if (fight && ape.Here && game.Pictures > 0 && game.Called == 0) have.Add("R  Let the picture out");
            float x = w - 24;
            foreach (string s in have.AsEnumerable().Reverse()) { var t = TextLayout.Create(s, small); x -= t.Width; _hud.Text(t, x, l - 28); x -= 16; }
            string ask = game.Near is { Look: "camp" } ? "E  Search the camp" : game.Near != null ? "E  Look closer" : h.Lamp.Near && game.Chapter != Chapter.Clearing ? "E  Take up the lantern" : game.Offer is { } offer ? "E  " + offer.Text : game.Petting && h.Noise < .1f && game.Dog.Mood is Dogs.Heel or Dogs.Point ? "E  Pet the dog" : "";
            if (game.Chapter == Chapter.Judge && game.Since > 90) Ends(w, l);
            else if (ask != "") Middle(l * .6f, ask, new(_ui, 10) { Color = white });
        }
        if (game.Bound > 0) _hud.Meter(new(w / 2 - 50, l * .56f, 100, 4), game.Bound, new(0, 0, 0, .5f), Paper);
        _hud.AppendTo(scene);
    }

    private void Ends(float w, float l)
    {
        var white = new Vector4(1, .96f, .88f, 1);
        Middle(l * .72f, "Left mouse   End it. Its bone makes the blade bite deeper.\nR, hold   Bind it into the scroll. It will fight for you once.\nE   Ask what it wants. It will remember you.", new(_ui, 10) { Color = white, LineHeight = 1.5f });
    }

    private void Scroll(float w, float l)
    {
        Vector4 ink = new(.1f, .08f, .07f, 1), pale = new(.3f, .26f, .22f, 1), red = new(.55f, .08f, .05f, 1);
        _hud.Fill(new(0, 0, w, l), new(0, 0, 0, .5f));
        float x = w / 2 - 290, y = 26, wide = 580, high = l - 52;
        _hud.Fill(new(x - 8, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1)); _hud.Fill(new(x + wide, y - 5, 8, high + 10), new(.2f, .12f, .08f, 1));
        _hud.Fill(new(x, y, wide, high), new(.83f, .77f, .64f, 1));
        _hud.Text(x + 20, y + 12, "What it left", new TextStyle(_text, 17) { Color = red });
        float line = y + 38;
        var signs = game.Trail.Signs.Where(s => s.Read && s.Telling).ToArray();
        foreach (var s in signs) line += _hud.Text(x + 20, line, s.Text, new TextStyle(_text, 11.5f) { Color = ink, LineHeight = 1.05f }, 235).Height + 7;
        if (signs.Length == 0) _hud.Text(x + 20, line, "Nothing yet that says what it is.", new TextStyle(_voice, 11.5f) { Color = pale });
        _hud.Text(x + 285, y + 12, "What the old books know", new TextStyle(_text, 17) { Color = red });
        line = y + 38;
        for (int i = 0; i < Nature.All.Length; i++)
        {
            var n = Nature.All[i];
            float from = line;
            var name = new TextStyle(_text, 14) { Color = i == game.Named ? red : ink, Weight = 700 };
            var body = new TextStyle(_text, 10.5f) { Color = ink, LineHeight = 1.02f };
            var text = TextLayout.Create(n.Book + " " + n.Weak, body, 262);
            if (i == game.Focus) _hud.Fill(new(x + 279, from - 3, 284, text.Height + 24), new(.72f, .62f, .44f, 1));
            _hud.Text(x + 285, line, $"{n.Name}, {n.Called}", name); line += 17;
            _hud.Text(text, x + 285, line); line += text.Height + 9;
        }
        string foot = !game.Camped ? "You need paper and a brush to write a name.    R  Close" : game.Charms < 3 && game.Named >= 0 ? "The ink is dry.    R  Close" : "W S  Choose    E  Write this name on your three papers    R  Close";
        _hud.Text(x + 20, y + high - 20, foot, new TextStyle(_ui, 9.5f) { Color = pale });
    }

    private void End(float w, float l, Vector4 white, Vector4 soft)
    {
        float t = Math.Clamp((game.Since - 110) / 60f, 0, 1);
        _hud.Fill(new(0, 0, w, l), new(.02f, .02f, .03f, .86f * t));
        if (t < 1) return;
        var n = game.Nature;
        var (head, told, left) = game.Verdict switch
        {
            Verdict.Killed => ($"You killed the {n.Name}", "The women walk home behind you and nobody speaks. In the year's last parade there will be one more, and it will be angry.", $"Bone for the blade. It bites {12 * game.Bones} percent deeper."),
            Verdict.Bound => ($"The {n.Name} is in the scroll", "The ink is still wet and it breathes. You can feel its weight on your back.", "Let it out once, in a fight of your choice (R)."),
            _ => ($"You settled it with the {n.Name}", $"{n.Grievance} {n.Settled}", "It will remember you once, when you fall.")
        };
        float x = w / 2 - 210, y = 52;
        _hud.Text(x, y, head, new TextStyle(_text, 26) { Color = white }); y += 40;
        y += _hud.Text(x, y, told, new TextStyle(_voice, 14) { Color = soft with { W = 1 } }, 420).Height + 14;
        _hud.Text(x, y, left, new TextStyle(_ui, 11) { Color = new(1, .82f, .5f, 1) }); y += 30;
        string named = game.Named < 0 ? $"You never named it. It was a {n.Name}." : game.RightName ? "You gave it its right name." : $"You called it {Nature.All[game.Named].Name}. It was a {n.Name}.";
        foreach (string s in new[] { named, $"Signs read: {game.Trail.Read} of {game.Trail.Telling}", $"Time: {game.Clock / 3600}:{game.Clock / 60 % 60:00}      Falls: {game.Falls}", game.Verdict == Verdict.Killed ? $"The village pays {game.Fee} mon" : game.Verdict == Verdict.Bound ? $"The village pays {game.Fee / 2} mon. There is no body" : "The village pays nothing" })
        { _hud.Text(x, y, s, new TextStyle(_ui, 11) { Color = white }); y += 18; }
        _hud.Text(x, y + 18, "Behind the den the slope climbs to a ridge. Up there it is getting light.", new TextStyle(_voice, 13) { Color = soft with { W = 1 } });
        if (game.Since > 200) _hud.Text(x, y + 42, "Space or left mouse   Out onto the ridge          R   Hunt another beast", new TextStyle(_ui, 11) { Color = new(1, .82f, .5f, 1) });
    }
}
