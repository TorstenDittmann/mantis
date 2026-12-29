using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    /// <summary>What the signs and the edge of the picture show: how lit and how loud the creature is, what the light does to it, and what blood does.</summary>
    internal readonly record struct Sign(float Open, float Ring, float Hurt, float Burn, float Feast, float Health);
    internal (Sign Before, Sign Now) Signs => (_signs.Before, _signs.Now);
    private (Sign Before, Sign Now) _signs;
    private int _feastAt = -9999;

    private void Ease()
    {
        var now = _signs.Now;
        bool plays = _phase == Phase.Play;
        static float Go(float from, float to, float up, float down) => from + (to - from) * (to > from ? up : down);
        float loud = Math.Clamp(_noise / 9, 0, 1), feast = plays ? MathF.Exp(-(Tick - _feastAt) * .02f) : 0;
        _signs = (now, new(Go(now.Open, Math.Clamp(_exposure * 1.25f, 0, 1), .12f, .12f), Go(now.Ring, loud, .5f, .1f), Go(now.Hurt, plays ? 1 - _health : 0, .2f, .03f), Go(now.Burn, plays ? Math.Clamp(_beam * 1.1f, 0, 1) : 0, .3f, .12f), Go(now.Feast, feast, .3f, .1f), now.Health + (_health - now.Health) * .15f));
    }

    private string _line = "";
    private int _lineAt = -9999, _lineFor;

    /// <summary>The line at the bottom of the picture, and how visible it is.</summary>
    internal (string Text, float Share) Line => (_line, Math.Clamp(MathF.Min((Tick - _lineAt) / 20f, (_lineAt + _lineFor - Tick) / 30f), 0, 1));

    /// <summary>Show a line. With an id it appears once in a game.</summary>
    private void Tell(string text, string? once = null, int seconds = 5)
    {
        if (once != null && !_seenHints.Add(once)) return;
        (_line, _lineAt, _lineFor) = (text, Tick, seconds * TicksPerSecond);
    }

    private string _caption = "", _speaker = "";
    private int _captionAt = -9999, _captionFor;
    private bool _captionOwn;
    /// <summary>What somebody says now, who it is, and how visible it is.</summary>
    internal (string Text, string Who, bool Own, float Share) Spoken => (_caption, _speaker, _captionOwn, Math.Clamp(MathF.Min((Tick - _captionAt) / 8f, (_captionAt + _captionFor - Tick) / 16f), 0, 1));

    private void Caption(string text, int ticks, string who, bool own = false)
    {
        (_caption, _speaker, _captionAt, _captionFor, _captionOwn) = (text, who, Tick, ticks + 35, own);
    }

    private bool Silent => Tick > _lineAt + _lineFor + 40;

    /// <summary>One thing at a time, at the moment it matters.</summary>
    private void Teach()
    {
        if (_phase != Phase.Play) return;
        if (Wave == 0 && WaveTicks == 390 && You.Up.Y < -.6f) Tell("They cannot see you up here. Crawl.", "start", 5);
        if (!Silent) return;
        if (Heart.Carrier != null) Tell("Take the one who carries your heart before he reaches the fire.", "carrier", 6);
        else if (_beam > .3f) Tell("Their light burns you. Get out of the beam.", "beam", 5);
        else if (_health < .6f && _beam < .1f) Tell("Darkness heals you. Blood heals you faster.", "heal", 5);
        else if (Prey is { } man && Above(man)) Tell("Right above him. Click, and he is gone before he can scream.", "above", 6);
        else if (Prey is { Ready: true }) Tell("He holds his light on you. From the front he will throw you off.", "ready", 5);
        else if (Prey != null) Tell("Click to jump at him. The others will hear it.", "pounce", 5);
        else if (_carried != null) Tell("F lets go of a body. On a ceiling it stays there, for the others to find. Click throws it.", "body", 7);
        else if (WaveTicks > 420 && Wave == 0) Tell("Every wall is a floor to you. Space leaps to the place you look at.", "climb", 7);
        else if (Aimed.Kind == Grip.Lamp) Tell("Put out the lamps. A man in the dark is half yours already.", "lamp", 6);
        else if (Held != null) Tell("Click to throw it: at his lantern, at him, or where he should look.", "throw", 6);
        else if (Taken > 0 && _runTicks > 2000) Tell("R speaks with the voice of the last man you took. A friend will come and look.", "voice", 7);
        else if (Storm.Rumble > .6f && WaveTicks > 900) Tell("Thunder covers every sound.", "thunder", 4);
        else if (Men.Any(m => m.Mode == Mode.Flee && !m.Leaves)) Tell("He runs for the front door. Shut it, or be faster.", "flee", 5);
        else if (Taken == 0 && WaveTicks > 1500) Tell("You hear their hearts through the walls. The faster one beats, the closer he is to breaking.", "hearts", 7);
    }

    /// <summary>What the claws could do now, by key.</summary>
    internal IEnumerable<(string Key, string Text)> Prompts()
    {
        if (_phase != Phase.Play || _deed != Deed.None) yield break;
        if (_carried != null)
        {
            yield return ("F", You.Up.Y < -.6f ? "Hang him here" : "Let go");
            yield return ("Click", "Throw him");
            yield break;
        }
        switch (Aimed.Kind)
        {
            case Grip.Item: yield return ("F", $"Take the {Items[Aimed.Index].Title}"); break;
            case Grip.Lamp: yield return ("F", "Put it out"); break;
            case Grip.Door: yield return ("F", "Slam the door"); break;
            case Grip.Body: yield return ("F", $"Lift {Men[Aimed.Index].Who.Title}"); break;
            case Grip.Heart: yield return ("F", "Take back your heart"); break;
            case Grip.Rope: yield return ("F", "Cut the chandelier"); break;
        }
        if (Held is { } held) yield return ("Click", $"Throw the {held.Title}");
        else if (Prey is { } man) yield return ("Click", man.Ready ? "His light is on you" : Above(man) ? $"Pull {man.Who.Title} up" : $"Jump at {man.Who.Title}");
    }
}

