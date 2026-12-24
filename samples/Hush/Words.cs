using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    /// <summary>What the signs and the edge of the picture show: how lit and how loud the player is, and how close the end.</summary>
    internal readonly record struct Sign(float Open, float Ring, float Dread);
    internal (Sign Before, Sign Now) Signs { get; private set; }

    private void Ease()
    {
        var now = Signs.Now;
        float near = _phase == Phase.Play && Hunter.Awake ? Math.Clamp(1 - Vector3.Distance(Feet, Hunter.Feet) / 9, 0, 1) * (Hunter.Knows ? 1 : .45f) : 0, loud = Math.Clamp(_noise / 11, 0, 1);
        Signs = (now, new(now.Open + (Math.Clamp(_exposure * 1.25f, 0, 1) - now.Open) * .12f, now.Ring + (loud - now.Ring) * (loud > now.Ring ? .5f : .1f), now.Dread + (near - now.Dread) * .04f));
    }

    private string _line = "";
    private int _lineAt = -9999, _lineFor, _firstRun;

    /// <summary>The line at the bottom of the picture, and how visible it is.</summary>
    internal (string Text, float Share) Line => (_line, Math.Clamp(MathF.Min((Tick - _lineAt) / 20f, (_lineAt + _lineFor - Tick) / 30f), 0, 1));

    /// <summary>Show a line. With an id it appears once in a game.</summary>
    private void Tell(string text, string? once = null, int seconds = 5)
    {
        if (once != null && !_seenHints.Add(once)) return;
        (_line, _lineAt, _lineFor) = (text, Tick, seconds * TicksPerSecond);
    }

    private bool Silent => Tick > _lineAt + _lineFor + 30;

    /// <summary>One thing at a time, at the moment it matters.</summary>
    private void Teach()
    {
        if (_phase != Phase.Play) return;
        if (_runTicks == 40) Tell("The door is shut behind you. Three locks. Find three keys.", "start", 6);
        if (Hunter.Knows && _runTicks > 600) Tell("It sees you. Get something between you and it.", "seen", 4);
        if (!Silent || _runTicks < 480) return;
        float near = Vector3.Distance(Hunter.Feet, _motor.Feet);
        if (_exposure > .45f) Tell("It feels light. Put out the lamps you pass, or stay out of their reach.", "light", 6);
        else if (_speed > 2.6f || _firstRun > 0 && Tick - _firstRun < 200) { _firstRun = Tick; Tell("It hears you run. Carpets are quiet, and a crouch makes no sound at all.", "run", 6); }
        else if (Held != null) Tell("Throw it, and the noise is somewhere else. It also keeps its hands off you, once.", "throw", 7);
        else if (Storm.Rumble > .6f) Tell("Thunder covers every sound. Now is the time to run.", "thunder", 5);
        else if (Aimed.Kind == Grip.Door && Doors[Aimed.Index].Need < 0 && !Doors[Aimed.Index].Front) Tell("A bolted door holds it back for three blows. Crouch to open one without a sound.", "bolt", 7);
        else if (Aimed.Kind == Grip.Closet) Tell("It does not search a wardrobe, unless it saw you go in.", "closet", 6);
        else if (near < 6 && !Hunter.Knows) Tell("Keep still. It listens.", "near", 4);
    }

    private static readonly string[] Opens = ["It fits the west rooms upstairs.", "It fits the east rooms upstairs.", "All three. To the front door."];

    /// <summary>What an event says to the player.</summary>
    private void Speak(string kind, string id)
    {
        switch (kind)
        {
            case "key": Tell(Found == 3 ? Opens[2] : Opens[Math.Min(Found - 1, 1)], null, 6); break;
            case "locked" when id == "front": Tell(Found == 0 ? "Three locks, and no key." : $"{(Found == 1 ? "One key" : "Two keys")}, three locks.", null, 4); break;
            case "locked": Tell($"Locked. It wants the {Keys[Math.Max(0, Doors.First(d => d.Name == id).Need)].Title}.", null, 4); break;
            case "turn": Tell("Hold still while the lock turns.", "turn", 4); break;
            case "struck": Tell("That will not stop it for long. Get away.", "struck", 4); break;
            case "wound": Tell("You tore loose. Once more, and it has you.", null, 5); break;
            case "crash": Tell("It is pinned. Run.", "crash", 4); break;
        }
    }

    /// <summary>What the hands could do now, by key.</summary>
    internal IEnumerable<(string Key, string Text)> Prompts()
    {
        if (_phase != Phase.Play) yield break;
        if (_closet >= 0) { yield return ("F", "Step out"); yield break; }
        if (_turning) yield break;
        switch (Aimed.Kind)
        {
            case Grip.Key: yield return ("F", $"Take the {Keys[Aimed.Index].Title}"); break;
            case Grip.Item: yield return ("F", $"Take the {Items[Aimed.Index].Title}"); break;
            case Grip.Lamp: yield return ("F", Lamps[Aimed.Index].Lit ? "Put it out" : "Light it"); break;
            case Grip.Closet: yield return ("F", "Hide"); break;
            case Grip.Rope: yield return ("F", "Untie the chandelier"); break;
            case Grip.Exit: yield return ("F", Found == 3 ? $"Turn lock {Math.Min(3, _lock + 1)} of 3" : "Try the door"); break;
            case Grip.Door:
                var door = Doors[Aimed.Index];
                if (door.Need >= 0) { yield return ("F", Keys[door.Need].Taken ? "Unlock" : "Try the door"); break; }
                yield return ("F", door.Goal > .5f ? "Close" : _crouched ? "Open slowly" : "Open");
                yield return ("R", door.Bolted ? "Unbolt" : "Bolt");
                break;
        }
        if (Held is { } held) yield return ("Click", $"Throw the {held.Title}");
    }
}

