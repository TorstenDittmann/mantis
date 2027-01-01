using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Draws the mine from its state alone.</summary>
internal sealed class View(Assets assets)
{
    private static readonly Vector3 Fire = new(1, .62f, .30f), Teal = new(.25f, .8f, .72f);
    private static readonly Vector4 Ink = new(1, .93f, .76f, 1), Shade = new(.05f, .04f, .09f, 1);
    private readonly Canvas2D _canvas = new(new PixelView(320, 180)) { Background = new(.047f, .039f, .086f, 1) };
    private readonly SpriteSheet _keeper = assets.Sheet("keeper"), _things = assets.Sheet("things");
    private List<Vector2>? _mushrooms;

    public Scene Draw(Mine mine, Vector2 camera, OutputSize output, double ticks, float blend)
    {
        var c = _canvas;
        var map = mine.Art.Map;
        float time = (float)(ticks / 60);
        // Every brazier warms the whole mine a little.
        float warm = mine.Lit / 6f;
        c.Ambient = new(.19f + .07f * warm, .2f + .05f * warm, .34f + .02f * warm);
        c.Begin(output.Width, output.Height, camera);
        // A wide window sees more of the mine, but not past its edge.
        var half = Vector2.Min(c.Visible, map.PixelSize) / 2;
        c.Begin(output.Width, output.Height, Vector2.Clamp(camera, half, map.PixelSize - half));
        c.CastShadows(mine.Solid);
        var gate = Vector2.Lerp(mine.GateBefore, mine.Gate, blend);
        c.CastShadow(gate + new Vector2(-5, -24), gate + new Vector2(5, -24), gate + new Vector2(5, 24), gate + new Vector2(-5, 24));
        var crate = Vector2.Lerp(mine.CrateBefore.Position, mine.Crate.Position, blend);
        var turn = mine.Crate.Rotation;
        c.CastShadow(crate + turn.Apply(new(-6, -6)), crate + turn.Apply(new(6, -6)), crate + turn.Apply(new(6, 6)), crate + turn.Apply(new(-6, 6)));
        var feet = mine.Returned ? mine.Keeper.Feet : Vector2.Lerp(mine.KeeperBefore, mine.Keeper.DrawnFeet, blend);
        var hand = Grip(mine, feet);
        Lights(mine, hand, time);

        c.Draw(mine.Art, map.Layer("far"), ticks);
        Dust(time);
        c.Draw(mine.Art, map.Layer("back"), ticks);
        Signs(map, feet, mine.Played);
        Door(mine);
        Sprite("gate", gate + new Vector2(0, 24));
        c.Draw(mine.Art, map.Layer("ground"), ticks);
        // The part of the gate in the rock is out of sight.
        Sprite(mine.PlateDown ? "pressed" : "plate", mine.Plate);
        foreach (var lift in mine.Lifts)
        {
            var at = Vector2.Lerp(lift.Before, lift.At, blend) + new Vector2(0, 3.5f);
            if (lift == mine.Lifts[0])
                foreach (int side in stackalloc[] { -22, 22 })
                {
                    float x = at.X + side;
                    c.Fill(new(x, 48), new(1, at.Y - 54), new(.26f, .26f, .33f, 1));
                    for (float y = at.Y - 12; y >= 48; y -= 6)
                    {
                        c.Fill(new(x - 1, y), new(3, 4), Shade);
                        c.Fill(new(x - 1, y), new(1, 3), new(.43f, .42f, .49f, 1));
                        c.Fill(new(x + 1, y + 1), new(1, 3), new(.27f, .27f, .32f, 1));
                    }
                }
            Sprite("lift", at);
        }
        for (int i = 0; i < mine.Braziers.Count; i++)
        {
            var brazier = mine.Braziers[i];
            Sprite("brazier", brazier.At);
            if (brazier.Since >= 0) Glow("flame", brazier.At + new Vector2(0, -14), ticks + i * 17);
        }
        for (int i = 0; i < mine.Embers.Count; i++)
            if (mine.Embers[i].Since < 0) Glow("cinder", mine.Embers[i].At + new Vector2(0, -MathF.Round(1.5f + 1.5f * MathF.Sin(time * 2.4f + i))), ticks + i * 9);
        // The crate turns around its middle, 7 pixels above the pivot of its picture.
        c.Draw(_things, Picture("crate", 0), crate + turn.Apply(new(0, 7)), new() { Rotation = turn });
        Keeper(mine, feet, hand, ticks);
        Glooms(mine, blend, ticks);
        Motes(mine, blend);
        c.Draw(mine.Art, map.Layer("front"), ticks);
        Overlay(mine, output, (float)ticks);
        return new Scene { Canvas = c };
    }