/// <summary>The title, the few signs during play, and the last page.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Bone = new(.93f, .88f, .78f, 1), Dim = new(.62f, .58f, .5f, 1), Red = new(1, .13f, .07f, 1), Amber = new(1, .72f, .34f, 1);
    private readonly Hud _hud = new();
    private readonly Typeface _text = new(Assets.Load(typeof(ProjectGame).Assembly).Font("text")), _whisper = new(Assets.Load(typeof(ProjectGame).Assembly).Font("whisper"));
    private readonly Dictionary<(string, float, bool, float), TextLayout> _words = [];
    private float _open, _ring, _time;

    private TextLayout Words(string text, float size, bool whisper = false, float width = float.PositiveInfinity)
    {
        var key = (text, size, whisper, width);
        if (_words.TryGetValue(key, out var ready)) return ready;
        if (_words.Count > 200) _words.Clear();
        var style = new TextStyle(whisper ? _whisper : _text, size) { Color = Vector4.One };
        var layout = TextLayout.Create(text, style, width);
        if (layout.Lines.Count == 2 && layout.Lines[1].Width < layout.Width * .55f)
        {
            // Avoid leaving the last word of a spoken line on its own.
            float balanced = (layout.Lines[0].Width + layout.Lines[1].Width) * .58f;
            var shorter = TextLayout.Create(text, style, balanced);
            if (shorter.Lines.Count == 2) layout = shorter;
        }
        return _words[key] = layout;
    }

    private void Middle(string text, float y, float size, Vector4 color, bool whisper = false)
    {
        if (color.W <= .003f) return;
        var words = Words(text, size, whisper);
        float x = _hud.Width / 2 - words.Width / 2;
        _hud.Text(words, x + size * .04f, y + size * .06f, new(0, 0, 0, color.W * .7f));
        _hud.Text(words, x, y, color);
    }

    private static Vector4 Fade(Vector4 color, float share) => color with { W = color.W * Math.Clamp(share, 0, 1) };

    public void Draw(Scene scene, ProjectGame game, float aspect, float blend)
    {
        var (before, now) = game.Signs;
        (_open, _ring) = (float.Lerp(before.Open, now.Open, blend), float.Lerp(before.Ring, now.Ring, blend));
        _time = (game.PhaseTicks - 1 + blend) / 60f;
        _hud.Begin(aspect);
        switch (game.Phase)
        {
            case Phase.Title: Title(); break;
            case Phase.Play: Play(scene, game, blend); break;
            case Phase.Dead: Dead(game); break;
            case Phase.Dawn or Phase.Over when game.Morning > 0: Over(game, (game.Morning - 1 + blend) / 60 - 2.2f); break;
        }
        _hud.AppendTo(scene);
    }

    /// <summary>All letters in their sizes, so that none is cut while the game plays.</summary>
    public void Prepare(Scene scene, float aspect)
    {
        _hud.Begin(aspect);
        const string letters = "abcdefghijklmnopqrstuvwxyz ABCDEFGHIJKLMNOPQRSTUVWXYZ .,'!?0123456789";
        foreach (float size in (float[])[7.5f, 8, 8.5f, 9]) Middle(letters, 20, size, Bone, true);
        Middle(letters, 40, 6, Bone);
        Eye(new(60, 60), false, 1);
        Heart(new(90, 60), 5, Red, 0, 1);
        _hud.AppendTo(scene);
    }

    private void Title()
    {
        float t = _time, h = _hud.Height;
        Middle("Hush", h * .385f, 54, Fade(Bone, (t - .6f) / 1.6f));
        Middle("Men have come to rob an old house. It is yours, and you are hungry.", h * .69f, 9, Fade(Bone, (t - 2.2f) / 1.4f), true);
        float keys = (t - 3.4f) / 1.2f;
        Row(h * .77f, keys, [("WASD", "Crawl, on any wall"), ("Shift", "Gallop"), ("Space", "Leap")]);
        Row(h * .828f, keys, [("Click", "Take, throw"), ("F", "Use"), ("R", "Speak with his voice")]);
        Middle("Click to begin", h * .898f, 8, Fade(Bone, keys) * new Vector4(1, 1, 1, .62f + .38f * Sin(t * 2.2f)), true);
        Middle("Best with headphones, in a dark room", h * .955f, 5, Fade(Dim, keys - .4f), true);
    }

    private void Row(float y, float share, ReadOnlySpan<(string Key, string Text)> rows)
    {
        share = Math.Clamp(share, 0, 1);
        if (share <= 0) return;
        const float size = 6, gap = 11;
        float width = -gap;
        foreach (var (key, text) in rows) width += Words(key, size).Width + 7 + Words(text, size).Width + 3.5f + gap;
        float x = _hud.Width / 2 - width / 2;
        foreach (var (key, text) in rows)
        {
            var (cap, words) = (Words(key, size), Words(text, size));
            _hud.Panel(new(x, y - 1.2f, cap.Width + 7, 9.4f), new(new(.02f, .018f, .015f, .55f * share), new(.75f, .68f, .55f, .7f * share), .45f, 1.8f));
            _hud.Text(cap, x + 3.5f, y + 3.5f - cap.Height / 2, Fade(Bone, share));
            x += cap.Width + 10.5f;
            _hud.Text(words, x + .3f, y + 3.9f - words.Height / 2, new(0, 0, 0, .7f * share));
            _hud.Text(words, x, y + 3.5f - words.Height / 2, Fade(Bone, share));
            x += words.Width + gap;
        }
    }

    private void Play(Scene scene, ProjectGame game, float blend)
    {
        float w = _hud.Width, h = _hud.Height;
        Hearts(scene, game, blend);
        var (before, now) = game.Signs;
        // The eye opens with the light on the creature, and a ring around it grows with its noise.
        Eye(new(w / 2, h - 15), game.Men.Any(m => m.Knows), .35f + .5f * MathF.Max(_open, _ring));
        // What is left of it.
        float health = Math.Clamp(float.Lerp(before.Health, now.Health, blend), 0, 1);
        if (health < .985f)
        {
            float half = 34 * health, pulse = .7f + .3f * game.PulseAt(blend);
            _hud.Fill(new(w / 2 - 34, h - 6.4f, 68, .9f), new(1, 1, 1, .10f));
            _hud.Fill(new(w / 2 - half, h - 6.6f, half * 2, 1.3f), new(1, .16f, .08f, .9f * pulse));
        }
        if (game.Deed == Deed.None) _hud.Panel(new(w / 2 - .7f, h / 2 - .7f, 1.4f, 1.4f), new(new(1, .97f, .9f, game.Prey != null ? .95f : .35f), Radius: .7f));
        Row(h * .60f, 1, [.. game.Prompts()]);

        var (said, who, own, clear) = game.Spoken;
        if (said != "" && clear > 0)
        {
            float scale = Math.Clamp(h / 240, 1, 1.45f);
            var name = Words(who, 6.2f * scale);
            var text = Words(said, 8 * scale, true, w - name.Width - 36);
            float width = name.Width + 4 + text.Width;
            float x = (w - width) / 2, y = h * .80f - (text.Height - 8 * scale) / 2;
            // Dialogue can pass over the snow in the open door or over a lit chandelier.
            _hud.Panel(new(x - 6, y - 2, width + 12, text.Height + 4), new(new(.012f, .010f, .009f, .67f * clear), Radius: 2.5f));
            _hud.Text(name, x, y + 1.7f * scale, Fade(own ? Red : Amber, clear));
            _hud.Text(text, x + name.Width + 4, y, Fade(Bone, clear));
        }
        var (line, share) = game.Line;
        if (line != "" && game.Deed == Deed.None) Middle(line, h * .705f, 7.5f, Fade(Bone, share * .9f), true);

        // The hunter hangs from the ceiling in the middle of the opening shot.
        // Keep the visit beside it, opposite the row of lights.
        float since = (game.WaveTicks + blend) / 60;
        if (game.Rest == 0 && since is > .6f and < 5f)
        {
            float seen = Math.Clamp(MathF.Min((since - .6f) / .9f, (5 - since) / 1.2f), 0, 1);
            void Caption(TextLayout words, float y, Vector4 color)
            {
                _hud.Text(words, 12.5f, y + .7f, new(0, 0, 0, .85f * seen));
                _hud.Text(words, 12, y, Fade(color, seen));
            }
            Caption(Words(game.Wave switch { 0 => "The first visit", 1 => "The second visit", _ => "The last visit" }, 12), 7, Bone);
            string[] names = [.. game.Men.Where(m => m.Mode is not (Mode.Away or Mode.Dead or Mode.Gone)).Select(m => m.Who.Title)];
            if (names.Length > 1) Caption(Words($"{string.Join(", ", names[..^1])} and {names[^1]}", 7.5f, true), 23, Amber);
        }
        // One light for each of the eight.
        for (int i = 0; i < game.Men.Length; i++)
        {
            var man = game.Men[i];
            var at = new Vector2(w - 12 - (game.Men.Length - 1 - i) * 7.5f, 12);
            if (man.Mode == Mode.Dead) { _hud.Line(at + new Vector2(-1.7f, -1.7f), at + new Vector2(1.7f, 1.7f), .8f, Fade(Red, .85f)); _hud.Line(at + new Vector2(1.7f, -1.7f), at + new Vector2(-1.7f, 1.7f), .8f, Fade(Red, .85f)); }
            else if (man.Mode == Mode.Gone) _hud.Ring(at, 1.7f, .6f, Fade(Dim, .5f));
            else if (man.Mode == Mode.Away) _hud.Panel(new(at.X - .6f, at.Y - .6f, 1.2f, 1.2f), new(Fade(Dim, .45f), Radius: .6f));
            else _hud.Panel(new(at.X - 1.7f, at.Y - 1.7f, 3.4f, 3.4f), new(Fade(man.Lit ? Amber : Dim, .9f), Radius: 1.7f));
        }
        if (game.Heart.Burned > 0)
        {
            Middle("Your heart is burning", h * .10f, 9, Fade(Red, .75f + .25f * Sin(game.Tick * .2f)), true);
            _hud.Fill(new(w / 2 - 40, h * .165f, 80, 1.2f), new(1, 1, 1, .15f));
            _hud.Fill(new(w / 2 - 40, h * .165f, 80 * (1 - game.Heart.Burned), 1.2f), Red);
        }
        else if (game.Heart is { Carrier: not null } or { Home: false, Taken: false })
            if (Place(scene, game.Heart.At + new Vector3(0, .3f, 0)) is { } at) { Heart(at, 4.5f, Red, game.PulseAt(blend), 1); _hud.Ring(at, 8, .7f, Fade(Red, .6f)); }
    }

    /// <summary>Where a point of the house is in the picture, or null behind the eyes.</summary>
    private Vector2? Place(Scene scene, Vector3 at)
    {
        var p = Vector4.Transform(new Vector4(at, 1), scene.ViewProjection);
        if (p.W < .3f) return null;
        return new((p.X / p.W * .5f + .5f) * _hud.Width, (.5f - p.Y / p.W * .5f) * _hud.Height);
    }

    /// <summary>It hears every heart in the house. The ring around one fills while he notices something.</summary>
    private void Hearts(Scene scene, ProjectGame game, float blend)
    {
        foreach (var man in game.Men)
        {
            if (!man.Free) continue;
            var chest = Vector3.Lerp(man.Before, man.Feet, blend) + new Vector3(0, man.Mode == Mode.Cower ? .5f : 1.28f, 0);
            float far = Vector3.Distance(chest, game.You.At);
            if (Place(scene, chest) is not { } at || at.X < -20 || at.X > _hud.Width + 20) continue;
            float near = Math.Clamp(1.15f - far / 26, .25f, 1), rate = 1.1f + 1.9f * man.Fear, t = (game.Tick - 1 + blend) / 60f * rate + man.Number * .37f;
            t -= Floor(t);
            float beat = Exp(-t * 6) + .5f * Exp(-Abs(t - .26f) * 16), size = Math.Clamp(20 / MathF.Max(2, far), 2, 4.2f);
            Heart(at, size, Vector4.Lerp(Red, Bone, .35f * MathF.Max(0, man.Fear - .6f)), beat, near * (.5f + .5f * beat));
            var over = at with { Y = at.Y - size * 1.5f - 8 };
            if (man.Knows) { _hud.Line(over + new Vector2(0, -3.4f), over + new Vector2(0, 1), 1.3f, Red); _hud.Panel(new(over.X - .7f, over.Y + 2.3f, 1.4f, 1.4f), new(Red, Radius: .7f)); }
            else if (man.Sight > .06f && man.Mode != Mode.Hunt) { _hud.Ring(over, 3, .8f, new(0, 0, 0, .4f)); _hud.Arc(over, 3, -PI / 2, Tau * MathF.Min(1, man.Sight), 1, Amber); }
        }
        if (game.Prey is { } prey && Place(scene, prey.Chest) is { } aim)
        {
            // Four claws close around whom it could take.
            var color = prey.Ready ? Fade(Dim, .7f) : Fade(Bone, .95f);
            float r = 11 + 1.5f * Sin(game.Tick * .15f);
            for (int k = 0; k < 4; k++) _hud.Arc(aim, r, k * PI / 2 + PI / 4 - .28f, .56f, .9f, color);
        }
    }

    private void Heart(Vector2 at, float size, Vector4 color, float beat, float strength)
    {
        float r = size * (.42f + .16f * beat);
        color.W = strength;
        _hud.Panel(new(at.X - size * 1.4f, at.Y - size * 1.4f, size * 2.8f, size * 2.8f), new(color with { W = strength * .16f }, Radius: size * 1.4f));
        _hud.Panel(new(at.X - r, at.Y - r, r * 2, r * 2), new(color, Radius: r));
        if (beat > .05f) _hud.Ring(at, size * (1.1f + .9f * (1 - beat)), .5f, color with { W = strength * beat * .6f });
    }

    private void Eye(Vector2 at, bool known, float strength)
    {
        var color = Vector4.Lerp(new(.55f, .62f, .7f, 1), known ? new(1, .22f, .12f, 1) : new(1, .8f, .45f, 1), known ? 1 : _open) with { W = strength };
        const int n = 18;
        float wide = 8.5f, high = .5f + 4.6f * _open;
        Span<Vector2> upper = stackalloc Vector2[n + 1], lower = stackalloc Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float x = i / (float)n * 2 - 1, y = (1 - x * x) * high;
            upper[i] = at + new Vector2(x * wide, -y);
            lower[i] = at + new Vector2(x * wide, y * .8f);
        }
        _hud.Polyline(upper, .8f, color, cap: LineCap.Round);
        _hud.Polyline(lower, .8f, color, cap: LineCap.Round);
        if (_open > .06f) { float r = MathF.Min(2.5f, high * .72f); _hud.Panel(new(at.X - r, at.Y - r, r * 2, r * 2), new(color, Radius: r)); }
        if (_ring > .02f)
            foreach (float side in (float[])[0, PI])
                for (int k = 0; k < 3; k++)
                {
                    float share = Math.Clamp(_ring * 3 - k, 0, 1);
                    if (share > .02f) _hud.Arc(at, 12 + k * 3.6f, side - .5f, 1, .8f, color with { W = share * (.9f - .2f * k) });
                }
    }

    private void Dead(ProjectGame game)
    {
        float t = _time - 1.5f, h = _hud.Height;
        if (t < 0) return;
        _hud.Fill(new(0, 0, _hud.Width, h), new(0, 0, 0, Math.Clamp(t * 2, 0, 1)));
        Middle(game.HeartBurned ? "Your heart is ash." : "The light had you.", h * .36f, 22, Fade(Bone, t / .8f));
        Middle(game.Fewer ? "But an old house forgets nothing. Whom you took stays yours. The others stand at the door again." : game.Wave switch { 0 => "But an old house forgets nothing. They stand at the door again.", 1 => "But an old house forgets nothing. Barlow stands at the door again.", _ => "But an old house forgets nothing. The Canon stands at the door again." }, h * .54f, 9, Fade(Dim, (t - .7f) / .8f), true);
        Middle("Click to go on", h * .82f, 7.5f, Fade(Bone, (t - 1) / .6f) * new Vector4(1, 1, 1, .6f + .4f * Sin(t * 2.4f)), true);
    }

    private void Over(ProjectGame game, float t)
    {
        float h = _hud.Height;
        Middle("Morning", h * .40f, 34, Fade(Bone, (t - .6f) / 1.4f));
        int seconds = game.PlayTicks / 60;
        string[] count = ["Nobody", "One man", "Two men", "Three men", "Four men", "Five men", "Six men", "Seven men", "All eight"];
        string fate = game.Escaped switch { 0 => "Nobody is left to tell of you.", 1 => "One got away. He will tell it all his life, and nobody will believe him.", var n => $"{count[Math.Min(n, 8)]} got away. The village will keep its children in." };
        Middle($"{count[Math.Clamp(game.Taken, 0, 8)]} stayed in the house.", h * .605f, 9.5f, Fade(Bone, t - 1.8f), true);
        Middle(fate, h * .675f, 9.5f, Fade(Bone, t - 2.8f), true);
        Middle($"The night took {(seconds < 60 ? $"{seconds} seconds" : $"{seconds / 60} minutes and {seconds % 60} seconds")}. You put out {game.Snuffed switch { 0 => "no lights", 1 => "one light", var n => $"{n} lights" }}, and were seen {(game.Seen == 1 ? "once" : $"{game.Seen} times")}.", h * .765f, 7.5f, Fade(Dim, t - 3.8f), true);
        Middle(game.Deaths == 0 ? "The light never had you." : game.Deaths == 1 ? "The light had you once." : $"The light had you {game.Deaths} times.", h * .82f, 7.5f, Fade(Dim, t - 4.4f), true);
        Middle("Click for another night", h * .905f, 7.5f, Fade(Bone, t - 6) * new Vector4(1, 1, 1, .6f + .4f * Sin(t * 2.4f)), true);
    }
}
