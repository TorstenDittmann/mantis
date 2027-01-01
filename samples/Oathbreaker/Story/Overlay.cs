using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Everything written on the picture. Thin lines of metal, one family of old types and no boxes. What is not needed is
/// not there. It only draws: the <see cref="Tale"/> decides.
/// </summary>
internal sealed class Overlay
{
    private static readonly Vector3 Bone = new(.93f, .88f, .78f), Ash = new(.66f, .63f, .58f), Brass = new(.80f, .62f, .34f), Blood = new(.62f, .06f, .045f), Pale = new(.86f, .55f, .44f);

    private readonly Hud _pages = new(1280, 720), _fight;
    private Hud _hud;
    private readonly Typeface _text, _italic, _capitals;
    private readonly UiTexture _name = Letters.Bake(), _edge = Letters.Edge(), _shade = Letters.Shade(), _wing = Wing.Bake();
    private readonly Dictionary<(string, float, int, float, TextAlign, float), TextLayout> _layouts = [];
    private const int Plain = 0, Italic = 1, Capitals = 2;
    private float _t;

    public Overlay()
    {
        _hud = _pages;
        _fight = new(720, 720, glyphs: _pages.Glyphs);
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        (_text, _italic, _capitals) = (new(assets.Font("story_text")), new(assets.Font("story_italic")), new(assets.Font("story_capitals")));
    }

    private float W => _hud.Width;
    private float H => _hud.Height;

    public void Draw(Scene scene, float aspect, Tale tale, float blend, Photo photo)
    {
        // The fixed-width menu pages and film titles have their own layout.
        // Combat instructions need to remain legible on a phone.
        _hud = tale.Phase == Phase.Play && !photo.Open && !tale.Paused && tale.Cutscene == null ? _fight : _pages;
        _hud.Begin(aspect); _t = (tale.Clock - 1 + blend) / 60;
        if (photo.Open) { Flying(tale, photo.Help); _hud.AppendTo(scene); return; }
        if (tale.Phase == Phase.Title) Title(tale);
        else if (tale.Phase == Phase.Credits) Credits(tale);
        else if (tale.Phase == Phase.Over) Over(tale);
        else
        {
            float gone = tale.Phase == Phase.Dead ? Rise(0, 60, tale.Age) : 0;
            if (tale.Cutscene is { } scene_) Film(tale, scene_, tale.Player.At(blend));
            else
            {
                // Nothing of it shows through the pause.
                if (!tale.Paused) { Mark(scene, tale, blend); Bars(tale, 1 - gone); Foe(tale, 1 - gone); Place(tale); Prompts(tale); Written(tale); }
                // The way in from black, after a return and at the start of a stage.
                Fill(new(.004f, .005f, .008f), 1 - Rise(0, 50, tale.Age));
            }
            if (gone > 0) Dead(tale, gone);
            Speech(tale);
            if (tale.Paused) Pause(tale);
        }
        _hud.AppendTo(scene);
    }

    private static float Rise(float from, float to, float x) => Turn.Smooth(from, to, x);
    // In, hold and out, by the ticks since it began.
    private static float Swell(float age, float hold, float rise = 40, float fall = 60) => age < 0 ? 0 : Rise(0, rise, age) * (1 - Rise(hold, hold + fall, age));

    // ---------------------------------------------------------------- pieces

    private TextLayout Lay(string text, float size, int face, float spacing = 0, TextAlign align = TextAlign.Left, float width = 0)
    {
        if (_layouts.Count > 400) _layouts.Clear();
        var key = (text, size, face, spacing, align, width);
        if (_layouts.TryGetValue(key, out var done)) return done;
        var style = new TextStyle(face == Italic ? _italic : face == Capitals ? _capitals : _text, size) { LetterSpacing = spacing * size, LineHeight = 1.22f, Align = align };
        return _layouts[key] = width > 0 ? TextLayout.Create(text, style, width) : TextLayout.Create(text, style);
    }

