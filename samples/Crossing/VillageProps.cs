namespace MantisProject;

internal sealed partial class Village
{
    private void Shop(float width, int paint, int id)
    {
        string name = id switch
        {
            1 => "AUBERGE",
            2 => "CAFE",
            4 => "PAIN",
            9 => "CIDRE",
            _ => "HOTEL"
        };
        float w = width - .64f;
        Wood(0, 1.41f, .089f, w, 2.72f, .18f, paint);
        Door(0, paint, shop: true);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (w / 4 + .376f);
            float total = w / 2 - 1.11f;
            B(x, 1.42f, .196f, total + .17f, 1.81f, .129f, Oak);
            for (int i = -1; i <= 1; i++)
            {
                float pane = x + total * i / 3;
                B(pane, 1.44f, .265f, total / 3 - .04f, 1.64f, .035f, Tint(0x364449));
                B(pane, 2.03f, .278f, total / 3 - .04f, .45f, .044f, Tint(0x67716c));
                B(pane, .94f, .279f, .34f + Vary(.079f), .44f + Vary(.11f), .047f,
                    id == 4 ? Ochre : Tint(0x664932));
                if (i < 1)
                    Wood(pane + total / 6, 1.41f, .305f, .061f, 1.79f, .061f, Chalk);
            }
            Wood(x, 1.804f, .291f, total, .067f, .072f, Cream);
            Wood(x, .548f, .242f, total + .34f, .152f, .34f, paint);
            if (id != 2) Awning(x, 2.435f, .28f, total + .25f, .973f, paint);
        }
        Wood(0, 2.772f, .278f, w + .19f, .54f, .177f, paint);
        Wood(0, 3.076f, .29f, w + .26f, .101f, .37f, Coal);
        for (int i = -1; i <= 1; i += 2)
            B(0, 2.77f + i * .24f, .37f, w + .09f, .031f, .03f, Gold);
        Letters(name, 0, 2.77f, .377f, .064f, Cream);
        if (id is not (1 or 2 or 4)) return;
        using var sign = At(width * .353f * (id == 1 ? 1 : -1), 3.02f, .739f, Right);
        B(0, .702f, 0, 1.546f, .065f, .075f, Iron);
        B(.788f, .614f, 0, .095f, .855f, .076f, Iron);
        B(.395f, .477f, 0, .892f, .051f, .073f, Iron, roll: -.53f);
        B(0, .02f, 0, 1.29f, .843f, .144f, Coal);
        for (int i = -1; i <= 1; i += 2)
        {
            B(i * .4f, .579f, 0, .034f, .29f, .034f, Iron);
            B(0, .018f + .335f * i, 0, 1.18f, .043f, .164f, Gold);
            using var writing = At(0, 0, 0, i > 0 ? 0 : MathF.PI);
            Letters(id == 1 ? "HOTEL" : name, 0, .02f, .081f, .049f, Cream);
        }
    }

    // Raised wooden lettering, in local sign coordinates.
    private void Letters(string text, float x, float y, float z, float unit, int color)
    {
        float left = x - (text.Length * 2 - 1 + text.Count(c => c == 'M')) * unit;
        foreach (char c in text)
        {
            string glyph = c switch
            {
                'A' => "25755",
                'B' => "65656",
                'C' => "74447",
                'D' => "65556",
                'E' => "74647",
                'F' => "74644",
                'G' => "74557",
                'H' => "55755",
                'I' => "72227",
                'L' => "44447",
                'M' => "1000111011101011000110001",
                'N' => "57775",
                'O' => "75557",
                'P' => "75744",
                'R' => "75655",
                'T' => "72222",
                'U' => "55557",
                _ => "00000"
            };
            int cols = c == 'M' ? 5 : 3;
            for (int row = 0; row < 5; row++)
                for (int col = 0; col < cols; col++)
                    if (cols == 5 ? glyph[5 * row + col] == '1' : ((glyph[row] - '0') & (4 >> col)) != 0)
                        B(left + col * unit, y + (2 - row) * unit, z, unit, unit, .028f, color);
            left += unit * (cols + 1);
        }
    }

    private void Awning(float x, float y, float z, float width, float depth, int color)
    {
        int stripes = 2 * (int)(width * 1.71f) + 1;
        for (int i = 0; i < stripes; i++)
        {
            float slice = x + width * ((i + .5f) / stripes - .5f);
            int tint = i % 2 == 0 ? Tint(color) : Tint(Cream, 6);
            B(slice, y - .145f * depth, z + depth / 2, width / stripes, .042f, 1.045f * depth, tint, pitch: .29f);
            B(slice, y - .286f * depth - .084f, z + depth, width / stripes, .174f, .049f, tint);
            B(slice, y - .286f * depth - .18f, z + depth, .72f * width / stripes, .06f, .049f, tint);
        }
        for (int side = -1; side <= 1; side += 2)
            _s.Beam(new(x + side * width * .47f, y - depth * .88f, z),
                new(x + side * width * .47f, y - depth * .3f, z + depth), .042f, .042f, Iron);
    }

    private void Flowers(float x, float y, float z, float w)
    {
        B(x, y, z, w, .24f, .278f, 0x9e543a);
        B(x, y + .096f, z, w + .093f, .07f, .335f, 0xc47a57);
        int bloom = Pick(0xda563f, 0xd3495b);
        for (int i = 0; i < 12; i++)
        {
            float px = x + Vary(w * .48f), py = y + .188f + Vary(.08f);
            B(px, py, z + Vary(.124f), .168f, .139f, .131f, Tint(Moss, 25), Vary(1), mat: 1);
            if (i % 2 == 0) B(px, py + .112f, z + .063f, .093f, .092f, .093f, Tint(bloom, 14), mat: 1);
        }
    }

    private void Sconce(float x, float y)
    {
        B(x, y + .14f, .21f, .149f, .53f, .14f, Iron);
        B(x, y + .35f, .416f, .074f, .087f, .616f, Iron);
        Lantern(x, y, .653f);
    }

    private void Lantern(float x, float y, float z)
    {
        B(x, y, z, .232f, .358f, .232f, 0xffbf63, mat: 3);
        B(x, y - .218f, z, .274f, .092f, .274f, Iron);
        B(x, y + .19f, z, .384f, .086f, .384f, Iron);
        B(x, y + .257f, z, .272f, .077f, .272f, Iron);
        B(x, y + .338f, z, .125f, .153f, .125f, Iron);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                B(x + i * .122f, y, z + j * .122f, .031f, .377f, .031f, Iron);
    }

    private void StreetFurniture()
    {
        // Iron lamps either side of the market approach.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 5.35f;
            B(x, 1.49f, -24.8f, .129f, 3.16f, .129f, Iron);
            B(x, .38f, -24.8f, .277f, .769f, .277f, Iron);
            B(x, .117f, -24.8f, .459f, .26f, .459f, Iron);
            Lantern(x, 3.24f, -24.8f);
        }
        // Folding stalls along the edges of the square.
        for (int i = -1; i <= 1; i += 2)
        {
            using var stall = At(i * 9.6f, 0, -27.1f, -i * Right);
            Awning(0, 2.52f, -1.08f, 4.17f, 2.17f, i > 0 ? 0x9c4338 : Teal);
            for (int j = -1; j <= 1; j += 2)
            {
                Wood(j * 1.86f, 1.25f, -1, .111f, 2.57f, .111f, Walnut);
                Wood(j * 1.86f, .89f, 1, .111f, 1.93f, .111f, Walnut);
            }
            Wood(0, .797f, .43f, 4, .12f, 1.03f, Walnut);
            for (int j = -3; j <= 3; j++)
            {
                Wood(j * .52f, .42f, .818f, .5f, .78f, .08f, Tint(Walnut));
                int fruit = j % 2 == 0 ? 0xb33823 : Ochre;
                Wood(j * .52f, .92f, .44f, .47f, .176f, .83f, Tint(0xc18e57));
                for (int k = 0; k < 8; k++)
                    B(j * .52f + Vary(.186f), 1.05f + Vary(.042f), .41f + Vary(.34f), .12f, .11f, .13f,
                        Tint(fruit, 21), Vary(1));
            }
        }
        B(4.35f, 4.78f, -39.54f, .083f, 3.15f, .083f, Iron, pitch: .79f);
        B(4.35f, 5.95f, -38.38f, .175f, .175f, .175f, Gold);
        MarketAndCottages();
    }

    private void Bunting(float seconds)
    {
        using var pole = At(4.35f, 5.85f, -38.49f, pitch: .79f);
        // The hoist follows a diagonal pole; each strip shares endpoints with the next.
        float wave = seconds * MathF.Tau * 17 / 32;
        float Depth(float x) => .21f * x * MathF.Sin(wave - 3.4f * x) + .045f * x * MathF.Sin(7 * x + 2 * wave);
        for (int i = 0; i < 18; i++)
        {
            float x = .111f * i, a = Depth(x), b = Depth(x + .111f);
            int color = i < 6 ? 0x3f5582 : i < 12 ? 0xeae0c9 : 0xb7443e;
            B(x + .0555f, -.71f - x * .14f, (a + b) / 2, MathF.Sqrt(.111f * .111f + (b - a) * (b - a)) + .006f,
                1.39f, .038f, color, -MathF.Atan2(b - a, .111f));
        }
    }
}
