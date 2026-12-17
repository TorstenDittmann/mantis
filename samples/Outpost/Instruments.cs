using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private sealed partial class Station
    {
        private readonly Hud _hud = new(298, 320);

        private void Overlay(Scene scene, float aspect)
        {
            _hud.Begin(aspect);
            var g = _game;
            float h = _hud.Height, w = _hud.Width;
            const int mint = 0x2bdad1, white = 0xeff3f5, gold = 0xffdf45, dark = 0x06111b;
            string objective = g._extracted ? "RESCUE COMPLETE" : g._opened == 0 ? "OPEN THE GATE" :
                g._pickup == 0 ? "TAKE SUPPLIES" : "REACH HELIPAD";
            Vector3 target = g._opened == 0 ? new(0, 1.61f, GateZ) : g._pickup == 0 ? Case : Pad;
            float distance = Vector3.Distance(g._feet, target with { Y = 0 });
            Rect(11, 11, 124, 29, dark, .91f);
            Rect(11, 11, 2, 29, mint);
            Text(20, 17, "RESCUE 07", mint);
            Text(20, 28, objective, white);
            if (!g._extracted)
            {
                string range = $"{(int)Ceiling(distance)} M";
                _hud.Text(128, 28, range, Color(gold), align: TextAlign.Right);
            }

            string status = g._crouch ? "CROUCH" : g._sprint && g.Speed > .1f ? "SPRINT" :
                Abs(g._lean) > .01f ? "LEAN" : "CUTTER";
            Rect(w - 87, 11, 76, 18, dark, .9f);
            Text(w - 81, 16, status, white);
            for (int i = 0; i < 5; i++)
                Rect(w - 41 + i * 5, 16, 3, 7, g.Tick - g._fired >= i ? mint : dark);

            if (!g._extracted)
            {
                var clip = Vector4.Transform(new Vector4(target.X, target.Y + .94f, target.Z, 1), scene.ViewProjection);
                float tx = clip.X / Max(.01f, clip.W), ty = clip.Y / Max(.01f, clip.W);
                if (clip.W <= 0) tx = clip.X >= 0 ? 1 : -1;
                float x = Math.Clamp(w * (.5f + .5f * tx), 12, w - 12);
                float y = Math.Clamp(h * (.5f - .5f * ty), 54, h - 52);
                if ((g._opened != 0 || !g.FacingDoor()) && distance > .94f)
                {
                    Rect(x - 4, y - 2, 8, 4, dark);
                    Rect(x - 2, y - 4, 4, 8, dark);
                    Rect(x - 3, y - 1, 6, 2, gold);
                    Rect(x - 1, y - 3, 2, 6, gold);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Rect(w / 2 + side * 5 - 2, h / 2 - .61f, 4, 1.22f, dark);
                    Rect(w / 2 + side * 5 - 1.45f, h / 2 - .43f, 2.9f, .86f, white);
                }
                Rect(w / 2 - .66f, h / 2 - .66f, 1.32f, 1.32f, mint);
            }
            string hint = g._extracted ? "SUPPLIES DELIVERED" :
                g._opened == 0 && g.InReach ? g.FacingDoor() ? "F   OPEN GATE" : "FACE THE GATE" :
                g._opened == 0 && g.Tick - g._rejected < 50 ? "MOVE CLOSER" :
                g._pickup != 0 && g._feet.Z > RailZ && g._grounded ? "SPACE   JUMP" :
                g._pickup == 0 && g._opened != 0 && distance < 3.7f ? "WALK TO SUPPLIES" : "";
            if (hint != "")
            {
                float width = PixelFont.Measure(hint).X + 22;
                Rect((w - width) / 2, h * .62f, width, 22, dark, .94f);
                Rect((w - width) / 2, h * .62f, 2, 22, gold);
                _hud.Text(w / 2, h * .62f + 7, hint, Color(white), align: TextAlign.Center);
            }
            if (w >= 440)
            {
                const string controls = "WASD WALK  SHIFT RUN  C CROUCH  Q E LEAN  LMB CUT ICE";
                Rect(11, h - 29, PixelFont.Measure(controls).X + 13, 17, dark, .91f);
                Text(17, h - 24, controls, white);
            }
            _hud.AppendTo(scene);

            void Text(float x, float y, string line, int color) => _hud.Text(x, y, line, Color(color));
            void Rect(float x, float y, float width, float height, int color, float alpha = 1) =>
                _hud.Fill(new(x, y, width, height), Color(color, alpha));
        }

        private void Label(string line, float x, float y, float z, float size, int color) =>
            PixelFont.Runs(line, (col, row, run) =>
                Box(x + (col + 1 - line.Length * 3) * size, y + (3.5f - row - run / 2f) * size,
                    z, size, run * size, .04f, color));
    }
}
