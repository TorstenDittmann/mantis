namespace MantisProject;

/// <summary>
/// The interface. A drawing of the bridge at the top is the map: every rider is a light on its deck, the machine
/// stands where it stands, and the span breaks when the span breaks.
/// </summary>
internal sealed class RaceHud
{
    private static readonly Vector4 White = new(.95f, .97f, 1, 1), Soft = new(.68f, .77f, .86f, 1), Cyan = new(.33f, .9f, 1, 1),
        Hot = new(1, .33f, .2f, 1), Gold = new(1, .77f, .27f, 1), Ink = new(.015f, .025f, .045f, .62f), Faint = new(.5f, .68f, .85f, .28f);

    private readonly Hud _hud = new(1280, 720);
    private readonly Typeface _display = new(Kit.Own.Font("display")), _label = new(Kit.Own.Font("label"));
    private static readonly UiTexture Shade = TitleShade();
    private static readonly string[] Pairs = [.. Enumerable.Range(0, 100).Select(i => $"{i:00}")];
    private static readonly string[] Keys = ["W A S D   ride and steer", "SPACE   boost", "C   look back      V   camera", "TAB   pause      R   restart"];
    private readonly Dictionary<(string, float, bool), TextLayout> _layouts = [];
    private readonly int[] _order = new int[Race.Field];

    private float W => _hud.Width;
    private float H => _hud.Height;

    public void Draw(Scene scene, float aspect, Race race, in Frame f)
    {
        _hud.Begin(aspect);
        switch (f.Phase)
        {
            case Phase.Title: Title(race, f); break;
            case Phase.Escape: Results(race, f); break;
            default:
                Tunnel(f);
                Ride(race, f);
                if (race.Paused) Pause();
                break;
        }
        _hud.AppendTo(scene);
    }

    // Text with a soft dark edge, so that it reads over rain and lamps. Anchor 0 is left, .5 center and 1 right.
    private float Say(float x, float y, string text, float size, Vector4 color, float anchor = 0, bool label = false, float shade = .75f)
    {
        if (color.W <= .003f) return 0;
        if (_layouts.Count > 600) _layouts.Clear();
        if (!_layouts.TryGetValue((text, size, label), out var layout))
            _layouts[(text, size, label)] = layout = TextLayout.Create(text, new TextStyle(label ? _label : _display, size)
                { LetterSpacing = label ? size * .06f : 0, LineHeight = 1.1f });
        x -= layout.Width * anchor;
        var dark = new Vector4(0, .01f, .03f, shade * color.W);
        float d = Max(1, size * .035f);
        _hud.Text(layout, x + d, y + d * 1.4f, dark);
        _hud.Text(layout, x, y, color);
        return layout.Width;
    }

    private void Slant(float x, float y, float w, float h, Vector4 color, float lean = .32f)
    {
        float s = h * lean;
        _hud.Polygon([new(x + s, y), new(x + w + s, y), new(x + w, y + h), new(x, y + h)], color);
    }

    private static Vector4 Tint(int rider) => rider == Race.Player ? Cyan : new(Stage.Colors[rider], 1);
    private static int Hundredths(float seconds) => (int)Round(seconds * 100);
    private static string Clock(float seconds)
    {
        int ticks = Hundredths(seconds);
        return $"{ticks / 6000}:{Pairs[ticks / 100 % 60]}.{Pairs[ticks % 100]}";
    }

    // A running clock would make a fresh text layout on every frame and keep flushing the
    // labels out of the cache. Fixed positions also keep the separators from wobbling.
    private void Timer(float right, float seconds)
    {
        int ticks = Hundredths(seconds);
        Say(right, 74, Pairs[ticks % 100], 24, Soft, 1);
        Say(right - 31, 74, ".", 24, Soft, 1);
        Say(right - 38, 74, Pairs[ticks / 100 % 60], 24, Soft, 1);
        Say(right - 69, 74, ":", 24, Soft, 1);
        Say(right - 76, 74, $"{ticks / 6000}", 24, Soft, 1);
    }
    private static string Order(int place) => place switch { 1 => "ST", 2 => "ND", 3 => "RD", _ => "TH" };

