using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Speed, the air in the tires, how deep they stand, the poles, and a word when the driver needs one.</summary>
internal sealed class Instruments
{
    private static readonly Typeface Face = new(new FontFamily(Assets.Load(typeof(Instruments).Assembly).Font("ui")));
    private static readonly Vector4 Ink = new(1, .97f, .91f, 1), Warm = new(1, .70f, .30f, 1), Blue = new(.45f, .70f, 1, 1);

    private readonly Hud _hud = new(640, 360);
    private static readonly UiTexture Shade = Edge();

    // Keep fine labels readable on snow or sunlit sand, fading out before the tire tracks.
    private static UiTexture Edge()
    {
        const int Rows = 64;
        var pixels = new byte[4 * Rows];
        for (int y = 0; y < Rows; y++)
            pixels[4 * y + 3] = (byte)(152 * Land.Smooth(y / (float)(Rows - 1)));
        return new(1, Rows, UiTextureFormat.Rgba, pixels);
    }

    private float Say(float x, float y, string text, float size, Vector4 color, TextAlign align = TextAlign.Left, float spacing = 0)
    {
        var layout = TextLayout.Create(text, new TextStyle(Face, size) { LetterSpacing = spacing });
        float left = align switch { TextAlign.Center => x - layout.Width / 2, TextAlign.Right => x - layout.Width, _ => x };
        _hud.Text(layout, left + .5f, y + .6f, new Vector4(0, 0, 0, .45f * color.W));
        _hud.Text(layout, left, y, color);
        return layout.Width;
    }

    public void Draw(Scene scene, ProjectGame game, float aspect, double tick)
    {
        _hud.Begin(aspect);
        float w = _hud.Width, h = _hud.Height, middle = w / 2, now = (float)(tick / 60);
        float title = game.Started == 0 ? 1 : 1 - Land.Smooth((game.Tick - game.Started - 20) / 60f), ending = game.Arrived > 0 ? Land.Smooth((game.Tick - game.Arrived - 40) / 60f) : 0;
        float driving = (1 - title) * (1 - ending);
        if (ending < 1)
            _hud.Image(new(0, h - 100, w, 100), Shade, tint: new Vector4(1, 1, 1, 1 - ending));
        if (title > 0)
        {
            float come = Land.Smooth(now / 1.2f) * title;
            Say(middle, h * .16f, "SLIPFACE", 46, Ink with { W = come }, TextAlign.Center, 9);
            Say(middle, h * .16f + 54, "The last truck of the year. Follow the blue scarves to the camp.", 12.5f, Ink with { W = .9f * come }, TextAlign.Center, .4f);
            Say(middle, h - 40, "W S  drive and reverse     A D  steer     C  deflate     SHIFT  inflate     E  dig     R  recover", 11, Ink with { W = come }, TextAlign.Center, .5f);
        }
        if (driving > .01f)
        {
            float bottom = h - 18, left = 20;
            // Speed.
            float wide = Say(left, bottom - 36, $"{Abs(game.Vehicle.Speed) * 3.6f:0}", 36, Ink with { W = driving });
            Say(left + wide + 4, bottom - 15, "km/h", 11, Ink with { W = .7f * driving });
            // The tires from the side: a flat one bulges.
            float x = left + 92, y = bottom - 18;
            var tires = game.PressureIndex;
            for (int i = 0; i < 3; i++)
            {
                bool own = i == tires;
                var color = own ? (game.Unfit ? Warm : Ink) with { W = driving } : Ink with { W = .28f * driving };
                float at = x + i * 31, flat = 2 - i;
                _hud.Ring(new(at, y), 9.5f - flat * .5f, own ? 2.6f : 1.8f, color);
                _hud.Fill(new(at - 4 - flat * 3, y + 8.6f - flat * .9f, 8 + flat * 6, 1.6f + flat * .5f), color);
            }
            Say(x + 31, bottom - 46, $"{game.Pressure.Bar:0.0} bar", 11, (game.Unfit ? Warm : Ink) with { W = driving }, TextAlign.Center, .3f);
            // How deep the wheels stand.
            float sunk = game.Sunk, high = 36, gx = x + 92;
            _hud.Fill(new(gx, bottom - high, 3, high), Ink with { W = .22f * driving });
            _hud.Fill(new(gx, bottom - high, 3, high * Math.Clamp(sunk / .5f, 0, 1)), (sunk > .3f ? Warm : Ink) with { W = driving });
            Say(gx + 8, bottom - 15, $"{sunk * 100:0} cm deep", 11, Ink with { W = .8f * driving });
            // The poles passed.
            for (int i = 0; i < Land.Poles.Length; i++)
            {
                float px = w - 24 - (Land.Poles.Length - 1 - i) * 15;
                bool passed = i < game.Pole;
                _hud.Fill(new(px, bottom - 20, 1.6f, 20), Ink with { W = (passed ? 1 : .35f) * driving });
                _hud.Polygon([new(px + 1.6f, bottom - 20), new(px + 10, bottom - 17.5f), new(px + 1.6f, bottom - 13)], (passed ? Blue : Ink) with { W = (passed ? 1 : .25f) * driving });
            }
            string? word = game.Word;
            if (word != null)
            {
                float width = TextLayout.Create(word, new TextStyle(Face, 13) { LetterSpacing = .4f }).Width;
                _hud.Panel(new(middle - width / 2 - 12, h - 92, width + 24, 24), new PanelStyle(new(.05f, .04f, .03f, .5f * driving), default, 0, 5));
                Say(middle, h - 88.5f, word, 13, (game.Bogged ? Warm : Ink) with { W = driving }, TextAlign.Center, .4f);
            }
        }
        if (ending > 0)
        {
            int seconds = (game.Arrived - game.Started) / 60;
            Say(middle, h * .15f, "THE CAMP", 36, Ink with { W = ending }, TextAlign.Center, 7);
            string dug = game.Shovels == 0 ? "without a spade" : game.Shovels == 1 ? "one spade of ground moved" : $"{game.Shovels} spades of ground moved";
            Say(middle, h * .15f + 44, $"{seconds / 60}:{seconds % 60:00} across, {dug}. Your ruts are still out there.", 12.5f, Ink with { W = .9f * ending }, TextAlign.Center, .4f);
        }
        _hud.AppendTo(scene);
    }
}
