using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The name of the castle, what to look for and the keys that were found.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(.99f, .96f, .89f, 1), Shade = new(.03f, .025f, .02f, .6f);
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _title, _name, _label;

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _title = new(face, 34) { Weight = 700 };
        _name = new(face, 15) { Weight = 650 };
        _label = new(face, 10) { Weight = 500 };
    }

    public void Draw(Scene scene, ProjectGame game, float aspect, float blend)
    {
        _hud.Begin(aspect);
        var castle = game.Castle;
        float age = game.Age + blend, title = Easing.Smooth((age - 40) / 30) * (1 - Easing.Smooth((age - 190) / 30)) * Easing.Smooth(game.Standing(blend) * 3 - 2), small = Easing.Smooth((age - 215) / 30) * game.Standing(blend);
        string facts = $"{castle.Keep.Rooms.Count()} rooms on {castle.Keep.Floors} floors   ·   {castle.Village.Lots.Count(l => l.Building != null)} houses   ·   seed {castle.Seed}";
        if (title > 0)
        {
            Say(_hud.Width / 2, _hud.Height - 78, castle.Name, _title, title, TextAlign.Center);
            Say(_hud.Width / 2, _hud.Height - 34, facts, _label, title, TextAlign.Center);
        }
        if (small > 0)
        {
            Say(18, 14, castle.Name, _name, small);
            Say(18, 33, facts, _label, small * .8f);
            string task = game.CrownedAt > 0 ? "The crown is yours" : game.Next < game.Held.Count ? $"Find the {KeyName(game.Next)} key" : "Take the crown";
            Say(18, _hud.Height - 32, task, _name, small);
            for (int i = 0; i < game.Held.Count; i++)
            {
                var color = View.KeyColors[i];
                float x = _hud.Width - 34 - 20 * (game.Held.Count - 1 - i);
                Key(x, 16, game.Held[i] ? color with { W = small } : Ink with { W = .4f * small });
            }
            Say(_hud.Width - 18, _hud.Height - 28, game.ByHand ? "Stand still and the knight goes on alone" : "WASD  walk   ·   SPACE  new castle", _label, small * .8f, TextAlign.Right);
        }
        _hud.AppendTo(scene);
    }

    public static string KeyName(int key) => key switch { 0 => "golden", 1 => "blue", _ => "red" };

    private void Key(float x, float y, Vector4 color)
    {
        _hud.Ring(new(x + 5, y + 5), 4.2f, 2, color);
        _hud.Fill(new(x + 4, y + 9, 2, 11), color);
        _hud.Fill(new(x + 6, y + 14, 3, 2), color);
        _hud.Fill(new(x + 6, y + 18, 4, 2), color);
    }

    private void Say(float x, float y, string text, TextStyle style, float strength, TextAlign align = TextAlign.Left)
    {
        const float width = 500;
        float left = align switch { TextAlign.Center => x - width / 2, TextAlign.Right => x - width, _ => x };
        _hud.Text(left + .8f, y + .9f, text, style with { Align = align, Color = Shade with { W = Shade.W * strength } }, width);
        _hud.Text(left, y, text, style with { Align = align, Color = Ink with { W = strength } }, width);
    }
}
