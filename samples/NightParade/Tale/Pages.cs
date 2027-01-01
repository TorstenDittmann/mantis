using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Tale;

/// <summary>What the brush has put on the scroll. It lies exactly on the paper of <see cref="Scroll"/> and rolls on with it.</summary>
internal sealed class Pages(ProjectGame game, Ink ink)
{
    private static readonly Vector4 Pale = new(.30f, .25f, .20f, 1), Red = new(.60f, .10f, .055f, 1);
    /// <summary>Half of the paper that can be written on, in units of the picture. Everything is placed from its middle.</summary>
    private float _wide, _high, _time, _strong;
    private Hud Hud => ink.Hud;

    public void Draw(Scroll scroll, float time)
    {
        float unit = ink.High / 2 / (Scroll.Away * MathF.Tan(.61f)), mx = ink.Wide / 2 + scroll.Middle.X * unit, my = ink.High / 2 - scroll.Middle.Y * unit, open = scroll.Half * unit - 3;
        (_wide, _high, _time) = (scroll.Full * unit - 24, Scroll.High / 2 * unit - 13, time);
        _strong = Math.Clamp((scroll.Open - .5f) * 6, 0, 1); if (_strong <= 0 || open < 4) return;
        Hud.PushClip(new(mx - open, my - _high - 13, open * 2, _high * 2 + 26));
        if (Air.Dark(game)) { float beat = 1 + .06f * MathF.Sin(time * 11) + .04f * MathF.Sin(time * 23); Hud.Image(new(mx - 235, my - 105, 300, 280), Strokes.Soft, tint: new(1, .80f, .42f, .42f * beat * _strong)); }
        for (int leaf = 0; leaf < 5; leaf++)
        {
            float x = mx + (leaf - scroll.Along) * scroll.Full * 2 * unit; if (MathF.Abs(x - mx) > _wide * 2 + 40) continue;
            // The fibres belong to the paper and roll on with it. At night the flame stands low behind the left half and shines through.
            float half = scroll.Full * unit; Hud.Image(new(x - half, my - _high - 13, half * 2, _high * 2 + 26), Strokes.Fibres, tint: new(1, 1, 1, .55f * _strong));
            if (leaf == Leaves.Names) Names(x, my); else if (leaf == Leaves.Map) Map(x, my); else if (leaf == Leaves.Work) Works(x, my); else if (leaf == Leaves.Parade) Parade(x, my); else Lessons(x, my);
        }
        Hud.PopClip();
    }
    private Vector4 In(Vector4 color, float strong = 1) => color with { W = color.W * strong * _strong };

    // ---------------------------------------------------------------- what one has found, and its name