    /// <summary>Words with a soft shadow. Anchor 0 is left, .5 the middle and 1 right. Returns their width.</summary>
    private float Say(float x, float y, string text, float size, Vector3 color, float alpha, float anchor = 0, int face = Plain, float spacing = 0, float width = 0)
    {
        if (alpha <= .004f) return 0;
        var layout = Lay(text, size, face, spacing, anchor == .5f ? TextAlign.Center : anchor == 1 ? TextAlign.Right : TextAlign.Left, width);
        // The last letter's spacing would push a centred line to the left.
        float wide = layout.Width - spacing * size, left = width > 0 ? x - width * anchor : x - wide * anchor, d = Max(1, size * .045f);
        foreach (var (dx, dy, dark) in (ReadOnlySpan<(float, float, float)>)[(0, d, .55f), (d, d * 1.6f, .30f), (-d, d * 1.6f, .30f), (0, d * 2.4f, .22f)]) _hud.Text(layout, left + dx, y + dy, new(0, .004f, .012f, dark * alpha));
        _hud.Text(layout, left, y, new(color, alpha)); return wide;
    }

    private void Fill(Vector3 color, float alpha) { if (alpha > .002f) _hud.Fill(new(0, 0, W, H), new(color, Min(1, alpha))); }
    private void Edge(Vector3 color, float alpha) { if (alpha > .004f) _hud.Image(new(0, 0, W, H), _edge, tint: new(color, Min(1, alpha))); }
    private void Shade(float x, float y, float wide, float tall, float alpha) { if (alpha > .004f) _hud.Image(new(x - wide / 2, y - tall / 2, wide, tall), _shade, tint: new(1, 1, 1, .62f * alpha)); }

    /// <summary>A hair of metal that runs out to a point at both ends, with a small lozenge in the middle if asked.</summary>
    private void Hair(float x, float y, float half, Vector3 color, float alpha, bool lozenge = false, float thick = 1.1f)
    {
        if (alpha <= .004f) return; var c = new Vector4(color, alpha); float in_ = lozenge ? 9 : 0;
        _hud.Polygon([new(x - half, y), new(x - in_, y - thick / 2), new(x - in_, y + thick / 2)], c); _hud.Polygon([new(x + half, y), new(x + in_, y + thick / 2), new(x + in_, y - thick / 2)], c);
        if (lozenge) Lozenge(x, y, 4, c);
    }
    private void Lozenge(float x, float y, float r, Vector4 color) => _hud.Polygon([new(x - r, y), new(x, y - r), new(x + r, y), new(x, y + r)], color);

    /// <summary>A gauge in the shape of a blade: straight along the back, and its point is where it ends when full.</summary>
    private void Blade(float x, float y, float wide, float tall, float part, Vector4 color, float point = 14)
    {
        part = Math.Clamp(part, 0, 1); if (part <= 0 || color.W <= .004f) return;
        float end = wide * part, shoulder = wide - point;
        if (end <= shoulder) _hud.Polygon([new(x, y), new(x + end, y), new(x + end, y + tall), new(x, y + tall)], color);
        else { float cut = tall * (1 - (end - shoulder) / point); if (cut < .02f) _hud.Polygon([new(x, y), new(x + wide, y), new(x + shoulder, y + tall), new(x, y + tall)], color); else _hud.Polygon([new(x, y), new(x + end, y), new(x + end, y + cut), new(x + shoulder, y + tall), new(x, y + tall)], color); }
    }

    /// <summary>The picture of a key, a mouse button or a pad button, centred on a line. Returns its width.</summary>
    private float Key(float x, float y, string key, float alpha)
    {
        if (alpha <= .004f) return 0; var line = new Vector4(Bone, .85f * alpha); var faint = new Vector4(Bone, .45f * alpha); var back = new Vector4(.01f, .012f, .018f, .55f * alpha);
        if (key.StartsWith("mouse"))
        {
            _hud.Panel(new(x, y - 13, 18, 26), new(back, faint, 1.3f, 8.5f)); _hud.Line(new(x + 9, y - 12), new(x + 9, y - 2), 1, faint); _hud.Line(new(x + 1, y - 2), new(x + 17, y - 2), 1, faint);
            bool left = key.StartsWith("mouse-left"), right = key.StartsWith("mouse-right");
            if (left || right) { _hud.PushClip(new(left ? x : x + 9.6f, y - 13, 8.4f, 10.4f)); _hud.Panel(new(x, y - 13, 18, 26), new(line, Radius: 8.5f)); _hud.PopClip(); }
            else { Lozenge(x - 6, y, 2.4f, line); Lozenge(x + 24, y, 2.4f, line); }
            if (!key.EndsWith("hold")) return 18; return 24 + Say(x + 24, y - 11, "hold", 17, Ash, alpha, face: Italic);
        }
        if (key is "A" or "B" or "X" or "Y" or "LS" or "RS" or "L3" or "R3")
        {
            _hud.Panel(new(x, y - 12, 24, 24), new(back, line, 1.3f, 12)); if (key is "LS" or "RS" or "L3" or "R3") _hud.Panel(new(x + 5, y - 7, 14, 14), new(key[1] == '3' ? faint : new(0, 0, 0, 0), faint, 1, 7));
            Say(x + 12, y - 11, key[..1], 17, Bone, alpha, .5f); return 24;
        }
        float at = x; foreach (string part in key.Split(' '))
        {
            float wide = Max(24, Lay(part, 16, Plain).Width + 14); _hud.Panel(new(at, y - 12, wide, 24), new(back, faint, 1.2f, 4)); Say(at + wide / 2, y - 10.5f, part, 16, Bone, alpha, .5f); at += wide + 4;
        }
        return at - x - 4;
    }

