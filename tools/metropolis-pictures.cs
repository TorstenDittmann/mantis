#:package SkiaSharp@3.116.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.116.1
#:property AllowUnsafeBlocks=true
// Makes the town's pictures: packed wall scans, the rooms behind the windows, and every sign, poster and billboard.
//   dotnet run tools/metropolis-pictures.cs -- CACHE ASSETS [walls|rooms|signs|towers]...
// CACHE keeps the downloads: scans and panoramas from Poly Haven and ambientCG (CC0), typefaces in fonts/ and the articles
// that samples/Metropolis/Art/props.py has rendered in articles/.
using System.IO.Compression;
using System.Text.Json;
using SkiaSharp;

string cache = args[0], assets = args[1];
bool Want(string part) => args.Length == 2 || args.Contains(part);
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
Directory.CreateDirectory(assets);
if (Want("walls")) await Walls();
if (Want("rooms")) await Rooms();
if (Want("towers")) await Towers();
if (Want("signs")) Signs();

async Task<byte[]> Fetch(string url, string name)
{
    var path = Path.Combine(cache, "pictures", name);
    if (File.Exists(path)) return File.ReadAllBytes(path);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    var data = await http.GetByteArrayAsync(url);
    File.WriteAllBytes(path, data);
    return data;
}

SKBitmap Decode(byte[] data, int width, int height)
{
    using var full = SKBitmap.Decode(data);
    using var rgba = full.Copy(SKColorType.Rgba8888);
    return rgba.Resize(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
}

void Save(SKBitmap picture, string name, int quality)
{
    using var data = picture.Encode(SKEncodedImageFormat.Jpeg, quality);
    File.WriteAllBytes(Path.Combine(assets, name + ".jpg"), data.ToArray());
    Console.WriteLine($"{name} {picture.Width}x{picture.Height} {data.Size / 1024} KB");
}

// The color of a scan in one picture. Its normal in red and green and its roughness in blue of a second one.
async Task Walls()
{
    (string Name, string Scan, int Size)[] walls =
    [
        ("tile-white", "long_white_tiles", 1024), ("tile-dark", "rectangular_facade_tiles", 1024), ("granite", "granite_tile_03", 1024), ("concrete", "concrete_wall_006", 1024),
        ("plaster", "painted_plaster_wall", 1024), ("tile-red", "exterior_wall_cladding_02", 1024), ("panel", "concrete_tile_facade", 1024), ("shutter", "painted_metal_shutter", 1024),
        ("corrugated", "corrugated_iron_02", 1024), ("bitumen", "bitumen", 1024), ("asphalt", "asphalt_02", 2048), ("paving", "concrete_pavement_02", 2048),
    ];
    await Parallel.ForEachAsync(walls, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (w, _) =>
    {
        using var list = JsonDocument.Parse(await Fetch($"https://api.polyhaven.com/files/{w.Scan}", w.Scan + ".json"));
        async Task<SKBitmap> Map(string map) => Decode(await Fetch(list.RootElement.GetProperty(map).GetProperty("2k").GetProperty("jpg").GetProperty("url").GetString()!, $"{w.Scan}-{map}.jpg"), w.Size, w.Size);
        using var color = await Map("Diffuse");
        using var normal = await Map("nor_gl");
        using var rough = await Map("Rough");
        Span<byte> n = normal.GetPixelSpan2(), r = rough.GetPixelSpan2();
        for (int i = 0; i < n.Length; i += 4) n[i + 2] = r[i];
        Save(color, w.Name, 84);
        Save(normal, w.Name + "-detail", 86);
    });
}

// Sixteen panoramas in two columns. Shops and bars first, then homes and offices.
async Task Rooms()
{
    string[] rooms = ["comfy_cafe", "warm_bar", "phone_shop", "decor_shop", "witsand_woolshop", "cowboy_town_saloon", "warm_restaurant_night", "gym_01",
        "poly_haven_studio", "hotel_room", "lythwood_room", "billiard_hall", "reading_room", "yoga_room", "anniversary_lounge", "newman_lobby"];
    using var sheet = new SKBitmap(new SKImageInfo(2048, 4096, SKColorType.Rgba8888, SKAlphaType.Opaque));
    using var canvas = new SKCanvas(sheet);
    for (int i = 0; i < rooms.Length; i++)
    {
        using var list = JsonDocument.Parse(await Fetch($"https://api.polyhaven.com/files/{rooms[i]}", rooms[i] + ".json"));
        using var room = Decode(await Fetch(list.RootElement.GetProperty("tonemapped").GetProperty("url").GetString()!, rooms[i] + ".jpg"), 1024, 512);
        canvas.DrawBitmap(room, i % 2 * 1024, i / 2 * 512);
    }
    canvas.Flush();
    Save(sheet, "rooms", 86);
}

// Four office fronts for the far shore: by day, and what shines at night with the same places.
async Task Towers()
{
    string[] fronts = ["Facade018B", "Facade020B", "Facade021B", "Facade025B"];
    const int size = 1024;
    using var day = new SKBitmap(new SKImageInfo(size * 2, size * 2, SKColorType.Rgba8888, SKAlphaType.Opaque));
    using var night = day.Copy();
    using (SKCanvas a = new(day), b = new(night))
        for (int i = 0; i < 4; i++)
        {
            var data = await Fetch($"https://ambientcg.com/get?file={fronts[i]}_1K-JPG.zip", fronts[i] + ".zip");
            using var zip = new ZipArchive(new MemoryStream(data));
            SKBitmap Entry(string end)
            {
                using var from = zip.Entries.First(e => e.Name.EndsWith(end)).Open();
                using var copy = new MemoryStream();
                from.CopyTo(copy);
                return Decode(copy.ToArray(), size, size);
            }
            using var color = Entry("_Color.jpg");
            using var shine = Entry("_Emission.jpg");
            a.DrawBitmap(color, i % 2 * size, i / 2 * size);
            b.DrawBitmap(shine, i % 2 * size, i / 2 * size);
        }
    Save(day, "towers", 84);
    Save(night, "towers-night", 84);
}

void Signs()
{
    const int size = 4096;
    using var sheet = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Opaque));
    using var c = new SKCanvas(sheet);
    c.Clear(new SKColor(20, 20, 22));
    var random = new Random(12);
    var faces = Directory.GetFiles(Path.Combine(cache, "fonts"), "*.ttf").ToDictionary(p => Path.GetFileNameWithoutExtension(p)!, p => SKTypeface.FromFile(p));
    var articles = Directory.GetFiles(Path.Combine(cache, "articles"), "*.png").ToDictionary(p => Path.GetFileNameWithoutExtension(p)!, p => SKImage.FromEncodedData(p));
    SKImage View(string name) => SKImage.FromEncodedData(Path.Combine(cache, "pictures", name + ".jpg"));

    string[] heavy = ["DelaGothicOne", "NotoSansJP-Black", "RocknRollOne", "ReggaeOne", "MochiyPopOne", "PottaOne"], fine = ["ShipporiMincho-ExtraBold", "YujiSyuku", "KaiseiDecol-Bold", "ZenKakuGothicNew-Bold", "YuseiMagic"];
    string[] latin = ["BebasNeue", "Anton", "Righteous", "Oswald-600", "PlayfairDisplay-800"], script = ["Pacifico", "Lobster", "KaushanScript"];
    // Ground, letters, second color.
    (uint Ground, uint Text, uint Third)[] schemes =
    [
        (0xffc8141e, 0xffffffff, 0xffffd23c), (0xfff4f0e4, 0xffb01018, 0xff222222), (0xff10357c, 0xffffffff, 0xffffe04a), (0xfff6c21c, 0xff1a1a1a, 0xffc81414), (0xff0c6b46, 0xfffdf6dc, 0xfff2b632),
        (0xff18181a, 0xfff4ead2, 0xffd8a24a), (0xffffffff, 0xff0a58b4, 0xffe03030), (0xffe8641a, 0xffffffff, 0xff3a1406), (0xff5a1450, 0xffffd8f0, 0xffff5ab4), (0xfff3efe8, 0xff2a2624, 0xffa87b3c),
        (0xff0a8ca0, 0xffffffff, 0xfffff27a), (0xff3a2116, 0xffffe9c4, 0xffe2502c),
    ];
    (string Big, string Small, string Mark)[] shops =
    [
        ("月見ラーメン", "TSUKIMI RAMEN", "麺"), ("居酒屋 とり松", "YAKITORI  SAKE", "鳥"), ("北斗書店", "HOKUTO BOOKS", "本"), ("喫茶 マーブル", "COFFEE & CAKE SINCE 1968", "珈"), ("カラオケ スター館", "KARAOKE 24H", "歌"),
        ("さくら薬局", "PHARMACY", "薬"), ("寿司 汐風", "SUSHI SHIOKAZE", "鮨"), ("純喫茶 ルビー", "KISSATEN RUBY", "茶"), ("焼肉 大黒", "YAKINIKU DAIKOKU", "肉"), ("ひかり写真館", "PHOTO STUDIO HIKARI", "写"),
        ("花のみずき", "FLOWERS", "花"), ("鈴木文具店", "STATIONERY", "文"), ("メガネの青葉", "OPTICAL AOBA", "鏡"), ("宝くじ", "LOTTERY", "宝"), ("立ち食いそば 弥生", "SOBA UDON", "蕎"),
        ("クリーニング 白鳥", "DRY CLEANING", "洗"), ("中華 龍門飯店", "CHINESE DINING", "龍"), ("古着 ナナイロ", "VINTAGE CLOTHING", "着"), ("レコードの森", "RECORDS", "音"), ("たこ焼き まる福", "TAKOYAKI", "福"),
        ("お好み焼き なにわ", "OKONOMIYAKI", "浪"), ("不動産 みなと", "REAL ESTATE", "家"), ("ゲームセンター 銀河", "GAME CENTER GINGA", "遊"), ("天ぷら 川村", "TEMPURA KAWAMURA", "天"),
    ];
    (string Big, string Small)[] houses =
    [
        ("Café Lune", "coffee  pastry  wine"), ("NORTH LINE", "OUTDOOR SUPPLY"), ("Blue Harbor", "seafood & grill"), ("VERTIGO", "SKATE  MUSIC  WEAR"), ("Bakery Morgen", "bread from five a.m."), ("KIOSK 24", "OPEN ALL NIGHT"),
        ("Atelier Noé", "tailor & alterations"), ("PIXEL PARK", "ARCADE  PRIZES"), ("Oak & Iron", "furniture"), ("HOTEL AURORA", "FRONT DESK 4F"), ("Dr. Hana Dental", "3F  WALK-INS WELCOME"), ("MODE URBAN", "SHOES  BAGS"),
        ("Pasta Vento", "fresh pasta"), ("SOUND DEPOT", "GUITARS  SYNTHS  REPAIR"), ("Green Leaf Tea", "bubble tea"), ("CITY GYM", "FIRST WEEK FREE"),
    ];

    // Every sign stands in its own cell, with weather and uneven tubes behind it.
    void Cell(float x, float y, float w, float h, Action draw, float wear = 1, bool tubes = true)
    {
        c.Save();
        c.ClipRect(new SKRect(x, y, x + w, y + h));
        c.Translate(x, y);
        draw();
        using var paint = new SKPaint { IsAntialias = true };
        if (tubes)
        {
            // Fluorescent tubes shine through the middle and leave the edges darker.
            using var edge = SKShader.CreateLinearGradient(new(0, 0), w > h ? new(0, h) : new(w, 0), [new SKColor(0, 0, 0, 80), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 90)], [0, .28f, .7f, 1], SKShaderTileMode.Clamp);
            paint.Shader = edge;
            c.DrawRect(0, 0, w, h, paint);
            paint.Shader = null;
        }
        // Dust, runs and scratches.
        using var noise = SKShader.CreatePerlinNoiseFractalNoise(.03f, .022f, 5, random.Next(999));
        using var filter = SKColorFilter.CreateColorMatrix([0, 0, 0, 0, .06f, 0, 0, 0, 0, .05f, 0, 0, 0, 0, .04f, .7f * wear, 0, 0, 0, -.33f * wear]);
        paint.Shader = noise;
        paint.ColorFilter = filter;
        c.DrawRect(0, 0, w, h, paint);
        paint.Shader = null;
        paint.ColorFilter = null;
        for (int i = 0; i < w * h / 3800 * wear; i++)
        {
            paint.Color = new SKColor(25, 20, 14, (byte)random.Next(20, 110));
            float px = (float)random.NextDouble() * w, py = (float)random.NextDouble() * h, s = .5f + (float)random.NextDouble() * 1.6f;
            c.DrawCircle(px, py, s, paint);
            if (random.Next(9) == 0) c.DrawRect(px, py, s, 10 + random.Next(50), paint);
        }
        c.Restore();
    }
    SKFont Font(string face, float at) => new(faces[face], at) { Edging = SKFontEdging.Antialias, Subpixel = true };
    // Write a line as large as fits a box, centered.
    void Line(string text, string face, SKRect box, uint color, float glow = 0, float outline = 0, uint under = 0)
    {
        if (!faces[face].ContainsGlyphs(text)) face = "NotoSansJP-Black";
        // A tube cannot shine in a dark color.
        if (glow > 0 && Math.Max(Math.Max(color >> 16 & 255, color >> 8 & 255), color & 255) < 170) color = 0xffff7a3c;
        using var font = Font(face, 100);
        font.MeasureText(text, out var b);
        float scale = Math.Min(box.Width / b.Width, box.Height / b.Height);
        font.Size = 100 * scale;
        font.MeasureText(text, out b);
        float x = box.MidX - b.MidX, y = box.MidY - b.MidY;
        using var p = new SKPaint { IsAntialias = true, Color = new SKColor(color) };
        if (glow > 0)
        {
            using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, glow);
            using var halo = new SKPaint { IsAntialias = true, Color = new SKColor(color).WithAlpha(210), MaskFilter = blur, Style = SKPaintStyle.Stroke, StrokeWidth = glow * .8f };
            c.DrawText(text, x, y, font, halo);
            // A neon letter is a tube along its outline with a white core.
            p.Style = SKPaintStyle.Stroke;
            p.StrokeWidth = Math.Max(2.5f, box.Height * .035f);
            c.DrawText(text, x, y, font, p);
            p.Color = new SKColor(255, 250, 240);
            p.StrokeWidth *= .38f;
            c.DrawText(text, x, y, font, p);
            return;
        }
        if (outline > 0)
        {
            using var o = new SKPaint { IsAntialias = true, Color = new SKColor(under), Style = SKPaintStyle.Stroke, StrokeWidth = outline, StrokeJoin = SKStrokeJoin.Round };
            c.DrawText(text, x, y, font, o);
        }
        c.DrawText(text, x, y, font, p);
    }
    void Column(string text, string face, SKRect box, uint color, float glow = 0)
    {
        var letters = text.Where(l => l != ' ').ToArray();
        float step = box.Height / letters.Length, side = Math.Min(box.Width, step * .94f);
        for (int i = 0; i < letters.Length; i++)
        {
            float y = box.Top + step * (i + .5f);
            // The long vowel stands upright in a column.
            if (letters[i] == 'ー')
            {
                using var bar = new SKPaint { Color = new SKColor(color), IsAntialias = true, StrokeWidth = side * .13f, StrokeCap = SKStrokeCap.Round };
                c.DrawLine(box.MidX, y - side * .36f, box.MidX, y + side * .36f, bar);
            }
            else
            {
                // All letters have one size, so that small kana stay small.
                using var font = Font(face, 100);
                font.MeasureText(letters[i].ToString(), out var ink);
                float half = side * .0052f * Math.Max(ink.Width, 1), tall = side * .0052f * Math.Max(ink.Height, 1);
                Line(letters[i].ToString(), face, new(box.MidX - half, y - tall, box.MidX + half, y + tall), color, glow);
            }
        }
    }
    void Fill(uint color, float w, float h, uint? to = null)
    {
        using var p = new SKPaint { Color = new SKColor(color) };
        using var shade = to is { } t ? SKShader.CreateLinearGradient(new(0, 0), new(w, h), [new SKColor(color), new SKColor(t)], SKShaderTileMode.Clamp) : null;
        p.Shader = shade;
        c.DrawRect(0, 0, w, h, p);
    }
    void Rect(float x, float y, float w, float h, uint color, float round = 0)
    {
        using var p = new SKPaint { Color = new SKColor(color), IsAntialias = true };
        c.DrawRoundRect(x, y, w, h, round, round, p);
    }
    void Disc(float x, float y, float r, uint color)
    {
        using var p = new SKPaint { Color = new SKColor(color), IsAntialias = true };
        c.DrawCircle(x, y, r, p);
    }
    void Photo(SKImage image, SKRect from, SKRect to, byte alpha = 255)
    {
        using var p = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, alpha) };
        c.DrawImage(image, from, to, new SKSamplingOptions(SKCubicResampler.Mitchell), p);
    }
    void Article(string name, float x, float y, float s)
    {
        using var blur = SKImageFilter.CreateDropShadow(s * .02f, s * .04f, s * .035f, s * .035f, new SKColor(0, 0, 0, 130));
        using var p = new SKPaint { IsAntialias = true, ImageFilter = blur };
        var i = articles[name];
        c.DrawImage(i, new SKRect(0, 0, i.Width, i.Height), SKRect.Create(x, y, s, s), new SKSamplingOptions(SKCubicResampler.Mitchell), p);
    }

    // Boards over the shops, 1024 x 160.
    for (int k = 0; k < 40; k++)
    {
        const float w = 1024, h = 160;
        var s = schemes[(k * 5 + 1) % schemes.Length];
        Cell(k % 4 * w, k / 4 * h, w, h, () =>
        {
            if (k < 24)
            {
                var shop = shops[k];
                string face = (k % 3 == 1 ? fine : heavy)[k % (k % 3 == 1 ? fine.Length : heavy.Length)];
                if (k % 6 == 4)
                {
                    // Neon on a black board.
                    Fill(0xff0b0a0e, w, h);
                    Line(shop.Big, face, new(90, 26, 700, 134), s.Third, 9);
                    Line(shop.Small, "Righteous", new(740, 60, 985, 100), 0xff6fe8ff, 5);
                    return;
                }
                Fill(s.Ground, w, h);
                if (k % 4 == 0) for (int i = 0; i < 40; i++) if (i % 2 == 0) Rect(i * 27, 0, 27, 14, s.Third);
                if (k % 4 == 2) { Rect(0, h - 18, w, 18, s.Third); Rect(0, 0, w, 8, s.Third); }
                Disc(92, 82, 58, s.Text);
                Line(shop.Mark, face, new(54, 44, 130, 120), s.Ground);
                Line(shop.Big, face, new(178, 26, 724, 134), s.Text);
                Rect(752, 38, 4, 86, s.Third);
                Line(shop.Small, latin[k % latin.Length], new(778, 42, 992, 92), s.Text);
                Line(k % 2 == 0 ? "営業中 11:00 - 24:00" : "TEL 03-5550-01" + (10 + k), "NotoSansJP-Medium", new(778, 104, 992, 126), s.Third);
            }
            else
            {
                var house = houses[k - 24];
                bool cursive = char.IsLower(house.Big[1]);
                bool dark = k % 3 != 0;
                Fill(dark ? 0xff141416 : 0xfff2eee6, w, h);
                uint ink = dark ? (k % 3 == 1 ? 0xfffff4dc : s.Third) : 0xff201c1a;
                if (dark && k % 2 == 0) Line(house.Big, cursive ? script[k % 3] : latin[k % 4], new(180, 18, 844, 112), ink, 7);
                else Line(house.Big, cursive ? script[k % 3] : latin[k % 4], new(180, 20, 844, 108), ink);
                Line(house.Small, "Oswald-600", new(300, 122, 724, 144), dark ? 0xffc9c2b4 : 0xff6a5f55);
            }
        }, k < 24 ? .8f : .5f);
    }
    // Upright signs, 160 x 640.
    string[] tall = ["居酒屋とり松", "カラオケ", "ラーメン", "寿司汐風", "喫茶ルビー", "焼肉大黒", "ホテル", "マッサージ", "歯科医院", "麻雀", "古書買取", "質屋", "ダーツバー", "薬局", "漫画喫茶", "英会話", "占い", "酒場", "美容室", "カレー", "ビリヤード", "写真館", "餃子", "囲碁将棋", "銭湯"];
    for (int k = 0; k < 50; k++)
    {
        const float w = 160, h = 640;
        var s = schemes[(k * 7 + 3) % schemes.Length];
        Cell(k % 25 * w, 1600 + k / 25 * h, w, h, () =>
        {
            if (k < 25)
            {
                string text = tall[k], face = (k % 4 == 3 ? fine : heavy)[k % (k % 4 == 3 ? fine.Length : heavy.Length)];
                if (k % 5 == 2)
                {
                    Fill(0xff0c0a10, w, h);
                    using var frame = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = new SKColor(0xff5ff0e0), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 5) };
                    c.DrawRoundRect(12, 12, w - 24, h - 24, 18, 18, frame);
                    Column(text, face, new(34, 40, 126, 600), s.Third, 8);
                    return;
                }
                Fill(s.Ground, w, h);
                Rect(0, 0, w, 92, s.Text);
                Line((1 + k % 7) + "F", "Anton", new(36, 20, 124, 74), s.Ground);
                Column(text, face, new(26, 112, 134, 618), s.Text);
            }
            else
            {
                var house = houses[(k - 25) % houses.Length];
                bool dark = k % 2 == 0;
                uint bright = s.Third is 0xff222222 or 0xff3a1406 ? 0xffff7a3c : s.Third;
                Fill(dark ? 0xff101014 : s.Ground, w, h);
                c.Save();
                c.Translate(w, 0);
                c.RotateDegrees(90);
                bool cursive = char.IsLower(house.Big[1]);
                Line(house.Big, cursive ? script[k % 3] : latin[k % 4], new(130, 30, h - 30, w - 34), dark ? s.Third : s.Text, dark ? 7 : 0);
                c.Restore();
                Disc(w / 2, 66, 44, dark ? bright : s.Text);
                Line("→←↑↓"[k % 4].ToString(), "NotoSansJP-Black", new(56, 42, 104, 90), dark ? 0xff101014 : s.Ground);
            }
        });
    }
    // Posters, 288 x 384.
    string[] wares = ["croissant", "carrot_cake", "strawberry_chocolate_cake", "digital_wrist_watch", "Camera_01", "gamepad", "boombox", "modern_arm_chair_01", "tea_set_01", "food_lychee_01", "potted_plant_04", "round_spectacles", "vintage_suitcase", "classic_laptop"];
    (string, string)[] said = [("焼きたて", "¥240"), ("新発売", "CARROT CAKE"), ("季節のケーキ", "¥580"), ("ON TIME", "2 YEAR WARRANTY"), ("中古カメラ", "買取・販売"), ("対戦大会", "SAT 19:00"), ("MIXTAPE", "LIVE 21:00"), ("SIT WELL", "SALE 30%"), ("お茶の時間", "2F"), ("旬の果物", "本日入荷"), ("GROW", "PLANTS & POTS"), ("メガネ", "¥6,900～"), ("旅に出よう", "TRAVEL DESK"), ("修理 即日", "PC REPAIR")];
    (uint, uint, uint)[] tints = [(0xfff7dfae, 0xffe8a24a, 0xff4a2008), (0xffd9ead2, 0xff7ab48a, 0xff143a22), (0xfff6c8d2, 0xffd8506e, 0xff4a0a1c), (0xff20242c, 0xff4a5a78, 0xffffffff), (0xffe8e2d6, 0xffa89878, 0xff1c1814), (0xff2a1a5c, 0xffb03cc8, 0xffffffff), (0xffffd23c, 0xffff6a28, 0xff20100a)];
    for (int k = 0; k < 14; k++)
    {
        const float w = 288, h = 384;
        var (from, to, ink) = tints[k % tints.Length];
        Cell(k * w, 2880, w, h, () =>
        {
            Fill(from, w, h, to);
            Disc(w * (.3f + .4f * (k % 2)), h * .55f, 118, new SKColor(ink).WithAlpha(26) is var soft ? (uint)soft : 0);
            Article(wares[k], 24, 96, 240);
            Line(said[k].Item1, k % 2 == 0 ? heavy[k % heavy.Length] : "DelaGothicOne", new(20, 22, w - 20, 92), ink);
            Line(said[k].Item2, "Anton", new(60, h - 52, w - 60, h - 20), ink);
        }, .5f, false);
    }
    // Billboards and screens, 1024 x 416.
    for (int k = 0; k < 8; k++)
    {
        const float w = 1024, h = 416;
        Cell(k % 4 * w, 3264 + k / 4 * h, w, h, () =>
        {
            switch (k)
            {
                case 0:
                    Fill(0xff0a1440, w, h, 0xffd02878);
                    for (int i = 0; i < 9; i++) Disc(700 + 30 * i, 208, 190 - 18 * i, i % 2 == 0 ? 0xffff4a8c : 0xff2a1468);
                    Article("boombox", 610, 26, 370);
                    Line("LOUD CITY", "Anton", new(50, 60, 590, 230), 0xffffffff);
                    Line("音楽フェス 12.31", "DelaGothicOne", new(50, 270, 560, 350), 0xffffe04a);
                    break;
                case 1:
                    Fill(0xfff6ead8, w, h, 0xffe6b98a);
                    Article("strawberry_chocolate_cake", 520, -40, 500);
                    Line("あまい夜を", "ShipporiMincho-ExtraBold", new(50, 70, 540, 210), 0xff5a1a14);
                    Line("PÂTISSERIE ÉTOILE", "PlayfairDisplay-800", new(54, 260, 500, 310), 0xff8a4a2a);
                    break;
                case 2:
                    using (var room = View("lythwood_room")) Photo(room, new(900, 330, 1700, 655), new(0, 0, w, h));
                    Fill(0x50100a08, w, h);
                    Line("おかえり。", "KaiseiDecol-Bold", new(60, 110, 520, 240), 0xffffffff);
                    Line("NEW HOMES AT THE HARBOR", "Oswald-600", new(60, 290, 560, 332), 0xffffe9c4);
                    break;
                case 3:
                    Fill(0xff05070c, w, h, 0xff1c2c44);
                    Article("digital_wrist_watch", 560, -30, 470);
                    Line("EVERY SECOND", "Oswald-600", new(56, 90, 560, 170), 0xffffffff);
                    Line("時を、まとう。", "ZenKakuGothicNew-Bold", new(56, 220, 520, 300), 0xffc8d8f0);
                    break;
                case 4:
                    Fill(0xff20d0c0, w, h, 0xff1a48d0);
                    for (int i = 0; i < 14; i++) Rect(560 + i * 34, 208 - 12 * (i * 7 % 13), 20, 24 * (i * 7 % 13) + 8, 0xffffffff, 10);
                    Line("聴く、未来。", "DelaGothicOne", new(50, 100, 530, 220), 0xffffffff);
                    Line("SOUND DEPOT 5F", "BebasNeue", new(54, 270, 460, 330), 0xff08204a);
                    break;
                case 5:
                    Fill(0xfffff0f4, w, h, 0xffff8ab0);
                    Article("tea_set_01", 540, -30, 480);
                    Line("ほっと、ひと息。", "MochiyPopOne", new(48, 100, 560, 200), 0xffb01850);
                    Line("GREEN LEAF TEA", "Righteous", new(54, 260, 470, 310), 0xff2a7a4a);
                    break;
                case 6:
                    Fill(0xffffc814, w, h, 0xffff5a14);
                    Article("Camera_01", 580, -20, 450);
                    Line("LOOK UP", "Anton", new(56, 60, 540, 240), 0xff1a0c04);
                    Line("ひかり写真館 スクランブル前", "NotoSansJP-Black", new(56, 290, 560, 336), 0xff1a0c04);
                    break;
                default:
                    Fill(0xff101010, w, h, 0xff3a3a40);
                    Article("modern_arm_chair_01", 560, -10, 430);
                    Line("Oak & Iron", "PlayfairDisplay-800", new(56, 90, 540, 210), 0xfff4ead2);
                    Line("家具と暮らす", "ShipporiMincho-ExtraBold", new(56, 260, 420, 320), 0xffd8a24a);
                    break;
            }
        }, .35f, false);
    }
    c.Flush();
    Save(sheet, "signs", 87);
}

static class Pixels
{
    public static unsafe Span<byte> GetPixelSpan2(this SKBitmap bitmap) => new((void*)bitmap.GetPixels(), bitmap.ByteCount);
}