    private void Names(float mx, float my)
    {
        if (Leaves.Riddle(game) is not { } riddle) return;
        float left = mx - _wide, top = my - _high, y = top + 4, split = _wide * .72f;
        for (int i = 0; i < riddle.Found.Length; i++)
        {
            // Small drawings, two or three beside each other, none quite straight above the last, with a few words under each.
            var (picture, words) = riddle.Found[i]; int across = riddle.Found.Length > 4 ? 3 : 2; float row = riddle.Found.Length > 6 ? _high * 2 / 3 : _high - 1, cell = (split - 14) / across, cx = left + cell * (i % across + .5f) + (i % 3 - 1) * 3, cy = top + 2 + i / across * row + (i % across) * 5, most = row - 20, foot = cy + most;
            if (Painted.Has(picture)) { var image = Painted.Of("find_" + picture); float size = Math.Min(most / image.Height, (cell - 6) / image.Width), w = image.Width * size, h = image.Height * size; foot = cy + (most + h) / 2; Hud.Image(new(cx - w / 2, cy + (most - h) / 2, w, h), image, tint: new(1, 1, 1, .92f * _strong)); }
            else ink.Stroke(cx - 14, cy + most / 2, 28, 3, 1, In(Red));
            var said = Ink.Lay(words, 7.6f); ink.Write(words, cx - said.Width / 2, foot + 3, 7.6f, In(Ink.Black, .85f));
        }
        if (riddle.Found.Length == 0) ink.Write("Nothing yet.", left, y, 8.6f, In(Pale));
        float from = left + split + 12, wide = _wide * 2 - split - 12, each = wide / riddle.Names.Length;
        Hud.Fill(new(from - 12, top + 4, .6f, _high * 2 - 8), In(Pale, .4f));
        for (int i = 0; i < riddle.Names.Length; i++)
        {
            var n = riddle.Names[i]; string signs = Written.Beast(n.Name); bool here = i == game.Focus; float x = from + each * (i + .5f), size = riddle.Names.Length > 4 ? 30 : 36, under = top + (riddle.Names.Length > 4 ? 72 : 113);
            if (i == riddle.Written) Hud.Image(new(x - size * 1.0f, top - 9, size * 2.0f, signs.Length * size + 26), Strokes.Ring, tint: In(Ink.Vermilion, .92f));
            ink.Column(signs, x, top + 1, size, In(Ink.Black, here ? 1 : .34f), 1, false);
            var said = Ink.Lay(n.Name, 9); ink.Write(n.Name, x - said.Width / 2, under, 9, In(here ? Red : Pale, here ? 1 : .7f));
            if (here) ink.Stroke(x - 13, under + 12.5f, 26, 2.8f, 1, In(Ink.Vermilion));
        }
        var focus = riddle.Names[Math.Clamp(game.Focus, 0, riddle.Names.Length - 1)]; y = top + (riddle.Names.Length > 4 ? 99 : 141);
        y += ink.Write(focus.Called == "" ? focus.Name : char.ToUpperInvariant(focus.Called[0]) + focus.Called[1..], from, y, 10.5f, In(Red), wide) + 3;
        ink.Write(focus.Book, from, y, 9, In(Ink.Black), wide, lines: 1.34f);
    }

    // ---------------------------------------------------------------- the map