    private void Ride(Race race, in Frame f)
    {
        ref var me = ref f.Riders[Race.Player];
        float now = f.Clock * 60;
        Bridge(race, f);
        Standing(race, f);

        // Lap and time.
        float right = W - 44;
        Say(right, 34, $"LAP {Math.Min(race.Lap + 1, Course.Laps)}/{Course.Laps}", 34, White, 1);
        Timer(right, f.Time);
        if (race.LastLap > 0) Say(right, 104, "LAST " + Clock(race.LastLap), 15, Soft with { W = .8f }, 1, true);

        // Speed, over the charge that will be spent on more of it.
        // Keep the right grip visible in the helmet view, including while banking.
        float y = f.Inside ? 196 : H - 58;
        Say(right - 74, y - (f.Inside ? 58 : 86), $"{(int)Round(me.Speed * 3.6f)}", f.Inside ? 62 : 92, me.Burning ? Cyan : White, 1);
        Say(right - 64, y - 34, "KM/H", 18, Soft, 0, true);
        const int cells = 12;
        float each = f.Inside ? 17 : 23, left = right - cells * each - 6;
        float full = me.Charge * cells;
        for (int i = 0; i < cells; i++)
        {
            Slant(left + i * each, y + 14, each - 5, 16, Ink);
            float part = Math.Clamp(full - i, 0, 1);
            if (part <= 0) continue;
            var color = me.Burning ? Vector4.Lerp(Cyan, White, .5f + .5f * Sin(f.Clock * 40 - i)) : me.Charge > .3f ? Cyan : Gold;
            Slant(left + i * each, y + 14, (each - 5) * part, 16, color);
        }
        Say(left - 10, y + 11, "BOOST", 15, me.Charge > .3f ? Cyan : Soft, 1, true);
        if (me.Tow > .25f && me.Down <= 0) Say(left - 10, y - 8, "SLIPSTREAM", 14, Cyan with { W = Min(1, me.Tow * 1.6f) }, 1, true);
        // The gold line counts down the chance to chain a second close pass.
        if (race.Streak > 0)
        {
            float share = Math.Clamp(race.StreakTime / Race.StreakWindow, 0, 1);
            Slant(left, y + 35, (cells * each - 5) * share, 3, Gold);
        }

        Notes(race, now, f.Inside ? y + 50 : y - 134);
        if (!race.Paused) Banner(race, now, f);
        Warn(race, f);
        if (f.Phase == Phase.Grid) Lights(f);
    }

    private void Standing(Race race, in Frame f)
    {
        int place = race.Place(Race.Player);
        float wide = Say(44, 22, $"{place}", 104, place == 1 ? Gold : White);
        Say(50 + wide, 40, Order(place), 30, place == 1 ? Gold : White);
        Say(50 + wide, 76, $"OF {Race.Field}", 17, Soft, 0, true);
        for (int i = 0; i < Race.Field; i++) _order[race.Place(i) - 1] = i;
        float y = 146;
        _hud.Panel(new(34, y - 10, 226, 25 * Race.Field + 14), new(Ink with { W = .5f }, Radius: 8));
        for (int n = 0; n < Race.Field; n++)
        {
            int i = _order[n];
            bool me = i == Race.Player;
            if (me) _hud.Panel(new(38, y - 3, 218, 25), new(Cyan with { W = .2f }, Radius: 5));
            Slant(44, y + 3, 5, 14, Tint(i));
            Say(62, y, race.Phase == Phase.Race || race.Phase == Phase.Grid ? Race.Names[i] : "", 18, me ? White : Soft with { W = 1 }, 0, true);
            float gap = (float)(f.Riders[i].S - f.Riders[Race.Player].S);
            string text = race.Finished[i] > 0 ? "GONE" : me ? "" : $"{(gap >= 0 ? "+" : "-")}{Abs(gap):0} m";
            Say(244, y, text, 17, gap >= 0 ? Gold : Soft, 1, true);
            y += 25;
        }
    }

