using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A few words at the start, the name of each new rest, and black between a fall and the next try.</summary>
internal sealed class Interface
{
    private static readonly Typeface Face = new(new FontFamily(Assets.Load(typeof(Interface).Assembly).Font("hud")));
    private static readonly Vector4 Ink = new(1, .95f, .86f, 1);
    private readonly Hud _hud = new(640, 360);

    private void Say(float x, float y, string text, float size, float strength)
    {
        if (strength <= 0) return;
        var layout = TextLayout.Create(text, new TextStyle(Face, size));
        float left = x - layout.Width / 2;
        _hud.Text(layout, left + size * .05f, y + size * .06f, new Vector4(0, 0, 0, .55f * strength));
        _hud.Text(layout, left, y, Ink with { W = strength });
    }

    private static float Shown(float at, float from, float to) => Easing.Smooth(Math.Clamp((at - from) / 24, 0, 1)) * Easing.Smooth(Math.Clamp((to - at) / 40, 0, 1));

    public void Draw(Scene scene, ProjectGame game, float aspect)
    {
        _hud.Begin(aspect);
        float middle = _hud.Width / 2;
        Say(middle, 52, "HOLDFAST", 34, Shown(game.Tick, 4, 170));
        Say(middle, 96, "Ring the bell before the tower is gone", 11, Shown(game.Tick, 20, 170));
        Say(middle, 326, "WASD  MOVE   ·   SPACE  JUMP, AND TAKE HOLD   ·   C  SLOW   ·   R  BACK TO THE LAST REST", 8, Shown(game.Tick, 40, 330));
        if (game.Hanging && game.Tick > 330) Say(middle, 326, "W  PULL UP   ·   A, D  MOVE ALONG   ·   C  LET GO", 8, .8f);
        if (game.Tower.RungAt >= 0) Say(middle, 60, "The bell rings over the valley", 17, Shown(game.Tick - game.RungTick, 60, 400));
        if (game.Dark > 0) _hud.Fill(new(0, 0, _hud.Width, _hud.Height), new(0, 0, 0, game.Dark));
        _hud.AppendTo(scene);
    }
}