    private void Map(float mx, float my)
    {
        var seen = Leaves.Known(game); int been = seen.Length - Heard.Of(game).Except(Leaves.Seen(game)).Count(); float side = _high * 2 + 8, x = mx - _wide - 6, y = my - side / 2;
        // At first the paper shows the valley, later the whole island: always as much as one has walked.
        var on = seen.Select((p, i) => Chart.On(i < been ? p.At : Heard.About(p))).ToArray(); Vector2 low = new(1), high = default; foreach (var p in on) (low, high) = (Vector2.Min(low, p), Vector2.Max(high, p));
        float span = on.Length == 0 ? 1 : Math.Clamp(MathF.Max(high.X - low.X, high.Y - low.Y) + .20f, .36f, 1); var corner = on.Length == 0 ? default : Vector2.Clamp((low + high) / 2 - new Vector2(span / 2), Vector2.Zero, new(1 - span));
        // The picture goes on to the right under the words as far as it is painted. There is nearly always sea, or nothing yet.
        var map = Painted.Map(on[..been]); float over = MathF.Min(1 - corner.X, span * (_wide * 2 + 12) / side); Hud.Image(new(x, y, over / span * side, side), map, new(corner.X * map.Width, corner.Y * map.Height, over * map.Width, span * map.Height), new(1, 1, 1, _strong));
        if (Town.Mon(game) is not 0 and var mon) { string purse = mon > 0 ? $"{mon} mon" : $"{-mon} mon owed"; ink.Write(purse, mx + _wide - Ink.Lay(purse, 9.5f).Width - 4, my + _high - 13, 9.5f, In(mon > 0 ? Pale : Red)); }
        if (seen.Length == 0) return;
        int focus = Math.Clamp(game.Spotted, 0, seen.Length - 1); var stand = game.Here is { } here && seen.Contains(here) ? here : seen.Take(Math.Max(1, been)).MinBy(p => Exact.Far(p.At, game.Hunter.Feet))!;
        Vector2 At(Vector2 p) => new(x + (p.X - corner.X) / span * side, y + (p.Y - corner.Y) / span * side);
        for (int i = 0; i < seen.Length; i++)
        {
            var p = At(on[i]); bool chosen = i == focus; string signs = Written.Place(seen[i].Id);
            // Only heard of: no dot, but a loose ring around the whole of where it could be, and the name in thin grey ink by somebody who wrote it down while listening.
            if (i >= been) { float r = 60 / (Chart.Size * Chart.Metre) / span * side; Hud.Image(new(p.X - r, p.Y - r, r * 2, r * 2), Strokes.Ring, tint: chosen ? In(Ink.Vermilion, .8f) : In(Pale, .55f)); var thin = Ink.Lay(signs, 8.5f, brush: true); Hud.Text(thin, p.X - thin.Width / 2, p.Y + r * .62f, In(Pale, chosen ? 1 : .85f)); continue; }
            Hud.Image(new(p.X - 2.6f, p.Y - 2.6f, 5.2f, 5.2f), Strokes.Dot, tint: In(chosen ? Ink.Vermilion : Ink.Black, chosen ? 1 : .85f));
            if (chosen) Hud.Image(new(p.X - 9, p.Y - 9, 18, 18), Strokes.Ring, tint: In(Ink.Vermilion));
            else if (seen[i].Kind is "town" or "village" or "great") { var name = Ink.Lay(signs, 10, brush: true); Hud.Text(name, p.X - name.Width / 2, p.Y + 3, In(Ink.Black, .8f)); }
        }
        // Where the goal is: the same mark as in the world, on what one knows of the island.
        if (Goals.Shown && Goals.Current(game) is { } goal && (goal.At ?? (goal.Place != "" ? Isle.Of(goal.Place).At : null)) is { } aim) { var g = Vector2.Clamp(At(Chart.On(aim)), new(x + 8, y + 12), new(x + side - 8, y + side - 12)); float beat = 7.5f + .8f * MathF.Sin(_time * 3.2f); Hud.Image(new(g.X - beat * 1.7f, g.Y - beat * 1.7f, beat * 3.4f, beat * 3.4f), Strokes.Soft, tint: In(new(1, .93f, .80f, .8f))); Hud.Image(new(g.X - beat, g.Y - beat, beat * 2, beat * 2), Strokes.Dot, tint: In(Ink.Vermilion)); Hud.Image(new(g.X - 2.6f, g.Y - 2.6f, 5.2f, 5.2f), Strokes.Dot, tint: In(Ink.Paper)); }
        // A small seal where one stands.
        var me = At(Chart.On(stand.At)); Hud.Image(new(me.X + 6, me.Y - 14, 10, 10), Strokes.Stamp, tint: In(Ink.Vermilion)); var i_ = Ink.Lay("我", 8, brush: true); Hud.Text(i_, me.X + 11 - i_.Width / 2, me.Y - 14.4f, In(new(1, .95f, .86f, 1)));
        var place = seen[focus]; string big = Written.Place(place.Id); bool heard = focus >= been; float right = x + side + 20, wide = mx + _wide - right, size = big.Length > 3 ? 27 : 34;
        ink.Column(big, right + size / 2, y + 12, size, heard ? In(Pale, .75f) : In(Ink.Black), 1, false);
        float text = right + size + 14; float down = y + 14 + MathF.Max(0, big.Length * size * .5f - 34), line = down + ink.Write(place.Name, text, down, 12.5f, heard ? In(Pale) : In(Red), wide - size - 14, lines: 1.2f) + 6;
        if ((heard ? game.Fact("told." + place.Id) : Leaves.Thought(game, place.Id)) is { Length: > 0 } thought) ink.Write(thought, text, line, 9.2f, In(Ink.Black), wide - size - 14, lines: 1.4f);
    }

    // ---------------------------------------------------------------- what one could do next