    // The deck, two towers and the cables, with the river where the road should be once it has failed.
    private void Bridge(Race race, in Frame f)
    {
        float half = Min(300, W * .25f), x0 = W / 2 - half, x1 = W / 2 + half, y = 74;
        float At(float x) => x0 + (x - Course.West) / (Course.East - Course.West) * (x1 - x0);
        bool broken = f.Film >= Rip;
        float torn = broken ? 7 : 0, gap = At(13);
        Span<Vector2> cable = stackalloc Vector2[17];
        ReadOnlySpan<float> towers = [x0 + half * .42f, x1 - half * .42f];
        void Hang(Span<Vector2> points, float a, float ya, float b, float yb, float sag)
        {
            for (int i = 0; i <= 16; i++)
            {
                float u = i / 16f;
                points[i] = new(float.Lerp(a, b, u), float.Lerp(ya, yb, u) + sag * 4 * u * (1 - u));
                if (i % 2 == 0 && points[i].Y < y - 2) _hud.Line(points[i], new(points[i].X, y), 1, Faint with { W = .16f });
            }
            _hud.Polyline(points, 1.5f, Faint);
        }
        Hang(cable, x0, y - 2, towers[0], y - 38, 9);
        Hang(cable, towers[0], y - 38, towers[1], y - 38, 34);
        Hang(cable, towers[1], y - 38, x1, y - 2, 9);
        foreach (float t in towers) _hud.Line(new(t, y - 40), new(t, y + 9), 3, Faint with { W = .5f });
        _hud.Line(new(x0, y), new(gap - torn, y), 3, Soft with { W = .55f });
        _hud.Line(new(gap + torn, y), new(x1, y), 3, Soft with { W = .55f });
        if (broken)
        {
            _hud.Line(new(gap - torn - 6, y), new(gap - torn + 1, y - 6), 3, Hot);
            _hud.Line(new(gap + torn, y), new(gap + torn + 3, y + 5), 3, Hot);
        }
        for (int i = 0; i < Course.Laps; i++)
            Slant(W / 2 - 27 + i * 19, y + 17, 13, 5, i < race.Lap ? Soft : i == race.Lap ? Cyan : Ink);

        // The machine: a body on six legs with its claws raised.
        if (f.Film > 25)
        {
            float climb = S(25.2f, 30, f.Film), c = At(Approach(f.Film) + 24), b = y - 15 * climb + 8 * (1 - climb);
            float rage = .7f + .3f * Sin(f.Clock * (f.Film > 38 && f.Film < 55 ? 16 : 5));
            var red = Hot with { W = rage };
            for (int k = -1; k <= 1; k++) { _hud.Line(new(c + k * 4, b), new(c + k * 8 - 1, b + 14), 1.6f, red); }
            _hud.Line(new(c - 6, b), new(c + 10, b - 2), 5, red, LineCap.Round);
            _hud.Polyline([new(c - 5, b - 1), new(c - 12, b - 8), new(c - 14, b + 3)], 2, red);
        }
        for (int i = Race.Field - 1; i >= 0; i--)
        {
            if (race.Finished[i] > 0) continue;
            // A rider on another lap is a smaller light.
            bool same = Course.Lap(f.Riders[i].S) == Course.Lap(f.Riders[Race.Player].S), me = i == Race.Player;
            float r = me ? 6 : same ? 4 : 2.5f, x = At(f.Riders[i].X), up = Min(9, 3 * Max(0, f.Riders[i].Y));
            var color = Tint(i);
            if (me) _hud.Panel(new(x - r - 3, y - r - 3 - up, 2 * r + 6, 2 * r + 6), new(new(0, .02f, .05f, .8f), Radius: r + 3));
            _hud.Panel(new(x - r, y - r - up, 2 * r, 2 * r), new(color, Radius: r));
        }
    }

    private void Notes(Race race, float now, float y)
    {
        float age = (now - race.Note.At) / 60;
        if (age is < 0 or > 1.3f) return;
        float fade = 1 - S(.8f, 1.3f, age), pop = 1 + .35f * Exp(-14 * age);
        var (text, color) = race.Note.Id switch
        {
            "near" => (race.Streak > 1 ? $"NEAR MISS  x{race.Streak}" : "NEAR MISS", race.Streak > 2 ? Gold : White),
            "cell" => ("+ CHARGE", Cyan), "empty" => ("BOOST EMPTY", Hot), "bump" => ("CONTACT", Gold), _ => ("CLEAN LANDING", Cyan)
        };
        // Next to the meter that most of these fill, and clear of the road.
        Say(W - 44, y - 10 * age, text, Round(27 * pop), color with { W = fade }, 1);
    }