/// <summary>The title, the few signs during play, and the last page.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Bone = new(.93f, .88f, .78f, 1), Dim = new(.62f, .58f, .5f, 1), Ink = new(.05f, .045f, .04f, 1);
    private readonly Hud _hud = new();
    private readonly Typeface _text = new(Assets.Load(typeof(ProjectGame).Assembly).Font("text")), _whisper = new(Assets.Load(typeof(ProjectGame).Assembly).Font("whisper"));
    private readonly Dictionary<(string, float, bool), TextLayout> _words = [];
    private float _open, _ring, _time;

    private TextLayout Words(string text, float size, bool whisper = false)
    {
        if (_words.TryGetValue((text, size, whisper), out var ready)) return ready;
        if (_words.Count > 200) _words.Clear();
        return _words[(text, size, whisper)] = TextLayout.Create(text, new(whisper ? _whisper : _text, size) { Color = Vector4.One });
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
            case Phase.Title: Title(game); break;
            case Phase.Play: Play(game); break;
            case Phase.Caught or Phase.Dead: Dead(game); break;
            default: Escaped(game); break;
        }
        _hud.AppendTo(scene);
    }

    /// <summary>All letters in their sizes, so that none is cut while the game plays.</summary>
    public void Prepare(Scene scene, float aspect)
    {
        _hud.Begin(aspect);
        const string letters = "abcdefghijklmnopqrstuvwxyz ABCDEFGHIJKLMNOPQRSTUVWXYZ .,0123456789";
        foreach (float size in (float[])[7.5f, 8, 8.5f, 9]) Middle(letters, 20, size, Bone, true);
        Middle(letters, 40, 6, Bone);
        Eye(new(60, 60), true, 1);
        _hud.AppendTo(scene);
    }

    private void Title(ProjectGame game)
    {
        float t = _time, h = _hud.Height;
        Middle("Hush", h * .20f, 58, Fade(Bone, (t - .6f) / 1.6f));
        Middle("It feels light. It hears every step.", h * .56f, 9.5f, Fade(Bone, (t - 2.2f) / 1.4f), true);
        float keys = (t - 3.4f) / 1.2f;
        Row(h * .70f, keys, [("WASD", "Walk"), ("Shift", "Run"), ("C", "Crouch"), ("Q E", "Lean")]);
        Row(h * .765f, keys, [("F", "Use"), ("R", "Bolt a door"), ("Click", "Throw")]);
        Middle("Click to go inside", h * .88f, 8.5f, Fade(Bone, keys) * new Vector4(1, 1, 1, .62f + .38f * Sin(t * 2.2f)), true);
        Middle("Best with headphones, in a dark room", h * .945f, 5.4f, Fade(Dim, keys - .4f), true);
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

    private void Play(ProjectGame game)
    {
        float w = _hud.Width, h = _hud.Height;
        if (game.Closet >= 0)
        {
            // The doors of the wardrobe stand open by a hand's breadth.
            float gap = w * .13f;
            foreach (float side in (float[])[-1, 1])
            {
                float edge = w / 2 + side * gap;
                _hud.Fill(new(side < 0 ? 0 : edge, 0, w / 2 - gap, h), new(.006f, .004f, .003f, 1));
                for (int k = 0; k < 8; k++) _hud.Fill(new(side < 0 ? edge + k * 1.2f : edge - (k + 1) * 1.2f, 0, 1.2f, h), new(.006f, .004f, .003f, 1 - (k + 1) / 9f));
            }
        }
        // The eye opens with the light on the player, and a ring around it grows with the noise.
        Eye(new(w / 2, h - 13), game.Hunter.Knows, .35f + .5f * MathF.Max(_open, _ring));

        if (game.Closet < 0 && game.LockShare == 0) _hud.Panel(new(w / 2 - .7f, h / 2 - .7f, 1.4f, 1.4f), new(new(1, .97f, .9f, game.Aimed.Kind == Grip.Nothing ? .28f : .85f), Radius: .7f));
        if (game.LockShare > 0)
        {
            _hud.Ring(new(w / 2, h / 2), 9, 1.2f, new(0, 0, 0, .5f));
            _hud.Arc(new(w / 2, h / 2), 9, -PI / 2, Tau * game.LockShare, 1.2f, Bone);
            Middle($"{game.Locks} of 3", h / 2 + 13, 6.5f, Bone);
        }
        Row(h * .60f, 1, [.. game.Prompts()]);
        var (line, share) = game.Line;
        if (line != "") Middle(line, h * .80f, 8, Fade(Bone, share), true);
        // The keys that were found, by the metal they are made of.
        for (int i = 0; i < 3; i++) Key(new(w - 34 + i * 10.5f, h - 13), i, game.Keys[i].Taken);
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

    private void Key(Vector2 at, int number, bool found)
    {
        Vector3 tone = number switch { 0 => new(.62f, .6f, .57f), 1 => new(.95f, .7f, .32f), _ => new(.84f, .88f, .93f) };
        var color = new Vector4(found ? tone : new Vector3(.5f, .48f, .45f), found ? .95f : .22f);
        _hud.Ring(at + new Vector2(0, -4), 2, .75f, color);
        _hud.Line(at + new Vector2(0, -2), at + new Vector2(0, 5.5f), .85f, color);
        _hud.Line(at + new Vector2(0, 5), at + new Vector2(2.2f, 5), .85f, color);
        _hud.Line(at + new Vector2(0, 3), at + new Vector2(number == 1 ? 2.2f : 1.5f, 3), .85f, color);
        if (number == 2) _hud.Line(at + new Vector2(0, 1), at + new Vector2(2, 1), .85f, color);
    }

    private void Dead(ProjectGame game)
    {
        float t = _time;
        if (game.Phase == Phase.Caught) return;
        _hud.Fill(new(0, 0, _hud.Width, _hud.Height), new(0, 0, 0, 1));
        Middle("It found you.", _hud.Height * .36f, 22, Fade(Bone, t / .8f));
        Middle(game.Found == 0 ? "You wake on the doormat." : game.Found == 1 ? "You wake on the doormat, with one key." : $"You wake on the doormat, with {(game.Found == 2 ? "two" : "three")} keys.", _hud.Height * .54f, 9, Fade(Dim, (t - .7f) / .8f), true);
        Middle("Click to go on", _hud.Height * .82f, 7.5f, Fade(Bone, (t - 1) / .6f) * new Vector4(1, 1, 1, .6f + .4f * Sin(t * 2.4f)), true);
    }

    private void Escaped(ProjectGame game)
    {
        float t = _time + (game.Phase == Phase.Escaped ? 7 : 0), h = _hud.Height;
        if (game.Phase != Phase.Escaped) return;
        Middle("Morning", h * .16f, 34, Fade(Bone, (t - 7.6f) / 1.4f));
        int seconds = game.PlayTicks / 60;
        string caught = game.CaughtTimes switch { 0 when game.Wounds == 0 => "It never laid a hand on you.", 0 => "It had you by the sleeve, and you tore loose.", 1 => "It found you once.", 2 => "It found you twice.", var n => $"It found you {n} times." };
        Middle($"You were in the house for {(seconds < 60 ? $"{seconds} seconds" : $"{seconds / 60} minutes and {seconds % 60} seconds")}.", h * .42f, 8.5f, Fade(Bone, t - 8.8f), true);
        Middle(caught, h * .50f, 8.5f, Fade(Bone, t - 9.6f), true);
        Middle($"You put out {game.Snuffed} {(game.Snuffed == 1 ? "light" : "lights")} and threw {game.Throws} {(game.Throws == 1 ? "thing" : "things")}.", h * .58f, 8.5f, Fade(Bone, t - 10.4f), true);
    }
}