    /// <summary>One line for each contract: how far, what it pays and how dangerous it is. What is chosen has the ring, and what the goal leads to has the mark.</summary>
    private void Works(float mx, float my)
    {
        var all = Jobs.Of(game); float left = mx - _wide, top = my - _high, wide = _wide * 2; if (all.Length == 0) { const string None = "Nobody asks for a hunter now."; ink.Write(None, mx - Ink.Lay(None, 10).Width / 2, my - 7, 10, In(Pale)); return; }
        const float Row = 13.2f; float names = left + 16, way = left + wide * .43f, pay = left + wide * .53f, hard = left + wide * .76f, state = left + wide * .90f, foot = my + _high - 40; int room = (int)((foot - top - 16) / Row), focus = Math.Clamp(game.Worked, 0, all.Length - 1), from = Math.Clamp(focus - room / 2, 0, Math.Max(0, all.Length - room));
        foreach (var (said, x) in ((string, float)[])[("Contract", names), ("Way", way), ("Pay", pay), ("Danger", hard)]) ink.Write(said, x, top, 7.6f, In(Pale));
        Hud.Fill(new(left, top + 12, wide, .6f), In(Pale, .5f)); string want = Jobs.Want(game), leads = Jobs.Leads(game);
        // Where one is now stands out before one has read a word.
        for (int i = from; i < Math.Min(all.Length, from + room); i++)
        {
            var r = all[i]; if (r.Id == leads) Hud.Fill(new(left, top + 14.5f + (i - from) * Row, wide, Row - 1), In(Ink.Vermilion, .13f)); bool here = i == focus; float y = top + 16 + (i - from) * Row; var color = here ? Red : Ink.Black; float far = Exact.Far(r.At, game.Hunter.Feet);
            if (here) ink.Stroke(left + 2, y + 10.5f, wide * .95f, 2.4f, 1, In(Ink.Vermilion, .45f)); if (r.Id == leads) Hud.Image(new(left + 2, y + 1.5f, 8.5f, 8.5f), r.Id == want ? Strokes.Stamp : Strokes.Dot, tint: In(Ink.Vermilion));
            ink.Write(r.Title, names, y, 9.4f, In(color)); ink.Write(far < 1000 ? $"{MathF.Round(far / 10) * 10:0} m" : $"{far / 1000:0.0} km", way, y, 9, In(color)); ink.Write(r.Pay, pay, y, 9, In(color, r.Pay != "?" && r.Pay != "see there" ? 1 : .6f));
            if (r.Id == leads || r.Begun) ink.Write(r.Id == leads ? "now" : "waits", state, y, 9, In(r.Id == leads ? Red : Ink.Black, r.Id == leads ? 1 : .6f)); if (r.Danger == 0) { ink.Write("?", hard, y, 9, In(color, .6f)); continue; }
            for (int k = 0; k < 4; k++) Hud.Image(new(hard + k * 9, y + 2.5f, 6.5f, 6.5f), Strokes.Dot, tint: In(k < r.Danger ? Ink.Black : Pale, k < r.Danger ? .9f : .18f));
        }
        var now = all[focus]; Hud.Fill(new(left, foot + 2, wide, .6f), In(Pale, .5f)); string open = now.Id == leads ? "You are on this one now. You can leave it at any time." : now.Begun ? "You have begun this. It waits for you." : "You can leave it again at any time, and do another one first.";
        ink.Write($"{now.Do}, {Jobs.When(now.Hours)}.", left + 2, foot + 6, 9.6f, In(Red), wide); ink.Write(open, left + 2, foot + 21, 8.6f, In(Ink.Black, .85f), wide);
    }

    // ---------------------------------------------------------------- everything whose story has ended