    private float KeyWide(string key) => key.StartsWith("mouse") ? key.EndsWith("hold") ? 52 : 18 : key is "A" or "B" or "X" or "Y" or "LS" or "RS" or "L3" or "R3" ? 24 : key.Split(' ').Sum(p => Max(24, Lay(p, 16, Plain).Width + 14) + 4) - 4;

    /// <summary>A button and what it does, centred.</summary>
    private void Prompt(float x, float y, string key, string text, float alpha, float size = 22)
    {
        if (alpha <= .004f) return; float wide = KeyWide(key), all = wide + 12 + Lay(text, size, Plain).Width, left = x - all / 2;
        Shade(x, y, all * 1.9f, 74, .5f * alpha); Key(left, y, key, alpha); Say(left + wide + 12, y - size * .62f, text, size, Bone, alpha);
    }

    // ---------------------------------------------------------------- in play

    private static float LowLife(Tale tale) => (1 - Rise(.12f, .36f, tale.Gauges.Health)) * (.72f + .28f * Sin(tale.Clock * .09f));

    private void Bars(Tale tale, float alpha)
    {
        var g = tale.Gauges; alpha *= g.Shown; if (alpha <= .004f) return;
        var v = Vitals.Of(tale.World.Hero); float x = 58, y = H - 76, wide = 292; var ground = new Vector4(.012f, .014f, .02f, .62f * alpha);
        Blade(x, y, wide, 7, 1, ground, 20); Blade(x, y, wide, 7, g.HealthLost, new(Pale, .75f * alpha), 20); Blade(x, y, wide, 7, g.Health, new(Vector3.Lerp(new(.74f, .10f, .07f), new(1, .38f, .24f), LowLife(tale) * .6f), alpha), 20);
        _hud.Line(new(x, y - .5f), new(x + wide, y - .5f), 1, new(Bone, .75f * alpha));
        Blade(x, y + 13, wide * .74f, 3.4f, 1, ground, 10); Blade(x, y + 13, wide * .74f, 3.4f, g.Stamina, new(g.Stamina < .16f ? Ash * .7f : Bone * .9f, .9f * alpha), 10);
        // How close his own guard is to breaking, only when it is in danger.
        if (g.Stance > .03f) { float s = Rise(.03f, .2f, g.Stance) * alpha; Blade(x, y + 21, wide * .5f * g.Stance, 2, 1, new(Brass, s), 4); }
        for (int i = 0; i < v.FlasksMost; i++) Flask(x + 6 + i * 21, y - 22, i < v.Flasks, alpha);
    }