    private void Banner(Race race, float now, in Frame f)
    {
        float age = (now - race.Banner.At) / 60;
        if (age is < 0 or > 3.2f) return;
        var (big, small, color) = race.Banner.Id switch
        {
            "go" => ("GO", "", Cyan),
            "wake" => ("", "SOMETHING IS CLIMBING THE BRIDGE", White),
            "roar" => ("IT IS AWAKE", "Ride under it", Hot),
            "awake" => ("LAP 2", "It is hunting. The bridge will not hold.", White),
            "last" => ("FINAL LAP", "Finish by jumping the gap", Gold),
            "drum" => ("", "WRECKAGE  AHEAD ON THE RIGHT", Gold),
            "deflector" => ("", "WRECKAGE  AHEAD ON THE LEFT", Gold),
            "brace" => ("", "GIRDER  KEEP RIGHT", Gold),
            "crash" => ("DOWN", "", Hot),
            "fall" => ("TOO SLOW", "The ramp needs speed", Hot),
            _ => ("", "", White)
        };
        float fade = S(0, .1f, age) * (1 - S(2.3f, 3.1f, age)), slide = 60 * Exp(-9 * age);
        if (big == "GO") fade = 1 - S(.5f, 1, age);
        float y = H * .235f;
        if (big != "") Say(W / 2 - slide, y, big, 76, color with { W = fade }, .5f);
        if (small != "") Say(W / 2 + slide, y + (big != "" ? 84 : 24), small, 22, (big != "" ? Soft : color) with { W = fade }, .5f, true);
    }

    // Distance to the broken span, with the speed that the leap needs.
    private void Warn(Race race, in Frame f)
    {
        ref var me = ref f.Riders[Race.Player];
        int lap = Course.Lap(me.S);
        float x = me.X;
        if (lap < 1 || x is < -520 or > 0 || lap == 1 && f.Film < Rip - .4f) return;
        bool slow = me.Speed < 34;
        float beat = .6f + .4f * Sin(f.Clock * 14);
        // Too late to change anything, and the machine fills the sky by now.
        float late = 1 - S(-62, -36, x);
        var color = (slow ? Hot : Gold) with { W = beat * late };
        float y = H * .235f;
        if ((race.Clock - race.Banner.At) / 60f > 3 || race.Banner.Id is not ("last" or "crash"))
        {
            Say(W / 2, y - 52, "BRIDGE OUT", 24, color, .5f);
            Say(W / 2, y - 24, slow ? "FASTER" : $"{-x:0} m", 20, White with { W = late }, .5f, true);
        }
    }

    private void Lights(in Frame f)
    {
        int left = (int)Ceiling((Race.GridTicks - f.Ticks) / 60);
        float beat = 1 - (left - (Race.GridTicks - f.Ticks) / 60);
        for (int i = 0; i < 3; i++)
        {
            bool on = left <= 3 - i;
            _hud.Panel(new(W / 2 - 63 + 46 * i, H * .235f, 34, 34), new(on ? Hot : Ink, new(.6f, .75f, .9f, .5f), 2, 17));
        }
        if (left <= 3) Say(W / 2, H * .3f, $"{left}", Round(110 - 26 * S(0, .3f, beat)), White with { W = 1 - S(.7f, 1, beat) }, .5f);
        Say(W / 2, H * .87f, "Near misses, slipstreams and cells charge the boost", 19, White with { W = 1 - S(190, 215, f.Ticks) }, .5f, true);
    }

    // The film ends its road at the tunnel mouths. Go dark on the way in, and find the next lap on the way out.
    private void Tunnel(in Frame f)
    {
        float x = f.Riders[Race.Player].X;
        float dark = Max(S(548, 574, x), 1 - S(-2432, -2404, x));
        if (f.Phase == Phase.Grid) dark = 1 - S(0, 26, f.Ticks);
        if (dark > .002f) _hud.Fill(new(0, 0, W, H), new(0, .004f, .012f, dark));
    }

    private void Pause()
    {
        _hud.Fill(new(0, 0, W, H), new(0, .01f, .03f, .72f));
        Say(W / 2, H * .34f, "PAUSED", 72, White, .5f);
        Say(W / 2, H * .34f + 96, "Tab or Start to ride on      R to restart      X for the title", 20, Soft, .5f, true);
    }

    private static UiTexture TitleShade()
    {
        var shade = new UiTexture(1, 128, UiTextureFormat.Rgba);
        for (int i = 0; i < shade.Height; i++)
        {
            shade.Pixels[4 * i + 1] = 3;
            shade.Pixels[4 * i + 2] = 8;
            shade.Pixels[4 * i + 3] = (byte)(215 * S(0, 1, i / 127f));
        }
        return shade;
    }