    private void Parade(float mx, float my)
    {
        var all = Leaves.Ended(game).OrderBy(a => a.Hunt == game.Fresh).ToArray(); float left = mx - _wide, foot = my + _high;
        if (all.Length == 0) { const string None = "A hundred walk here. I do not know one of them."; ink.Write(None, mx - Ink.Lay(None, 10).Width / 2, my - 7, 10, In(Pale)); return; }
        // One line of ground for all of them, the newest in front. Where they would grow too small, the first ones walk on a second and a third line behind them: always as many lines as make them largest.
        float tall = _high * 2 - 14, extra = game.Fresh != "" ? 118 : 0, small = 0; int[] starts = [0]; float Shape(string picture) { var i = Painted.Of(picture); return i.Width / (float)i.Height; } static float Gap(float s) => MathF.Max(25, 44 * s);
        int[]? Lines(int many, float s)
        {
            // From the last one backwards, so that the newest line is the fullest.
            var from = new List<int>(); float room = _wide * 2 - 8 - extra; for (int i = all.Length - 1; i >= 0; i--) { float needs = Shape(all[i].Picture) * tall * s + Gap(s); if (needs > room) { from.Add(i + 1); room = _wide * 2 - 8; if (from.Count == many || needs > room) return null; } room -= needs; } from.Add(0); from.Reverse(); return [.. from];
        }
        for (int many = 1; many <= 3; many++) for (float s = many == 1 ? 1 : many == 2 ? .48f : .31f; s > small + .02f; s -= .01f) if (Lines(many, s) is { } found) { (small, starts) = (s, found); break; }
        if (small == 0) small = .2f; float gap = Gap(small), high = tall * small, x = left + 4, bottom = foot, step = starts.Length == 2 ? tall * .52f : tall * .345f; float Wide(string picture) => high * Shape(picture);
        for (int i = 0; i < starts.Length; i++) ink.Stroke(left, bottom - i * step - 13, _wide * 2, i == 0 ? 3.2f : 2.4f, 1, In(Ink.Black, .5f - .12f * i)); foot = bottom - (starts.Length - 1) * step;
        int walking = 0;
        foreach (var (hunt, name, picture, ending) in all)
        {
            int line = Array.IndexOf(starts, walking++); if (line > 0) (x, foot) = (left + 4, bottom - (starts.Length - 1 - line) * step);
            // The one that has just ended comes onto the paper now: the wide brush first, then the signs of its name, and at last the seal, which decides.
            var image = Painted.Of(picture); float wide = Wide(picture), at = hunt == game.Fresh ? game.FreshTicks : 1e6f, done = Math.Clamp((at - Stamps - 8) / 110f, 0, 1), strong = ending == "killed" ? 1 - .70f * done : 1;
            if (at < Signs) Brushed(image, x, foot - 10 - high, wide, high, (at - Paints) / (Signs - Paints));
            else if (ending == "bound")
            {
                // It lives in the ink: the picture is drawn in strips that sway against one another, more at the top than at the feet.
                const int Strips = 44; float each = high / Strips, source = image.Height / (float)Strips;
                for (int i = 0; i < Strips; i++) { float up = 1 - i / (float)Strips, sway = done * (up * up * 2.3f * MathF.Sin(_time * 1.35f - i * .10f) + .35f * MathF.Sin(_time * 3.1f + i * .45f)); Hud.Image(new(x + sway, foot - 10 - high + i * each, wide, each), image, new(0, i * source, image.Width, source), new(1, 1, 1, _strong)); }
            }
            else Hud.Image(new(x, foot - 10 - high, wide, high), image, tint: new(1, 1, 1, strong * _strong));
            string signs = Written.Beast(name), seal = ending switch { "killed" => "殺", "bound" => "封", _ => "和" }; float side = x + wide + MathF.Max(11, 13 * small), top = foot - high - 10 + 6 * small, sign = 22 * MathF.Max(signs.Length > 3 && small < .4f ? .46f : .62f, small);
            float down = at < Signs ? signs.Length * (sign + 1) : ink.Column(signs, side, top, sign, In(Ink.Black), Math.Clamp((at - Signs) / 80, 0, 1), false);
            if (at >= Stamps - 7)
            {
                // It comes down from above and is larger until it meets the paper.
                float fall = Math.Clamp((Stamps - at) / 7, 0, 1), size = 17 * MathF.Max(.7f, small) * (1 + 1.3f * fall), cy = top + down + 15.5f; Hud.Image(new(side - size / 2, cy - size / 2, size, size), Strokes.Stamp, tint: In(Ink.Vermilion, 1 - .6f * fall));
                if (fall == 0) { var s = Ink.Lay(seal, 13.5f * MathF.Max(.7f, small), brush: true); Hud.Text(s, side - s.Width / 2, top + down + 15.5f - 8.9f * MathF.Max(.7f, small), In(new(1, .95f, .86f, 1))); }
            }
            x += wide + gap;
            if (hunt == game.Fresh && at > Stamps + 30)
            {
                var (said, taken) = Leaves.Last(game, hunt); if (all.Length == 1) said = "One of a hundred.\n" + said; float room = Math.Min(170, mx + _wide - x - 2), shown = Math.Clamp((at - Stamps - 30) / 40, 0, 1), y = top + 4 + ink.Write(said, x, top + 4, 10.5f, In(Ink.Black, shown), room, lines: 1.4f) + 9;
                ink.Write(taken, x, y, 8.6f, In(Red, Math.Clamp((at - Stamps - 80) / 40, 0, 1)), room, lines: 1.35f);
            }
        }
    }