    // A small lozenge of brass on the chest of the foe that the view is locked on.
    private void Mark(Scene scene, Tale tale, float blend)
    {
        if (tale.Marked is not { Alive: true } foe || tale.Paused) return;
        var clip = Vector4.Transform(new Vector4(Vector3.Lerp(foe.JointBefore(Rig.Chest).Position, foe.Joint(Rig.Chest).Position, blend), 1), scene.ViewProjection); if (clip.W < .1f) return;
        float x = (clip.X / clip.W * .5f + .5f) * W, y = (.5f - clip.Y / clip.W * .5f) * H;
        // The two halves settle on the new target. They part again when his guard breaks
        // and close as the opening for a riposte runs out.
        float caught = 1 - Rise(0, 16, tale.Clock - tale.MarkedSince - 1 + blend);
        float open = foe.Open ? 1 - Rise(0, foe.Kind.BrokenFor, foe.Since - 1 + blend) : 0;
        float spread = Max(caught, open), size = 4.6f + 1.8f * spread;
        var metal = Vector3.Lerp(Brass, Vector3.One, .45f + .5f * spread);
        Lozenge(x, y, size + 2, new(0, 0, 0, .7f)); Lozenge(x, y, size, new(metal, .95f));
        if (spread < .01f) return;
        float opacity = Rise(0, .3f, spread);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            float tip = x + side * (8 + 12 * spread), end = tip + side * 5;
            _hud.Polyline([new(end, y - 6), new(tip, y), new(end, y + 6)], 4, new(0, 0, 0, .7f * opacity));
            _hud.Polyline([new(end, y - 6), new(tip, y), new(end, y + 6)], 2, new(metal, opacity));
        }
    }

    private void Flask(float x, float y, bool full, float alpha)
    {
        ReadOnlySpan<Vector2> shape = [new(x - 2, y - 9), new(x + 2, y - 9), new(x + 2, y - 4), new(x + 6, y + 2), new(x + 5, y + 7), new(x - 5, y + 7), new(x - 6, y + 2), new(x - 2, y - 4)];
        _hud.Polygon(shape, full ? new(.60f, .10f, .07f, .95f * alpha) : new(.02f, .02f, .03f, .5f * alpha)); _hud.Polyline(shape, 1.1f, new(full ? Bone : Ash, (full ? .85f : .4f) * alpha), closed: true);
        if (full) _hud.Line(new(x - 2.6f, y + 1), new(x - 2.6f, y + 4), 1.3f, new(1, .72f, .6f, .7f * alpha), LineCap.Round);
    }

    private void Foe(Tale tale, float alpha)
    {
        var g = tale.Gauges; alpha *= g.FoeShown; if (alpha <= .004f || g.Foe == null || !Script.Names.TryGetValue(g.Foe.Id, out var name)) return;
        bool lord = g.Foe.Id == "radu"; float half = lord ? 330 : 210, y = 74, x = W / 2; Shade(x, y - 12, half * 2.8f, 120, .45f * alpha);
        Say(x, y - 43, name.Name, 25, Bone, alpha, .5f, Capitals, .10f); Say(x, y + 13, name.Office, 17, Ash, .9f * alpha, .5f, Italic);
        void Both(float part, Vector4 color, float tall, float top) { part = Math.Clamp(part, 0, 1) * half; if (part < .5f) return; float tip = Min(16, part); _hud.Polygon([new(x - part, top), new(x + part, top), new(x + part - tip * (part > half - 1 ? 1 : 0), top + tall), new(x - part + tip * (part > half - 1 ? 1 : 0), top + tall)], color); }
        Both(1, new(.012f, .014f, .02f, .62f * alpha), 5, y); Both(g.FoeLost, new(Pale, .75f * alpha), 5, y); Both(g.FoeHealth, new(.70f, .085f, .06f, alpha), 5, y);
        Hair(x, y - .5f, half + 26, Bone, .7f * alpha); Lozenge(x, y - .5f, 4, new(Bone, alpha));
        if (g.FoeStance > .02f) { float w = half * .62f * g.FoeStance, glow = g.FoeStance > .97f ? .7f + .3f * Sin(_t * 18) : .9f; _hud.Fill(new(x - w, y + 8, 2 * w, 2), new(Vector3.Lerp(Brass, new(1, .86f, .5f), Rise(.7f, 1, g.FoeStance)), glow * alpha)); }
    }

    private void Place(Tale tale)
    {
        if (tale.Stage == "" || !Script.Stages.TryGetValue(tale.Stage, out var stage) || tale.Phase != Phase.Play || tale.Paused) return;
        // Never over the word that he has rested.
        float age = tale.Clock - Math.Max(tale.StageSince, tale.RestedAt + 150) - 30, alpha = Swell(age, 230, 50, 70) * (1 - Max(tale.Gauges.FoeShown, tale.Gauges.Threat)); if (alpha <= .004f) return;
        float y = H * .16f, open = Rise(0, 90, age); Shade(W / 2, y + 26, 900, 190, .5f * alpha);
        Say(W / 2, y - 16, stage.Name, 42, Bone, alpha, .5f, Capitals, .13f); Hair(W / 2, y + 45, 40 + 210 * open, Brass, .9f * alpha, true); Say(W / 2, y + 55, tale.Task, 21, Ash, alpha * Rise(40, 90, age), .5f, Italic);
    }

    private void Prompts(Tale tale)
    {
        if (tale.Choosing)
        {
            float a = .78f + .22f * Sin(_t * 2.2f), y = H * .74f; Shade(W / 2, y + 6, 900, 130, .5f);
            Prompt(W / 2 - 170, y, tale.Pad ? "RB" : "mouse-left", "Relieve him", tale.Beside ? a : .35f, 25); Prompt(W / 2 + 180, y, tale.Pad ? "Y" : "F", "Leave him to the morning", a, 25);
            return;
        }
        if (tale.Offer is { } offer) Prompt(W / 2, H * .72f, tale.Pad ? "Y" : "F", offer, 1);
        if (tale.Lesson is { } lesson)
        {
            float alpha = Rise(0, 24, tale.Clock - tale.LessonSince), wide = KeyWide(tale.Pad ? lesson.PadKeys : lesson.Keys), x = W / 2 + 178, y = H * .62f; float text = Lay(lesson.Text, 23, Plain).Width;
            // Beside the knight where there is room, below the duel on a narrow screen.
            if (x + wide + text + 40 > W) { x = (W - wide - text - 14) / 2; y = H * .70f; }
            Shade(x + (text + wide) / 2, y, (text + wide) * 2, 90, .45f * alpha); Key(x, y, tale.Pad ? lesson.PadKeys : lesson.Keys, alpha); Say(x + wide + 14, y - 15, lesson.Text, 23, Bone, alpha);
            Hair(x + (text + wide) / 2, y + 23, (text + wide) * .6f, Brass, .8f * alpha);
        }
        float kept = Swell(tale.Clock - tale.KeptAt - 30, 130, 30, 60); if (kept > 0) { float x = W - 64 - Say(W - 64, H - 58, "The way is kept", 17, Ash, kept, 1, Italic); Lozenge(x - 14, H - 47, 3.4f + .8f * Sin(_t * 5), new(Brass, kept)); }
        float rested = Swell(tale.Clock - tale.RestedAt, 110, 20, 60); if (rested > 0) { Shade(W / 2, H * .3f, 620, 110, .45f * rested); Say(W / 2, H * .3f - 20, "Rested", 34, Brass, rested, .5f, Capitals, .12f); Hair(W / 2, H * .3f + 27, 130, Brass, rested, true); }
    }

    private void Written(Tale tale)
    {
        if (tale.Reading is not { } page) return;
        float alpha = Rise(0, 26, tale.Clock - tale.ReadingSince), y = H * .36f; Fill(new(.004f, .006f, .01f), .52f * alpha); Shade(W / 2, y + 50, 1200, 420, .6f * alpha);
        Say(W / 2, y - 42, page.Where, 22, Brass, alpha, .5f, Capitals, .08f); Hair(W / 2, y, 170, Brass, .85f * alpha, true); Say(W / 2, y + 18, page.Text, 31, Bone, alpha, .5f, Italic, 0, Min(900, W - 90));
        Prompt(W / 2, H * .8f, tale.Pad ? "Y" : "F", "Go on", .8f * alpha, 19);
    }

    private void Speech(Tale tale)
    {
        if (tale.Line is not { Shown: false } line || !tale.World.Settings.Subtitles || tale.Paused) return;
        float age = tale.Clock - tale.LineSince, alpha = Rise(0, 9, age) * (1 - Rise(line.Length - 14, line.Length, age)); if (alpha <= .004f) return;
        // In play between the gauges on the left and the edge, below the knight's feet. In a cutscene on the black bar, so that no word lies on a face.
        float most = tale.Cutscene != null ? 820 : 600; var words = Lay(line.Text, 25, Plain, 0, TextAlign.Center, most);
        // Two lines of the same length read better than one line and a leftover word.
        if (words.Height > 40) for (float less = most - 20; less > 200 && Lay(line.Text, 25, Plain, 0, TextAlign.Center, less) is var next && next.Height <= words.Height + 1; less -= 20) (words, most) = (next, less);
        float y = H - (tale.Cutscene != null ? 22 : W < 1200 ? 135 : 58) - words.Height;
        Shade(W / 2, y + words.Height / 2 - 6, words.Width * 1.5f + 160, words.Height + 90, .5f * alpha); Say(W / 2, y - 25, line.Who, 17, Brass, .95f * alpha, .5f, Capitals, .08f); Say(W / 2, y, line.Text, 25, Bone, alpha, .5f, width: most);
    }

    // ---------------------------------------------------------------- cutscenes

    private void Film(Tale tale, Cutscene scene, double tick)
    {
        float t = (float)tick; Fill(Vector3.Zero, scene.Black.At(tick));
        if (scene.Bars)
        {
            // The bars leave together with the last shot.
            float bar = (H - Min(H, W / 2.39f)) / 2 * Rise(0, 26, t) * (1 - Rise(scene.Timeline.Length - 26, scene.Timeline.Length - 1, t)); if (scene.Black.At(0) > .9f) bar = (H - Min(H, W / 2.39f)) / 2 * (1 - Rise(scene.Timeline.Length - 60, scene.Timeline.Length - 1, t));
            if (bar > .3f) { _hud.Fill(new(0, 0, W, bar), new(0, 0, 0, 1)); _hud.Fill(new(0, H - bar, W, bar + 1), new(0, 0, 0, 1)); }
        }
        foreach (var card in scene.Cards.At(tick))
        {
            var (large, small, low) = card.Item; float a = card.Weight;
            // What the knight thinks stands on the black bar, like the words that are said.
            if (low) { var words = Lay(large, 27, Italic, 0, TextAlign.Center, 900); float y = H - 15 - words.Height; Shade(W / 2, y + words.Height / 2, words.Width * 1.5f, words.Height + 60, .5f * a); Say(W / 2, y, large, 27, Bone, a, .5f, Italic, 0, 900); }
            else { float y = H * .43f, open = card.Seconds * 60; Shade(W / 2, y + 20, 1300, 260, .5f * a); Say(W / 2, y - 26, large, 47, Bone, a, .5f, Capitals, .10f); Hair(W / 2, y + 42, 60 + 240 * Rise(0, 120, open), Brass, a, true); if (small != null) Say(W / 2, y + 56, small, 24, Ash, a * Rise(40, 100, open), .5f, Italic); }
        }
        float hint = Swell(tale.Clock - tale.SkipShown, 100, 10, 40); if (tale.Skipping > 0) hint = 1; if (hint <= .004f) return;
        float kx = W - 128, ky = H - 46; Key(kx, ky, tale.Pad ? "A" : "Space", hint); Say(kx - 12, ky - 12, "Hold to skip", 18, Ash, hint, 1, Italic);
        if (tale.Skipping > 0) _hud.Line(new(kx, ky + 17), new(kx + KeyWide(tale.Pad ? "A" : "Space") * tale.Skipping, ky + 17), 2, new(Brass, hint));
    }

    private void Dead(Tale tale, float gone)
    {
        Fill(new(.006f, .003f, .004f), .30f * gone + .70f * Rise(60, 150, tale.Age)); float a = Rise(24, 80, tale.Age), y = H * .43f;
        Say(W / 2, y - 26, Script.Died, 52, Vector3.Lerp(Blood * 1.35f, Bone, .12f), a, .5f, Capitals, .10f + .0003f * tale.Age); Hair(W / 2, y + 46, 60 + 1.1f * tale.Age, Blood * 1.3f, a, true);
        Prompt(W / 2, H * .74f, tale.Pad ? "A" : "Space", "Get up", Rise(75, 110, tale.Age) * .9f, 20);
    }

    // ---------------------------------------------------------------- menus

    private void Lines(Tale tale, float alpha)
    {
        const float value = Page.Value, notch = Page.Notch; var (left, y, step, size) = tale.Page!.Place(tale.Phase == Phase.Title, H);
        for (int i = 0; i < tale.Rows.Length; i++, y += step)
        {
            var row = tale.Rows[i]; bool on = i == tale.Focus; float a = alpha * (row.Enabled ? on ? 1 : .78f : .3f); var color = on ? Bone : Ash;
            float wide = Say(left, y, row.Text, size, color, a, spacing: .02f);
            if (on) { float beat = .75f + .25f * Sin(_t * 3); Lozenge(left - 20, y + size * .62f, 4.2f, new(Brass, a * beat)); _hud.Polygon([new(left - 8, y + step - 7), new(left + wide * .3f, y + step - 7.7f), new(left + (row.Value != null ? value + 90 : wide + 30), y + step - 7), new(left + wide * .3f, y + step - 6.3f)], new(Brass, a * .9f)); }
            if (row.Value == null) continue;
            if (int.TryParse(row.Value, out int n)) for (int k = 0; k < Settings.Steps; k++) Lozenge(left + value - 72 + k * notch, y + size * .62f, k < n ? 4.4f : 2, new(k < n ? on ? Brass : Ash : Ash, a * (k < n ? 1 : .6f)));
            else Say(left + value, y, row.Value, size * .9f, on ? Brass : Ash, a, .5f, Italic);
        }
    }

    private void Pointer(Tale tale, float alpha)
    {
        if (!tale.Points || tale.Page is not { } page || alpha <= 0) return;
        bool title = tale.Phase == Phase.Title; var at = tale.Pointer + new Vector2(0, page.Place(title, H).Y - page.Place(title, 720).Y); const float size = 58;
        _hud.Image(new(at.X - Wing.Tip.X * size, at.Y - Wing.Tip.Y * size, size, size), _wing, tint: new(1, 1, 1, alpha));
    }

    private void Buttons(Tale tale, float x, float y, float alpha)
    {
        Say(x + 180, y - 34, "Keys and mouse", 18, Brass, alpha, face: Capitals, spacing: .06f); Say(x + 400, y - 34, "Pad", 18, Brass, alpha, face: Capitals, spacing: .06f);
        foreach (var (does, keys, pad) in Page.Buttons) { Say(x - 40, y - 12, does, 21, Ash, alpha); Key(x + 180, y, keys, alpha); Key(x + 400, y, pad, alpha); y += 33; }
    }

    private void Title(Tale tale)
    {
        float up = Rise(20, 150, tale.Age), menu = Rise(110, 190, tale.Age); bool first = tale.Page == Page.Title || tale.Page == Page.End;
        Fill(new(.003f, .004f, .007f), 1 - Rise(4, 90, tale.Age)); Edge(new(.0f, .002f, .006f), .85f);
        if (!first) Fill(new(.004f, .006f, .010f), .55f);
        float wide = Min(W * .60f, 860), tall = wide * Letters.Tall / Letters.Wide, x = 74, y = H * .30f;
        if (first)
        {
            _hud.Image(new(x - 26, y - tall / 2, wide, tall), _name, tint: new(1, 1, 1, up)); Hair(x + wide * .47f, y + tall * .40f, wide * .5f * Rise(40, 200, tale.Age), Brass, .9f * up);
            Say(x + 6, y + tall * .40f + 12, tale.Page == Page.End ? "Every oath ends somewhere." : "They swore to keep faith until death. Their lord took death away.", 22, Ash, up, face: Italic);
            float rows = tale.Rows.Length * 40; Shade(x + 110, H * .60f + rows / 2, 720, rows + 190, 1.1f * menu); Lines(tale, menu);
            // How the night went, one line after the other.
            if (tale.Page == Page.End) Shade(x + 690, H * .60f + 66, 1250, 300, 1.2f * Rise(200, 300, tale.Age));
            if (tale.Page == Page.End) for (int i = 0; i < tale.Told.Length; i++) { float a = Rise(230 + i * 70, 320 + i * 70, tale.Age); Lozenge(x + 372, H * .60f + 15 + i * 34, 3.4f, new(Brass, a * .8f)); Say(x + 392, H * .60f + 2 + i * 34, tale.Told[i], 22, Bone, .9f * a, face: Italic); }
        }
        else { Say(x, H * .13f, tale.Page!.Name, 44, Bone, 1, face: Capitals, spacing: .1f); Hair(x + 150, H * .13f + 62, 230, Brass, .9f); if (tale.Page == Page.Controls) { Buttons(tale, x + 46, H * .13f + 122, 1); Lines(tale, 1); } else Lines(tale, 1); }
        if (tale.Age < 900 || !first) Help(tale, menu * .8f);
        Pointer(tale, menu);
    }
    private void Help(Tale tale, float alpha)
    {
        float x = W - 64, y = H - 44; string choose = tale.Pad ? "A" : "Space", back = tale.Pad ? "B" : "Esc"; x -= Lay("Back", 17, Italic).Width; Say(x, y - 11, "Back", 17, Ash, alpha, face: Italic); x -= 10 + KeyWide(back); Key(x, y, back, alpha);
        x -= 26 + Lay("Choose", 17, Italic).Width; Say(x, y - 11, "Choose", 17, Ash, alpha, face: Italic); x -= 10 + KeyWide(choose); Key(x, y, choose, alpha);
    }

    // One line at the foot of the picture, or two on a narrow screen. Everything else makes room for it.
    private void Flying(Tale tale, float alpha)
    {
        if (alpha <= .004f) return; const float Size = 19, Between = 26;
        string Of(int i) => tale.Pad ? Page.Flying[i].PadKeys : Page.Flying[i].Keys; float Wide(int i) => KeyWide(Of(i)) + 9 + Lay(Page.Flying[i].Does, Size, Plain).Width;
        float Line(int from, int to) { float all = -Between; for (int i = from; i < to; i++) all += Wide(i) + Between; return all; }
        void Row(int from, int to, float y)
        {
            float all = Line(from, to), x = W / 2 - all / 2; Shade(W / 2, y, all * 1.5f, 96, .6f * alpha);
            for (int i = from; i < to; i++) { Key(x, y, Of(i), alpha); Say(x + KeyWide(Of(i)) + 9, y - Size * .62f, Page.Flying[i].Does, Size, Bone, alpha); x += Wide(i) + Between; }
        }
        int count = Page.Flying.Length, half = count - count / 2; if (Line(0, count) < W - 40) Row(0, count, H - 46); else { Row(0, half, H - 82); Row(half, count, H - 46); }
    }

    private void Pause(Tale tale)
    {
        Fill(new(.004f, .006f, .011f), .74f); Edge(Vector3.Zero, .8f); float x = 120; var page = tale.Page ?? Page.Pause; bool main = page == Page.Pause;
        Say(x, H * .13f, main ? Script.Stages.GetValueOrDefault(tale.Stage).Name ?? "The tale waits" : page.Name, 44, Bone, 1, face: Capitals, spacing: .1f); Hair(x + 150, H * .13f + 62, 230, Brass, .9f);
        if (main && tale.Task != "") Say(x, H * .13f + 74, tale.Task, 22, Ash, 1, face: Italic);
        if (page == Page.Controls) { Buttons(tale, x + 46, H * .13f + 122, 1); Lines(tale, 1); } else Lines(tale, 1);
        Help(tale, .8f);
        Pointer(tale, 1);
    }

    // ---------------------------------------------------------------- the end

    private void Credits(Tale tale)
    {
        Fill(new(.003f, .003f, .005f), 1); const float each = 250; int n = (int)((tale.Age - 40) / each); float age = tale.Age - 40 - n * each; if (tale.Age < 40 || n >= Script.Credits.Length) return;
        float a = Swell(age, 170, 46, 60), y = H * .44f; var (role, names) = Script.Credits[n];
        if (n == 0) { float wide = 760, tall = wide * Letters.Tall / Letters.Wide; _hud.Image(new(W / 2 - wide / 2, y - tall * .7f, wide, tall), _name, tint: new(1, 1, 1, a)); Say(W / 2, y + 56, names, 24, Ash, a, .5f, Italic); return; }
        Say(W / 2, y - 34, role, 22, Brass, a, .5f, Capitals, .10f); Hair(W / 2, y + 4, 60 + 90 * Rise(0, 120, age), Brass, a * .8f, true); Say(W / 2, y + 18, names, 33, Bone, a, .5f);
    }

    private void Over(Tale tale)
    {
        Fill(new(.003f, .003f, .005f), Rise(0, 60, tale.Age)); float a = Rise(40, 100, tale.Age); Say(W / 2, H * .46f - 20, "The watch is over", 36, Bone, a, .5f, Capitals, .12f); Hair(W / 2, H * .46f + 32, 160, Brass, a, true);
    }
}