    private void Title(Race race, in Frame f)
    {
        float t = f.Ticks / 60, u = S(.2f, 1.1f, t);
        _hud.Image(new(0, H - 404, W, 404), Shade);
        float x = 70, y = H - 262;
        float wide = Say(x - 30 * (1 - u), y, "SPANBREAKER", 104, White with { W = u });
        // The name breaks where the bridge does.
        Slant(x + wide * .425f, y + 113, 5, 26, Hot with { W = u });
        _hud.Line(new(x, y + 126), new(x + wide * .42f, y + 126), 3, Cyan with { W = u });
        _hud.Line(new(x + wide * .455f, y + 126), new(x + wide, y + 126), 3, Cyan with { W = u });
        Say(x, y + 142, "Three laps of a suspension bridge. Something under it is waking up.", 21, Soft with { W = u }, 0, true);
        float at = x;
        for (int i = 0; i < Race.Levels.Length; i++)
        {
            bool on = i == race.Level;
            if (on) Slant(at - 12, y + 184, 134, 34, Cyan with { W = .9f * u });
            Say(at + 55, y + 189, Race.Levels[i], 19, (on ? new Vector4(0, .04f, .08f, 1) : Soft) with { W = u }, .5f, true, on ? 0 : .7f);
            at += 146;
        }
        Say(at + 8, y + 189, "A / D", 16, Soft with { W = .7f * u }, 0, true);
        float blink = .66f + .34f * Sin(t * 4.4f);
        Say(W - 70, y + 184, "SPACE TO RIDE", 32, White with { W = u * blink }, 1);
        float rx = W - 70, ry = y + 26;
        for (int i = 0; i < Keys.Length; i++) Say(rx, ry + 27 * i, Keys[i], 16, Soft with { W = .85f * u }, 1, true);
    }

    private void Results(Race race, in Frame f)
    {
        float t = f.Ticks / 60;
        int place = race.Place(Race.Player);
        float flash = 1 - S(0, .35f, t);
        if (flash > 0) _hud.Fill(new(0, 0, W, H), new(.8f, .93f, 1, .75f * flash));
        float bars = S(.2f, 1, t);
        _hud.Fill(new(0, 0, W, 46 * bars), new(0, 0, 0, 1));
        _hud.Fill(new(0, H - 46 * bars, W, 46 * bars), new(0, 0, 0, 1));
        // Say who won, then step aside for the leap and bring the table back when the bike has landed.
        float first = S(.25f, .6f, t) * (1 - S(2.6f, 3.3f, t));
        if (first > 0)
        {
            Say(70, 74, place == 1 ? "YOU WIN" : $"{place}{Order(place)} PLACE", 88, (place == 1 ? Gold : White) with { W = first });
            Say(74, 170, Clock(race.Finished[Race.Player]), 34, Soft with { W = first });
        }
        float table = S(11.3f, 12.4f, t);
        if (table > 0)
        {
            _hud.Fill(new(0, 46, 430, H - 92), new(0, .012f, .03f, .66f * table));
            float slide = 40 * (1 - table);
            Say(60 - slide, 72, place == 1 ? "YOU WIN" : $"{place}{Order(place)} PLACE", 58, (place == 1 ? Gold : White) with { W = table });
            for (int i = 0; i < Race.Field; i++) _order[race.Place(i) - 1] = i;
            float y = 158;
            for (int n = 0; n < Race.Field; n++, y += 36)
            {
                int i = _order[n];
                bool me = i == Race.Player;
                if (me) Slant(50 - slide, y - 4, 330, 32, Cyan with { W = .16f * table });
                Slant(60 - slide, y + 3, 6, 18, Tint(i) with { W = table });
                Say(80 - slide, y, $"{n + 1}  {Race.Names[i]}", 21, (me ? White : Soft) with { W = table }, 0, true);
                Say(374 - slide, y, me ? Clock(race.Finished[i]) : $"{(race.Split(i) >= 0 ? "+" : "-")}{Abs(race.Split(i)):0.0} s", 20, (me ? White : Soft) with { W = table }, 1, true);
            }
            y += 20;
            void Row(string name, string value)
            {
                Say(60 - slide, y, name, 18, Soft with { W = table }, 0, true);
                Say(374 - slide, y, value, 20, White with { W = table }, 1);
                y += 30;
            }
            Row("Top speed", $"{race.TopSpeed * 3.6f:0} km/h");
            Row("Best near-miss streak", $"{race.BestStreak}");
            Row("Cells collected", $"{race.Taken.Count(c => c)}");
            Row("Times down", $"{race.Crashes}");
        }
        if (t > 3.2f) Say(W - 40, H - 36, "SPACE  title      R  race again", 17, White with { W = .85f }, 1, true, 0);
    }
}