    // Sparse ash in the distance. Use a slower parallax layer so it drifts behind the timber.
    private void Dust(float time)
    {
        var c = _canvas;
        c.World(new(.65f, .65f));
        var corner = c.Corner * .65f;
        for (int x = (int)corner.X / 40 - 1; x <= (corner.X + c.Visible.X) / 40 + 1; x++)
            for (int y = (int)corner.Y / 40; y <= (corner.Y + c.Visible.Y) / 40; y++)
            {
                float phase = SeededNoise.At(x, y, 1) * MathF.Tau;
                var at = new Vector2(40 * (x + SeededNoise.At(x, y, 2)) + 5 * MathF.Sin(time + phase),
                    40 * y + 20 + 18 * MathF.Sin(.4f * time + phase));
                c.Fill(at, Vector2.One, new(.83f, .77f, .69f, .2f + .12f * MathF.Sin(1.5f * time + phase)));
            }
        c.World();
    }

    private void Lights(Mine mine, Vector2 hand, float time)
    {
        float flicker = 1 + .035f * MathF.Sin(time * 11) + .025f * MathF.Sin(time * 27 + 1);
        if (mine.Left == 0 && mine.Dying == 0)
        {
            float flare = mine.Flare / (float)Mine.FlareTicks;
            _canvas.Add(new Light2D(hand + new Vector2(0, -11), mine.Reach * flicker, Fire) { Energy = (mine.Flame > 0 ? 1.5f : .5f) + flare, Size = 4, Reach = 14 });
        }
        for (int i = 0; i < mine.Braziers.Count; i++)
        {
            var brazier = mine.Braziers[i];
            if (brazier.Since < 0) continue;
            float age = MathF.Min(1, (mine.Tick - brazier.Since + 1) / 24f), beat = 1 + .04f * MathF.Sin(time * 9 + i * 2) + .02f * MathF.Sin(time * 23 + i);
            _canvas.Add(new Light2D(brazier.At + new Vector2(0, -22), (118 + 60 * MathF.Max(0, 1 - (mine.Tick - brazier.Since) / 40f)) * age * beat, Fire) { Energy = 1.35f, Size = 6, Reach = 14 });
        }
        foreach (var ember in mine.Embers)
            if (ember.Since < 0) _canvas.Add(new Light2D(ember.At + new Vector2(0, -7), 26, new(1, .5f, .22f)) { Energy = .75f, Shadows = false });
        foreach (var at in _mushrooms ??= Mushrooms(mine.Art.Map))
            _canvas.Add(new Light2D(at, 34, Teal) { Energy = .5f + .08f * MathF.Sin(time * 1.3f + at.X), Shadows = false });
        if (mine.DoorOpen) _canvas.Add(new Light2D(mine.Door + new Vector2(0, -22), 130, new(1, .85f, .6f)) { Energy = 1.2f, Size = 14 });
    }

    private static List<Vector2> Mushrooms(TileMap map)
    {
        var found = new List<Vector2>();
        var layer = map.Tiles("front");
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (layer[x, y] is { IsEmpty: false } tile && map.SetOf(tile.Id) is { } set && set.ClassOf(tile.Id - set.First) == "mushroom")
                    found.Add(layer.PositionOf(x, y) + new Vector2(8, 10));
        return found;
    }

    // The picture of a clip that repeats without an owner, such as a flame.
    private int Picture(string name, double ticks)
    {
        var clip = _things.Clips[name];
        double at = ticks * 1000 / 60 % clip.Milliseconds;
        foreach (var frame in clip.Frames)
            if ((at -= frame.Milliseconds) < 0) return frame.Picture;
        return clip.Frames[0].Picture;
    }

    private void Sprite(string name, Vector2 at) => _canvas.Draw(_things, Picture(name, 0), at);

    private void Glow(string name, Vector2 at, double ticks) => _canvas.Draw(_things, Picture(name, ticks), at, new() { Lit = 0 });

    private void Door(Mine mine)
    {
        Sprite(mine.DoorOpen ? "open" : "door", mine.Door);
        if (mine.DoorOpen) return;
        for (int i = 0; i < mine.Lit; i++)
            _canvas.Fill(mine.Door + new Vector2(-15 + i * 5 + (i > 2 ? 1 : 0), -22), new(3, 3), new(1, .75f, .3f, 1), lit: 0);
    }

