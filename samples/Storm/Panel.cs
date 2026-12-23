using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Speed, hull and controls, and on demand a drawing of how the boat floats: its hull from the side and from behind, with the water where it is.</summary>
internal sealed class Panel
{
    private static readonly Vector4 Ink = new(.92f, .95f, .96f, 1), Soft = new(.72f, .8f, .84f, .8f), Shade = new(.02f, .045f, .06f, .72f), Sea = new(.16f, .5f, .62f, .55f),
        Line = new(.55f, .9f, 1, 1), Hull = new(.78f, .2f, .12f, 1), Warm = new(1, .72f, .3f, 1);
    // The outline of Harbour.Hull from the side and across its middle.
    private static readonly Vector2[] Side = [new(7.1f, 2.15f), new(4.6f, 1.7f), new(0, 1.2f), new(-6.6f, 1.3f), new(-6.45f, .1f), new(-6.1f, -1.15f), new(0, -1.6f), new(3.7f, -1.45f), new(6.1f, -.5f)];
    private static readonly Vector2[] Across = [new(2.25f, 1.2f), new(2.15f, .1f), new(.95f, -1.6f), new(-.95f, -1.6f), new(-2.15f, .1f), new(-2.25f, 1.2f)];
    private readonly Hud _hud = new(480, 270);

    public void Draw(Scene scene, ProjectGame game, float aspect, float blend)
    {
        _hud.Begin(aspect);
        float bottom = _hud.Height - 14;
        var speed = game.Body(game.Boat).Velocity;
        float knots = new Vector2(speed.X, speed.Z).Length() * 1.944f;
        _hud.Text(14, bottom - 21, $"{knots:0} KN", Ink, 2);
        _hud.Text(14, bottom, "HULL", Soft);
        _hud.Meter(new(42, bottom, 70, 6), game.HullLeft / 100, new(0, 0, 0, .5f), game.HullLeft > 40 ? Ink : Warm);
        _hud.Text(_hud.Width - 14, bottom, game.Struck < 0 ? "WASD STEER   F BUOYANCY" : "R REPEAT THE STRIKE", Soft, 1, TextAlign.Right);
        if (game.Home) _hud.Text(_hud.Width / 2, 40, "HOME", Ink, 3, TextAlign.Center);
        if (game.Gauge) Float(game, blend);
        _hud.AppendTo(scene);
    }

    private void Float(ProjectGame game, float blend)
    {
        const float wide = 176, high = 142, scale = 9.5f;
        float left = _hud.Width - wide - 14, top = 14;
        _hud.Panel(new(left, top, wide, high), new(Shade, Radius: 5));
        var pose = game.Pose(game.Boat, blend);
        var frame = ProjectGame.Frame(pose.Rotation);
        var bow = Vector3.Normalize(frame.Bow with { Y = 0 });
        var side = new Vector3(-bow.Z, 0, bow.X);
        _hud.Text(left + 9, top + 8, "FROM THE SIDE", Soft);
        Section(new(left + 9, top + 18, wide - 18, 46), Side, frame.Bow.Y, bow, scale);
        _hud.Text(left + 9, top + 71, "FROM ASTERN", Soft);
        Section(new(left + 9, top + 81, 74, 52), Across, frame.Side.Y, side, 12.5f);

        var trim = game.Trim;
        float x = left + 94, y = top + 73;
        void Row(string name, string value)
        {
            _hud.Text(x, y, name, Soft);
            _hud.Text(left + wide - 9, y, value, Ink, 1, TextAlign.Right);
            y += 12.5f;
        }
        Row("UNDER", $"{game.Submerged * 100:0}%");
        Row("HEEL", $"{Round(trim.Heel) + 0f:0}");
        Row("PITCH", $"{Round(trim.Pitch) + 0f:0}");
        Row("DRAFT", $"{Max(trim.Draft, 0):0.0} M");
        Row("WAVE", $"{Round(trim.Wave, 1) + 0f:0.0} M");

        // The outline turned by the slope of its axis, and the surface along that axis at the same scale.
        void Section(HudRect area, Vector2[] outline, float slope, Vector3 axis, float size)
        {
            _hud.PushClip(area);
            var middle = new Vector2(area.X + area.Width / 2, area.Y + area.Height * .5f);
            float level = Sqrt(Max(1 - slope * slope, 0));
            Vector2 Screen(float along, float height) => middle + new Vector2(along, -height) * size;
            _hud.Polygon([.. outline.Select(p => Screen(p.X * level - p.Y * slope, p.X * slope + p.Y * level))], Hull);
            const int steps = 24;
            Span<Vector2> water = stackalloc Vector2[steps + 3];
            float reach = area.Width / 2 / size + .2f;
            for (int i = 0; i <= steps; i++)
            {
                float along = reach * (2f * i / steps - 1);
                var at = pose.Position + axis * along;
                float height = game.Water.Sample(at.X, at.Z, out var here) ? here.Height - pose.Position.Y : 0;
                water[i] = Screen(along, Math.Clamp(height, -6, 6));
            }
            water[steps + 1] = new(area.X + area.Width + 9, area.Y + 200);
            water[steps + 2] = new(area.X - 9, area.Y + 200);
            _hud.Polygon(water, Sea);
            _hud.Polyline(water[..(steps + 1)], 1.2f, Line);
            _hud.PopClip();
        }
    }
}