    // ---------------------------------------------------------------- what the hands have learnt

    /// <summary>One small drawing for each, in the order in which they were learnt, as somebody draws who wants to remember a movement.</summary>
    private void Lessons(float mx, float my)
    {
        var all = Blade.Hands.Learnt(game).ToArray(); if (all.Length == 0) return; int rows = all.Length > 4 ? 2 : 1, across = rows == 1 ? Math.Max(3, all.Length) : (all.Length + 1) / 2; float cell = _wide * 2 / across, row = _high * 2 / rows;
        for (int i = 0; i < all.Length; i++)
        {
            var (what, picture, words) = all[i]; bool fresh = game.Fresh != "" && i == all.Length - 1; float comes = fresh ? Math.Clamp((game.FreshTicks - Learns - 30) / 60f, 0, 1) : 1, said = fresh ? Math.Clamp((game.FreshTicks - Learns - 90) / 40f, 0, 1) : 1;
            var image = Painted.Of(picture); float wide = MathF.Min(cell - 24, (row - 48) * image.Width / image.Height), high = wide * image.Height / image.Width, x = mx - _wide + cell * (i % across + .5f), y = my - _high + row * (i / across) + 6 + (i % 2) * 5;
            Hud.Image(new(x - wide / 2, y + (row - 52 - high) / 2, wide, high), image, tint: new(1, 1, 1, comes * _strong)); ink.Write(words, x - cell / 2 + 16, y + row - 46, 8.6f, In(Ink.Black, said), cell - 28, lines: 1.3f);
        }
    }

    /// <summary>When the scroll comes up after an ending, when the brush begins, when it writes the name, and when the seal falls. In ticks.</summary>
    public const int Lifts = 150, Paints = 205, Signs = 400, Stamps = 500, Learns = 760;