    private void Signs(TileMap map, Vector2 feet, int played)
    {
        if (played < 45) return;
        foreach (var sign in map.ObjectsOf("sign"))
        {
            string text = sign.Properties.Text("text");
            float near = Math.Clamp(1.6f - MathF.Abs(sign.Position.X - feet.X) / 80 - MathF.Abs(sign.Position.Y - feet.Y) / 160, 0, 1);
            // Fade the whole line before it crosses the lamp meter or leaves the view.
            var at = sign.Position - _canvas.Corner;
            float horizontal = MathF.Min(at.X, _canvas.Visible.X - at.X) - text.Length * 3;
            float vertical = MathF.Min(at.Y - 28, _canvas.Visible.Y - 5 - at.Y);
            near *= Math.Clamp(MathF.Min(horizontal, vertical) / 8, 0, 1);
            if (near > 0) Words(text, sign.Position, Ink with { W = MathF.Sqrt(near) * .95f }, 1);
        }
    }

    private void Words(string text, Vector2 middle, Vector4 color, int scale)
    {
        var at = middle - new Vector2(text.Length * 6 - 1, 7) * scale / 2;
        at = new(MathF.Round(at.X), MathF.Round(at.Y));
        _canvas.Text(text, at + new Vector2(0, scale), Shade with { W = color.W }, scale, lit: 0);
        _canvas.Text(text, at, color, scale, lit: 0);
    }

    // Match the one-pixel bob in the keeper's run and the two-pixel crouch on landing.
    private static Vector2 Grip(Mine mine, Vector2 feet)
    {
        var frame = mine.Sprite.State;
        int down = frame.Clip switch
        {
            "idle" => frame.Index % 2,
            "run" => frame.Index % 3 == 1 ? 1 : 0,
            "land" => 2 - frame.Index,
            _ => 0
        };
        return feet + new Vector2(mine.FacesLeft ? -8 : 8, -7 + down);
    }

    private void Keeper(Mine mine, Vector2 feet, Vector2 hand, double ticks)
    {
        if (mine.Left > 24 || mine.Dying > 20) return;
        float fade = mine.Left > 0 ? 1 - mine.Left / 24f : 1;
        _canvas.Draw(_things, Picture("stick", 0), hand, new() { Lit = .5f, Tint = new(1, 1, 1, fade) });
        _canvas.Draw(_keeper, mine.Sprite.Picture, feet, new() { FlipX = mine.FacesLeft, Tint = new(1, 1, 1, fade), Lit = .35f, Flash = mine.Dying > 0 ? 1 - mine.Dying / 20f : 0 });
        // Extend the cuff to keep the flame clear of the face through a run or a drop.
        _canvas.Fill(hand + new Vector2(mine.FacesLeft ? 2 : -5, -2), new(3, 2), new(.61f, .22f, .16f, fade), lit: .35f);
        // The fingers wrap in front of the shaft, with one bright pixel for the thumb.
        _canvas.Fill(hand - new Vector2(2, 2), new(4, 2), new(.73f, .43f, .27f, fade), lit: .35f);
        _canvas.Fill(hand + new Vector2(mine.FacesLeft ? 0 : -1, -3), Vector2.One, new(.97f, .73f, .43f, fade), lit: .35f);
        if (mine.Flame <= 0 || mine.Dying > 0) return;
        float size = .55f + .45f * mine.Flame + .8f * mine.Flare / Mine.FlareTicks;
        // Running leans the flame back.
        var lean = Rotation2D.FromDegrees(Math.Clamp(-mine.Keeper.Velocity.X * .18f, -14, 14));
        _canvas.Draw(_things, Picture("torch", ticks), hand + new Vector2(0, -8), new() { Lit = 0, Scale = new(size, size), Rotation = lean, Tint = new(1, 1, 1, fade) });
    }

    private void Glooms(Mine mine, float blend, double ticks)
    {
        for (int i = 0; i < mine.Glooms.Count; i++)
        {
            var gloom = mine.Glooms[i];
            var at = Vector2.Lerp(gloom.Before, gloom.At, blend) + new Vector2(0, MathF.Round(2 * MathF.Sin((float)ticks * .05f + i * 2)));
            var way = mine.Keeper.Center - gloom.At;
            float far = way.Length(), near = Math.Clamp(1.5f - far / 130, 0, 1);
            _canvas.Draw(_things, Picture("gloom", ticks + i * 11), at + new Vector2(0, 12), new() { Tint = new(1, 1, 1, .55f + .4f * near) });
            // Eyes that watch the keeper, and shut from time to time.
            if (((int)ticks + i * 53) % 190 < 7) continue;
            var look = far > 1 ? new Vector2(MathF.Round(way.X / far * 2), MathF.Round(way.Y / far)) : default;
            bool wide = gloom.Scared > 0;
            foreach (int side in stackalloc[] { -4, 2 })
                _canvas.Fill(at + look + new Vector2(side, wide ? -4 : -3), new(2, wide ? 4 : 2), new Vector4(.72f, .82f, 1, .35f + .65f * near), lit: 0);
        }
    }

