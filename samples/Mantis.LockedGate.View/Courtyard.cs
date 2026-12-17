namespace Mantis.LockedGate.View;

internal sealed partial class PixelArt
{
    private void DrawIsland()
    {
        // Main floor occupies [16,240) x [16,176). The rock hangs below the play area.
        Rect(16, 16, 224, 160, Ink);
        for (int i = 0; i < 28; i++)
        {
            int x = 16 + i * 8;
            int depth = _random.Next(10, 28);
            Rect(x + 1, 172, 6, depth + 3, 0x12132d);
            Rect(x, 172, 8, depth, 0x1d1c39);
            Rect(x, 174, 5, depth - 5, 0x373055);
            Rect(x + 1, 174, 2, depth - 7, 0x4f456d);
        }

        for (int r = 0; r < GateMap.Height; r++)
            for (int c = 0; c < GateMap.Width; c++)
                if (GateMap.TileAt(c, r) != '#')
                    Floor(16 + c * 32, 16 + r * 32);

        // Stone threshold with small copper running rails.
        int gateX = 32 + GateMap.Gate.X * 32;
        for (int i = -1; i <= 1; i++)
            Rect(gateX - 1 + i * 5, 80, 2, 32, 0x8b5455);
        for (int r = 0; r < GateMap.Height; r++)
            for (int c = 0; c < GateMap.Width; c++)
            {
                int x = 16 + c * 32, y = 16 + r * 32;
                if (GateMap.TileAt(c, r) == 'E')
                    Portal(x + 16, y + 16);
                if (GateMap.TileAt(c, r) != '#')
                    continue;
                Wall(x, y, c, r);
                if (c is 0 or 6 && r is 0 or 4)
                    Lantern(x + 16, y + 7);
            }
    }

    private void Floor(int x, int y)
    {
        int stone = Mix(0x574c73, 0x77668d, _random.NextSingle());
        Rect(x, y, 31, 31, 0x332d50);
        Rect(x + 1, y + 1, 30, 29, 0x9480a2);
        Rect(x + 1, y + 2, 29, 28, stone);
        Rect(x + 1, y + 2, 4, 28, Mix(stone, 0x454068, .5f));
        for (int i = 0; i < 14; i++)
        {
            int ix = x + _random.Next(3, 27);
            int iy = y + _random.Next(3, 29);
            Rect(ix, iy, _random.Next(1, 4), 1, Mix(stone, i % 2 == 0 ? 0xb595b2 : 0x302944, .35f));
        }
        for (int n = 0; n < 7; n++)
        {
            int height = _random.Next(1, 4);
            Rect(x + 28 - n, y + 29 - height, 2, height, 0x3c5369);
        }
    }

    private void Wall(int x, int y, int c, int r)
    {
        Rect(x, y - 8, 32, 40, 0x181733);
        for (int i = 0; i < 2; i++)
        {
            Rect(x + 1 + i * 16, y + 18, 15, 12, 0x3c3358);
            Rect(x + 2 + i * 16, y + 20, 11, 9, 0x54446a);
        }
        Rect(x, y + 21, 31, 3, 0x2d284b);
        Rect(x + 1, y - 9, 30, 31, 0x81779e);
        Rect(x, y - 7, 32, 26, 0x413655);
        Rect(x + 1, y - 7, 29, 27, 0x675a84);
        Rect(x + 3, y - 6, 25, 23, 0x8b7da2);
        Rect(x + 5, y - 4, 21, 19, 0x736489);
        for (int i = 0; i < 7; i++)
            Rect(x + _random.Next(6, 24), y + _random.Next(-3, 14), 2, 1, i % 2 == 0 ? 0x8a7796 : 0x5f5377);
        for (int n = 0; n < 7; n++)
            Rect(x + 3 + n, y + 14 - n, 2, 2, 0x493f64);

        bool overgrown = r == 0 || c is 0 or 6;
        for (int i = 0; i < (overgrown ? 29 : 13); i++)
        {
            int sx = x + _random.Next(1, 31), sy = y + _random.Next(-9, overgrown ? 15 : 2);
            int size = _random.Next(2, 6);
            Oval(sx, sy + 3, size, 3, 0x214052);
            Oval(sx, sy + 1, size, 3, 0x26665f);
            Rect(sx - 1, sy - 1, size, 2, 0x439573);
            if (i % 4 == 0)
                Rect(sx, sy - 2, 2, 2, i % 8 == 0 ? 0xff9399 : 0xc1dd76);
        }

        if (r == 4)
            for (int n = 0; n < 4; n++)
            {
                int sx = x + _random.Next(2, 30);
                int h = _random.Next(9, 36);
                Rect(sx, y + 21, 1, h, 0x277460);
                for (int j = 0; j < h; j += 4)
                    Rect(sx + (j % 8 == 0 ? -2 : 1), y + 21 + j, 2, 3, j < 13 ? 0x499771 : 0x24605b);
            }
    }

    private void Lantern(int x, int y)
    {
        Oval(x, y + 5, 10, 4, Ink, 140);
        Rect(x - 6, y, 12, 7, Ink);
        Rect(x - 5, y + 1, 10, 4, 0x934f45);
        Rect(x - 6, y - 11, 12, 13, Ink);
        Rect(x - 4, y - 10, 8, 10, 0xff8e33);
        Rect(x - 2, y - 9, 4, 7, Shine);
        Rect(x - 7, y - 13, 14, 3, Ink);
        Rect(x - 4, y - 15, 8, 2, Gold);
        Rect(x - 1, y - 18, 2, 3, Gold);
    }

    private void Portal(int x, int y)
    {
        Oval(x, y + 10, 19, 7, 0x372a54);
        Oval(x, y + 7, 17, 6, 0x278b88);
        Oval(x, y + 6, 13, 5, Mint);
        Oval(x, y - 5, 14, 18, Ink);
        Oval(x, y - 6, 13, 17, 0x687c90);
        Oval(x, y - 4, 11, 16, 0x244c61);
        Oval(x, y - 4, 9, 14, Mint);
        Oval(x, y - 4, 7, 12, 0x167470);
        Oval(x, y - 3, 5, 10, 0x134559);
        for (int i = 0; i < 5; i++)
            Rect(x - 2 + Math.Abs(2 - i), y - 6 + i, 5 - 2 * Math.Abs(2 - i), 1, 0xe6ffb8);
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 3; i++)
            {
                Rect(x + side * 13 - 3, y + i * 6 - 10, 7, 5, 0x637787);
                Rect(x + side * 13 - 3, y + i * 6 - 10, 7, 1, 0x9ba7ab);
            }
    }
}