    private UiTexture? _wet, _wetOf; private int _wetAt = -1;
    // A wide wet brush goes to and fro, pull under pull, a little askew, and the picture is there where it has been.
    private void Brushed(UiTexture image, float x, float y, float wide, float high, float much)
    {
        const int Frames = 40; int frame = (int)(Math.Clamp(much, 0, 1) * Frames); if (frame == 0) return;
        if (_wetAt != frame || _wetOf != image)
        {
            int w = image.Width, h = image.Height; var all = new byte[w * h * 4]; float until = frame / (float)Frames * 1.12f;
            Backstage.For(0, h, py => { for (int px = 0; px < w; px++)
            {
                float u = px / (float)w, v = (py / (float)h - .07f * u + .07f) / 1.07f * 8 + .16f * MathF.Sin(u * 7 + py * .004f) + .07f * MathF.Sin(u * 23), pull = MathF.Floor(v), hair = MathF.Sin(v * 61 + MathF.Sin(u * 5) * 2) * .5f + MathF.Sin(v * 143) * .5f;
                float along = (int)pull % 2 == 0 ? u : 1 - u, when = (pull * .8f + along + .10f * hair) / 7.4f; int i = (py * w + px) * 4;
                float wet = Math.Clamp((until - when) * 22, 0, 1); all[i] = image.Pixels[i]; all[i + 1] = image.Pixels[i + 1]; all[i + 2] = image.Pixels[i + 2]; all[i + 3] = (byte)(image.Pixels[i + 3] * wet);
            } });
            (_wet, _wetOf, _wetAt) = (new(w, h, UiTextureFormat.Rgba, all), image, frame);
        }
        Hud.Image(new(x, y, wide, high), _wet!, tint: new(1, 1, 1, _strong));
    }
}

/// <summary>The paintings on the scroll, cut out of the sheet that the recipe packed.</summary>
internal static class Painted
{
    private static readonly Dictionary<string, UiTexture> Cut = [];
    private static UiTexture? _map; private static int _walked = -1;

    /// <summary>The things that have a drawing, see the recipe.</summary>
    private static readonly HashSet<string> Drawn = ["ladle_rail", "ladle_nail", "ladle_open", "ladle_sixth", "water_towel", "water_comb", "water_feet", "water_bar", "steps", "gift", "wheel", "Satori1", "Sarugami3", "Hihi0", "Hihi1", "Hihi2", "Hihi3", "Satori0", "Satori2", "Satori3", "Sarugami0", "Sarugami1", "Sarugami2"];
    public static bool Has(string find) => Drawn.Contains(find);

    public static UiTexture Of(string name)
    {
        if (Cut.TryGetValue(name, out var known)) return known;
        var assets = Assets.Load(typeof(ProjectGame).Assembly); var sheet = assets.Atlas; Vector2 low = new(9), high = default;
        foreach (var v in assets.Sprite("tale_" + name).Vertices) (low, high) = (Vector2.Min(low, v.UV), Vector2.Max(high, v.UV));
        int x = (int)MathF.Round(low.X * sheet.Width), y = (int)MathF.Round(low.Y * sheet.Height), wide = (int)MathF.Round((high.X - low.X) * sheet.Width), tall = (int)MathF.Round((high.Y - low.Y) * sheet.Height); var all = new byte[wide * tall * 4];
        for (int row = 0; row < tall; row++) Array.Copy(sheet.Pixels, ((y + row) * sheet.Width + x) * 4, all, row * wide * 4, wide * 4);
        return Cut[name] = new(wide, tall, UiTextureFormat.Rgba, all);
    }

    /// <summary>The island as far as one has walked it. Of the rest there is only a breath of ink.</summary>
    public static UiTexture Map(Vector2[] seen)
    {
        var whole = Of("map"); int key = seen.Aggregate(seen.Length, HashCode.Combine);
        if (_map != null && key == _walked) return _map; _walked = key; _map ??= new(whole.Width, whole.Height, UiTextureFormat.Rgba, (byte[])whole.Pixels.Clone());
        int w = whole.Width; Backstage.For(0, whole.Height, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4 + 3; if (whole.Pixels[i] == 0) continue; float near = 9; Vector2 p = new(x / (float)w, y / (float)whole.Height); foreach (var s in seen) near = MathF.Min(near, Vector2.DistanceSquared(p, s));
                float edge = MathF.Sqrt(near) + .035f * (Mantis.Core.SeededNoise.Value(p * 22, 5) - .5f), known = Math.Clamp((.150f - edge) / .085f, 0, 1); _map.Pixels[i] = (byte)(whole.Pixels[i] * (.13f + .87f * known * known * (3 - 2 * known)));
            }
        });
        _map.MarkChanged(); return _map;
    }
}