    private void Motes(Mine mine, float blend)
    {
        foreach (var mote in mine.Motes)
        {
            var at = Vector2.Lerp(mote.Before, mote.At, blend);
            float left = 1 - mote.Age / (float)mote.Life;
            if (mote.Dust) _canvas.Fill(at, new(left > .5f ? 2 : 1, left > .5f ? 2 : 1), new(.55f, .47f, .56f, left));
            else _canvas.Fill(at, Vector2.One, left > .6f ? new(1, .88f, .5f, 1) : left > .3f ? new(1, .56f, .2f, 1) : new(.8f, .25f, .15f, left * 3), lit: 0);
        }
    }

    private void Overlay(Mine mine, OutputSize output, float ticks)
    {
        var c = _canvas;
        c.Screen();
        var size = c.Visible;
        // The flame and what the keeper has found.
        c.Fill(new(8, 8), new(62, 7), Shade);
        c.Fill(new(9, 9), new(60, 5), new(.2f, .16f, .26f, 1));
        float low = mine.Flame < .3f ? .7f + .3f * MathF.Sin(ticks * .15f) : 0;
        float wide = MathF.Ceiling(60 * mine.Flame);
        c.Fill(new(9, 9), new(wide, 5), new(1 - .14f * low, .56f - .31f * low, .2f, 1));
        c.Fill(new(9, 9), new(wide, 2), new(1, .8f - .35f * low, .36f, 1));
        if (wide > 0) c.Fill(new(8 + wide, 9), new(1, 5), Ink);
        for (int i = 0; i < mine.Braziers.Count; i++)
        {
            var bowl = new Vector2(9 + i * 11, 22);
            c.Fill(bowl, new(5, 2), Shade);
            c.Fill(bowl + new Vector2(-1, -1), new(7, 1), new(.63f, .46f, .34f, 1));
            c.Fill(bowl + new Vector2(1, 0), new(3, 1), new(.42f, .32f, .37f, 1));
            if (i >= mine.Lit) continue;
            c.Fill(bowl + new Vector2(0, -3), new(5, 2), new(1, .45f, .12f, 1));
            c.Fill(bowl + new Vector2(1, -4), new(3, 3), new(1, .72f, .24f, 1));
            c.Fill(bowl + new Vector2(2, -5), new(1, 4), Ink);
        }
        string found = $"{mine.Cinders}/{mine.Embers.Count}";
        c.Draw(_things, Picture("cinder", 0), new(size.X - 12 - found.Length * 6 - 4, 18));
        c.Text(found, new(size.X - 8 - found.Length * 6, 9), Ink);

        var middle = new Vector2(MathF.Floor(size.X / 2), MathF.Floor(size.Y / 2));
        if (mine.Left > 0)
        {
            float dark = Math.Clamp((mine.Left - 20) / 50f, 0, 1);
            c.Fill(default, size + Vector2.One, Shade with { W = dark });
            if (mine.Left <= 60) return;
            float show = Math.Clamp((mine.Left - 60) / 30f, 0, 1);
            Words("THE MINE BURNS AGAIN", middle + new Vector2(0, -22), new(1, .75f, .36f, show), 2);
            int seconds = mine.Played / 60;
            Words($"{seconds / 60}:{seconds % 60:00}   {mine.Cinders} OF {mine.Embers.Count} CINDERS   {mine.Deaths} FALLS", middle + new Vector2(0, 6), Ink with { W = show }, 1);
            return;
        }
        if (mine.Played < 45)
        {
            float show = Math.Clamp(MathF.Min(ticks / 20, (45 - mine.Played) / 40f), 0, 1);
            // Fade the mine under the lettering so a cinder cannot shine through the controls.
            for (int y = -75; y < -9; y += 3)
            {
                float weight = Math.Clamp(Math.Min(y + 75, -9 - y) / 12f, 0, 1);
                c.Fill(new(0, middle.Y + y), new(size.X + 1, 3), Shade with { W = weight * show * .86f });
            }
            Words("EMBERDEEP", middle + new Vector2(0, -52), new(1, .75f, .36f, show), 3);
            Words("LIGHT SIX BRAZIERS BEFORE YOUR TORCH DIES", middle + new Vector2(0, -32), Ink with { W = show }, 1);
            Words("A D OR ARROWS TO MOVE", middle + new Vector2(0, -20), Ink with { W = show * .85f }, 1);
        }
        // Black closes over a fall and opens at the last brazier.
        if (mine.Dying > 26) c.Fill(default, size + Vector2.One, Shade with { W = Math.Clamp((mine.Dying - 26) / 18f, 0, 1) });
    }
}
