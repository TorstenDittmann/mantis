using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private Crew? _crew;

    private void DrawActors(Scene scene, bool is3D, float aspect, float yaw) =>
        (_crew ??= new Crew(this)).Draw(scene, is3D, aspect);

    // All moving parts share three batches. The headless game never creates these.
    private sealed class Crew(ProjectGame game)
    {
        private const int Ink = 0x061529, Slate = 0x16324b, Ice = 0xebfcff, Cyan = 0x50fff1;
        private const int Red = 0xff485f, Gold = 0xffce53, Orange = 0xff872d;
        private static readonly Mesh Glow = new(Array.ConvertAll(Geometry.Cube.Vertices,
            v => v with { Normal = Vector3.Zero }), Geometry.Cube.Indices);
        private static readonly Mesh Quad = new(Array.ConvertAll<Vector3, Vertex>(
            [new(0, 0, 0), new(1, 0, 0), new(1, 1, 0), new(0, 1, 0)],
            v => new(v, Vector3.Zero, Vector4.One, Vector2.Zero)), [0, 1, 2, 0, 2, 3]);
        private readonly List<Instance> _models = [], _glow = [], _hud = [];
        private Matrix4x4 _local, _screen;
        private float Time => game.Tick / 60f;

        public void Draw(Scene scene, bool perspective, float aspect)
        {
            _models.Clear();
            _glow.Clear();
            _hud.Clear();
            Barricade();
            Objectives();
            Pulse();
            foreach (var guard in game.Guards)
            {
                bool stunned = game.Tick < guard.StunnedUntil;
                if (!stunned) Beam(guard);
                Figure(guard.X, guard.Y, guard.PreviousX, guard.PreviousY, guard.MovedAt,
                    guard.Facing, false, stunned);
            }
            var player = Figure(game.X, game.Y, game.PreviousX, game.PreviousY, game.MovedAt,
                game.Facing, true, false);
            Overlay(scene.ViewProjection, player, perspective, aspect);
            scene.Add(Geometry.Cube, _models.ToArray());
            scene.Add(Glow, _glow.ToArray());
            scene.Add(Quad, _hud.ToArray());
        }

        private static Vector4 Tint(int rgb, float alpha = 1) =>
            new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        private void Box(float x, float y, float z, float w, float h, float d, int rgb,
            float turn = 0, bool glow = false, float alpha = 1)
        {
            var transform = CreateScale(w, h, d) * CreateRotationY(turn) * CreateTranslation(x, y, z) * _local;
            (glow ? _glow : _models).Add(new(transform, Tint(rgb, alpha)));
        }

        // The legal sight cells come from the same grid query as detection. Box axes
        // are actor-local, with the nose pointing toward -Z before rotation.
        private void Beam(Guard guard)
        {
            var (dx, dy) = Directions[guard.Facing];
            _local = CreateRotationY(-guard.Facing * MathF.PI / 2) * CreateTranslation(guard.X, 0, guard.Y);
            for (int i = 1; i <= Sight && !game.Solid(guard.X + dx * i, guard.Y + dy * i); i++)
            {
                float scan = .5f + .5f * MathF.Cos(8 * Time - 1.5f * i);
                Box(0, .03f, -i, .83f, .008f, .97f, Red, glow: true,
                    alpha: guard.SeesPlayer ? .65f : .18f + scan * .13f);
                Box(0, .046f, -i, .055f, .01f, 1, Red, glow: true);
                Box(0, .052f, -i, .22f, .012f, .07f, guard.SeesPlayer ? Ice : Red, glow: true);
            }
        }

        private Vector3 Figure(int x, int z, int oldX, int oldZ, int movedAt, int facing, bool hero, bool stunned)
        {
            // A completed simulation stops ticking, including on the last move.
            float t = game.IsComplete ? 1 : Math.Clamp((game.Tick - movedAt) / 6f, 0, 1);
            float stride = MathF.Sin(t * MathF.PI);
            t = t * t * (3 - 2 * t);
            var pos = new Vector3(oldX + (x - oldX) * t, 0, oldZ + (z - oldZ) * t);
            _local = CreateRotationY(-facing * MathF.PI / 2) * CreateTranslation(pos);
            int coat = hero ? 0x28d4d3 : stunned ? 0x747693 : 0xfa3842;
            int trim = hero ? Cyan : stunned ? 0xabcfff : Red;
            int cap = hero ? game.Tick - game.HitTick < 10 ? Red : Ice : coat;
            Box(0, .061f, 0, .7f, .01f, .53f, Ink, glow: true, alpha: .56f);
            if (!stunned)
                for (int i = -1; i <= 1; i += 2)
                    Box(i * .085f, .078f, -.48f, .26f, .025f, .085f, trim, -i * .64f, true);

            // Boots, gloves, life jacket and breathing pack.
            float bounce = stunned ? -.1f : stride * .1f + .019f * MathF.Sin(Time * 4 + x);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(.145f * i, .16f + stride * .05f, -.03f + i * stride * .13f, .2f, .22f, .28f, Ink);
                Box(.309f * i, .43f + bounce, -.02f - i * stride * .1f, .16f, .24f, .23f, coat);
                Box(.309f * i, .33f + bounce, -.1f - i * stride * .1f, .17f, .15f, .2f, Slate);
                Box(.322f * i, .55f + bounce, -.02f - i * stride * .1f, .15f, .065f, .19f,
                    hero ? Orange : Gold);
            }
            Box(0, .43f + bounce, 0, .47f, .4f, .37f, coat);
            Box(0, .44f + bounce, .25f, .42f, .34f, .18f, hero && game.HasIntel ? Gold : Slate);
            Box(0, .6f + bounce, .302f, .29f, .04f, .08f, trim, glow: true);
            Box(0, .58f + bounce, -.02f, .5f, .12f, .46f, hero ? Orange : Ink);

            // Deep visor, reflective lens, oversized helmet with a top stripe.
            float head = .91f + bounce;
            Box(0, head, .015f, .57f, .44f, .51f, cap);
            Box(0, head, -.03f, .62f, .33f, .41f, cap);
            Box(0, head + .2f, .015f, .52f, .095f, .43f, cap);
            Box(0, head + .25f, .015f, .115f, .025f, .41f, hero ? 0x079fbe : 0x85213e);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(i * .323f, head, .015f, .079f, .24f, .17f, Ink);
                Box(i * .367f, head, .015f, .042f, .13f, .09f, trim, glow: true);
            }
            // Pitch the mask up so its glass remains visible from overhead.
            var body = _local;
            _local = CreateRotationX(.66f) * CreateTranslation(0, head + .065f, -.24f) * body;
            Box(0, 0, 0, .568f, .376f, .155f, hero ? 0xffad31 : 0x771632);
            Box(0, 0, -.083f, .51f, .29f, .074f, Ink);
            if (hero)
            {
                for (int i = -1; i <= 1; i += 2)
                    Box(.105f * i, .014f, -.13f, .083f, .14f, .022f, Cyan, glow: true);
                Box(-.18f, .09f, -.13f, .05f, .035f, .024f, Ice, glow: true);
            }
            else Box(0, .018f, -.13f, .4f, .064f, .024f, stunned ? Cyan : 0xffae60, glow: true);
            _local = body;
            if (stunned)
                for (int i = 0; i < 4; i++)
                {
                    float a = Time * 6 + i * MathF.PI / 2;
                    Box(.4f * MathF.Cos(a), 1.23f, .4f * MathF.Sin(a), .13f, .14f, .13f, Cyan, a, true);
                }
            return pos;
        }

        private void Barricade()
        {
            _local = CreateTranslation(8, 0, 8);
            if (!game.Breached)
            {
                for (int row = 0; row < 3; row++)
                    for (int col = 0; col < 2; col++)
                        Box(col * .46f - .23f, .155f + row * .25f, 0, .445f, .23f, .93f,
                            (row + col) % 2 == 0 ? 0x937d76 : 0x72616a);
                Box(0, .818f, 0, .5f, .12f, .98f, Ink);
                for (int i = -1; i <= 1; i++)
                    Box(0, .885f, i * .29f, .53f, .025f, .125f, Gold, .39f, true);
                return;
            }
            float p = Math.Clamp((game.Tick - game.BreachTick) / 34f, 0, 1);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f, radius = .1f + .34f * p;
                float y = .055f + (1 - p) * (.3f + (2 + i % 4) * p);
                Box(radius * MathF.Cos(a), y, radius * MathF.Sin(a), .135f, .1f, .16f,
                    i % 4 == 0 ? 0xfba231 : 0x81706a, a + p * 5);
            }
            Sparks(p, Orange);
        }

        private void Objectives()
        {
            _local = CreateTranslation(StartX, 0, StartY);
            int beacon = game.HasIntel ? Gold : Cyan;
            Box(0, .027f, 0, .93f, .01f, .93f, beacon, glow: true, alpha: .22f);
            for (int i = 0; i < 4; i++)
            {
                Box(.24f, .046f, .45f, .48f, .025f, .055f, beacon, glow: true);
                Box(.45f, .046f, .24f, .055f, .025f, .48f, beacon, glow: true);
                _local = CreateRotationY(MathF.PI / 2) * _local;
            }
            _local = CreateTranslation(GoalX, 0, GoalY);
            if (game.HasIntel)
            {
                Sparks((game.Tick - game.IntelTick) / 42f, Gold);
                return;
            }
            Box(0, .04f, 0, .96f, .02f, .96f, Gold, glow: true, alpha: .45f);
            float h = .36f + .07f * MathF.Sin(Time * 3);
            Box(0, h, 0, .71f, .43f, .46f, Gold, glow: true);
            for (int i = -1; i <= 1; i += 2)
                Box(.235f * i, h, 0, .075f, .456f, .48f, 0x543430);
            Box(0, h + .275f, 0, .28f, .12f, .085f, Ink);
            Box(0, h, .235f, .19f, .16f, .04f, Ice, glow: true);
        }

        private void Sparks(float p, int tint)
        {
            if (p >= 1) return;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * 2.4f;
                float d = p * (1 + i % 4 * .19f);
                Box(d * MathF.Cos(angle), .5f + 3 * p * (1 - p), d * MathF.Sin(angle),
                    .09f, .21f, .09f, i % 3 == 0 ? Ice : tint, angle, true, 1 - p);
            }
        }

        private void Pulse()
        {
            int age = game.Tick - game.PulseTick;
            if (age >= 38) return;
            _local = CreateTranslation(game.PulseX, 0, game.PulseY);
            for (int x = -PulseRadius; x <= PulseRadius; x++)
                for (int z = -PulseRadius; z <= PulseRadius; z++)
                {
                    int d = Math.Abs(x) + Math.Abs(z);
                    float t = (age - 5 * d) / 23f;
                    if (d > PulseRadius || t < 0 || t >= 1 || game.Solid(game.PulseX + x, game.PulseY + z)) continue;
                    Box(x, .1f, z, .92f, .015f, .92f, Cyan, glow: true, alpha: .56f * (1 - t));
                    Box(x, .14f + .75f * t, z, .1f, .23f, .1f, Ice, glow: true, alpha: 1 - t);
                }
        }

        private void Overlay(Matrix4x4 view, Vector3 player, bool perspective, float aspect)
        {
            float h = MathF.Max(360, 360 / aspect), w = aspect * h;
            Invert(view, out var inverse);
            _screen = CreateScale(2 / w, -2 / h, 1) * CreateTranslation(-1, 1, 0) * inverse;

            // Pin objective and player indicators above the models in both camera modes.
            void Pointer(Vector3 world, int tint)
            {
                Vector3 point = Vector3.Transform(world, view);
                float x = (1 + point.X) * w * .5f, y = (1 - point.Y) * h * .5f;
                y += MathF.Sin(Time * 4) * 1.1f - (perspective ? 17 : 20);
                for (int i = 0; i < 5; i++)
                    Rect(x - 6 + i, y + i, 12 - 2 * i, 3, Ink);
                for (int i = 0; i < 4; i++)
                    Rect(x - 4 + i, y + i + 1, 8 - 2 * i, 1, tint);
            }

            if (!game.IsComplete)
            {
                Pointer(player + Vector3.UnitY, Cyan);
                if (!game.HasIntel && (game.X != GoalX || game.Y != GoalY))
                    Pointer(new(GoalX, .8f, GoalY), Gold);
                if (game.HasIntel)
                    Pointer(new(StartX, .15f, StartY), Gold);
            }
            foreach (var guard in game.Guards)
            {
                if (!guard.SeesPlayer || game.Tick < guard.StunnedUntil) continue;
                Vector3 spot = Vector3.Transform(new(guard.X, 1.2f, guard.Y), view);
                float x = (1 + spot.X) * w * .5f, y = (1 - spot.Y) * h * .5f - 14;
                Rect(x - 3, y - 2, 6, 13, Red);
                Rect(x - 1, y, 2, 6, Ice);
                Rect(x - 1, y + 7, 2, 2, Ice);
            }
            float hit = 1 - (game.Tick - game.HitTick) / 25f;
            if (hit > 0)
            {
                Rect(0, 0, w, h, Red, .17f * hit);
                Rect(0, 0, w, 3, Red, hit);
                Rect(0, h - 3, w, 3, Red, hit);
            }

            // Brass mission tag and diver health. Compact, fixed-height strips
            // leave the center of the board open at both screen orientations.
            Panel(11, 10, 97, 29, Cyan);
            Text(20, 15, "BREAKWATER", Ice, 1.32f);
            for (int i = 0; i < 3; i++)
            {
                float x = 20 + i * 12;
                int color = i < game.Health ? Red : Slate;
                Rect(x + 1, 28, 3, 1, color);
                Rect(x + 5, 28, 3, 1, color);
                for (int j = 0; j < 5; j++)
                    Rect(x + j, 29 + j, 9 - 2 * j, j == 0 ? 2 : 1.5f, color);
                if (i < game.Health) Rect(x + 1, 29, 2, 1, Ice);
            }
            for (int i = 0; i < 10; i++)
                Rect(59 + i * 4, 29, 3, 4, (game.Tick - game.PulseTick) * 10 >= (i + 1) * Cooldown ? Cyan : Slate);

            Panel(w - 116, 10, 105, 29, Gold);
            Rect(w - 109, 20, 13, 10, Gold);
            Rect(w - 105, 17, 5, 3, Gold);
            Rect(w - 104, 18, 3, 2, Ink);
            Rect(w - 106, 20, 1, 10, Ink);
            Rect(w - 100, 20, 1, 10, Ink);
            Text(w - 89, 16, "OBJECTIVE", Gold);
            Text(w - 89, 26, game.Victory ? "COMPLETE" : game.HasIntel ? "BACK TO DOCK" : "STEAL CASE", Ice);

            if (!game.IsComplete)
            {
                Panel(11, h - 30, 117, 20, Slate);
                Key(18, h - 25, "WASD");
                Text(51, h - 23, "MOVE", Ice);
                Key(82, h - 25, "V");
                Text(97, h - 23, "VIEW", Ice);
                string action = game.ContextAction;
                bool waiting = action == "PULSE" && game.Tick - game.PulseTick < Cooldown;
                int accent = action == "PULSE" ? Cyan : Gold;
                Panel(w - 119, h - 30, 108, 20, accent);
                Key(w - 112, h - 25, "SPACE");
                Text(w - 71, h - 23, waiting ? "CHARGING" : action, waiting ? 0x84adb9 : accent);
            }
            else
            {
                string verdict = game.Victory ? "CASE SECURED" : "DIVER LOST";
                int tone = game.Victory ? Gold : Red;
                Panel(w / 2 - 88, h / 2 - 22, 176, 44, tone);
                Text(w / 2 - verdict.Length * 6, h / 2 - 13, verdict, tone, 2);
                Text(w / 2 - 30, h / 2 + 7, "R  RESTART", Ice);
            }
        }

        private void Rect(float x, float y, float width, float height, int color, float opacity = 1)
        {
            // Keep successive 2D layers distinct in the depth buffer.
            float depth = .04f - _hud.Count * .00001f;
            var model = CreateScale(width, height, 1) * CreateTranslation(x, y, depth) * _screen;
            _hud.Add(new(model, Tint(color, opacity)));
        }

        private void Panel(float x, float y, float width, float height, int stripe)
        {
            Rect(x + 1, y + 2, width, height, 0x020817, .57f);
            Rect(x, y, width, height, Ink, .96f);
            Rect(x, y, width, 1, Slate);
            Rect(x, y, 2, height, stripe);
        }

        private void Key(float x, float y, string key)
        {
            Rect(x, y, key.Length * 6 + 4, 11, 0xacc9da);
            Text(x + 2.5f, y + 2, key, Ink);
        }

        // Uppercase 5x7 letterforms, one bit per pixel, low bit at the top.
        private static readonly byte[] Font =
        [
            126,9,9,9,126, 127,73,73,73,54, 62,65,65,65,34, 127,65,65,34,28,
            127,73,73,73,65, 127,9,9,9,1, 62,65,73,73,122, 127,8,8,8,127,
            65,65,127,65,65, 32,64,65,63,1, 127,8,20,34,65, 127,64,64,64,64,
            127,2,12,2,127, 127,4,8,16,127, 62,65,65,65,62, 127,9,9,9,6,
            62,65,81,33,94, 127,9,25,41,70, 38,73,73,73,50, 1,1,127,1,1,
            63,64,64,64,63, 31,32,64,32,31, 127,32,24,32,127, 99,20,8,20,99,
            7,8,112,8,7, 97,81,73,69,67
        ];

        private void Text(float x, float y, string line, int tint, float scale = 1)
        {
            foreach (char letter in line)
            {
                if (letter is >= 'A' and <= 'Z')
                    for (int c = 0; c < 5; c++)
                    {
                        int bits = Font[(letter - 'A') * 5 + c];
                        for (int row = 0; row < 7;)
                        {
                            if ((bits & 1 << row) == 0) { row++; continue; }
                            int start = row++;
                            while ((bits & 1 << row) != 0) row++;
                            Rect(x + c * scale, y + start * scale, scale, (row - start) * scale, tint);
                        }
                    }
                x += 6 * scale;
            }
        }
    }
}
