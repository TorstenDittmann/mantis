using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Opening;

namespace MantisProject.Homes;

/// <summary>
/// The market town. Its street comes in from the east and ends at the old maple. S runs along the street, from the maple toward the gate, and L across it,
/// to the south. Houses are drawn a few at a time, and by night with lamps behind their paper.
/// </summary>
internal static class Momiji
{
    // The road comes in with a slight bend. The street follows it.
    private static readonly Vector2 Way = Vector2.Normalize(new(89.46f, -20.7f));
    private static Place Place => Isle.Of("momiji");
    /// <summary>A point of the town on the land.</summary>
    public static Vector3 On(float s, float l, float up = 0) => Ground.On(Place.At + new Vector3(Way.X * s - Way.Y * (l - .3f), 0, Way.Y * s + Way.X * (l - .3f)), up);
    /// <summary>S and L of a point of the island.</summary>
    public static Vector2 Numbers(Vector3 p) { float x = p.X - Place.At.X, z = p.Z - Place.At.Z; return new(x * Way.X + z * Way.Y, -x * Way.Y + z * Way.X + .3f); }
    /// <summary>The turn of something whose front looks along the street to the gate (0), to the south (1), to the maple (2) or to the north (3).</summary>
    public static float Toward(float quarters) => (float)Math.Atan2(Way.X, Way.Y) - quarters * PI / 2;

    /// <summary>How far the fronts stand from the middle of the road. The channel lies before the northern ones.</summary>
    public const float Northern = 3.25f, Southern = 2.75f;
    private sealed record Lot(Townhouse House, Homestead At);
    private static Lot North(float s, Townhouse h) { h.Channel = true; return new(h, Stand(s, -Northern - h.Z, 1)); } private static Lot South(float s, Townhouse h) => new(h, Stand(s, Southern + h.Z, 3));
    private static Homestead Stand(float s, float l, float quarters) => new() { House = null!, At = On(s, l) with { Y = 0 }, Turn = Toward(quarters) };
    private static Lot[] Sturdy(Lot[] all) { foreach (var lot in all) lot.House.Sturdy = true; return all; }
    internal static readonly Homestead Forge = Stand(52.9f, Southern + 1.6f, 3);

    /// <summary>Who lives where. Each house is drawn by itself. Between the paper maker and the potter a passage leads to the fields, and someone stands in it.</summary>
    private static readonly Lazy<Lot[]> Rows = new(() => Sturdy(
    [
        North(51.7f, new(12, [Bars, Shop, Shop]) { Boards = Looks.Sootboard, Deep = 3, Trade = Trade.Pots }), North(44.7f, new(11, [Bars, Door, Bars]) { Opens = true, Wall = Looks.Lime, Tall = true }), North(36.8f, new(13, [Shop, Shop, Door, Bars]) { Opens = true, Curtain = Looks.Indigo, CurtainTint = new(1.2f), Mark = 1, Trade = Trade.Paper }),
        South(44.1f, new(22, [Shop, Shop, Shop, Door, Bars]) { Opens = true, Tall = true, Boards = Looks.Sootboard, Curtain = Looks.Indigo, Mark = 0, Trade = Trade.Dye }),
        North(26.2f, new(14, [Bars, Bars, Door, Wall]) { Opens = true, Boards = Looks.Sootboard }), North(15, new(15, [Bars, Shop, Shop, Door, Bars]) { Opens = true, Tall = true, Curtain = Looks.Persimmon, Mark = 2, Wall = Looks.Lime, Trade = Trade.Tea, Loft = true }),
        South(29.1f, new(24, [Bars, Door, Bars]) { Opens = true, Wall = Looks.Lime, Deep = 5 }), South(22.1f, new(23, [Shop, Door, Bars]) { Opens = true, Curtain = Looks.Plum, Mark = 3, Deep = 3, Trade = Trade.Combs }), South(14.2f, new(25, [Bars, Door, Bars, Bars]) { Opens = true, Room = true, Tall = true }),
        new Lot(new(31, [Bars, Bars, Shop, Door, Bars, Bars, Wall]) { Opens = true, Tall = true, Wall = Looks.Lime, Deep = 5, Worn = true, Awake = 4, Outline = Outline.Headman }, Stand(-19, 1.5f, 0)), new Lot(new(34, [Bars, Bars, Door]) { Opens = true, Room = true, Outline = Outline.Lamps }, Stand(-15, -13.5f, .35f)), new Lot(new(35, [Door, Bars, Bars]) { Opens = true, Room = true, Outline = Outline.Washing }, Stand(-14, 16.5f, -.35f)),
    ]));

    /// <summary>The teahouse, with the room above it that is yours.</summary>
    public static (Townhouse House, Homestead At) Tea { get { var lot = Rows.Value.First(l => l.House.Loft); return (lot.House, lot.At); } }

    internal static (Townhouse House, Homestead At) Lot_(int number) { var lot = Rows.Value.First(l => l.House.Seed == number); return (lot.House, lot.At); }

    /// <summary>Every window with bars toward the street: the number of its house, and its frame, with X along the front from its left post, Y up and Z out to the street. The paper is at Z .02, the bars at .13.</summary>
    internal static IEnumerable<(int House, Matrix4x4 At)> Windows => Rows.Value.SelectMany(l => Enumerable.Range(0, l.House.Front.Length).Where(i => l.House.Front[i] == Bars).Select(i => (l.House.Seed, Matrix4x4.CreateTranslation(-l.House.X + i * Townhouse.Ken, 0, l.House.Z) * l.At.Place)));

    /// <summary>The same for every door of two leaves. Its right leaf stands still, with the paper at Z -.032 behind its bars.</summary>
    internal static IEnumerable<(int House, Matrix4x4 At)> Leaves => Rows.Value.SelectMany(l => Enumerable.Range(0, l.House.Front.Length).Where(i => l.House.Front[i] == Door).Select(i => (l.House.Seed, Matrix4x4.CreateTranslation(-l.House.X + i * Townhouse.Ken, 0, l.House.Z) * l.At.Place)));

    private sealed class Row
    {
        public readonly Vector3 Middle; private readonly House _near, _mid, _far, _farDay, _day, _night, _nightFar; public readonly Action<Maker> Shade;
        public Row(Lot lot)
        {
            Middle = lot.At.On(0, 0, 0); var h = lot.House; Number = h.Seed; Room = h.Room; float round = Sqrt(h.X * h.X + h.Z * h.Z) + 1; Round = round; var at = lot.At.Place * Matrix4x4.CreateTranslation(-Middle); int name = h.Seed;
            Draft<(Maker Shell, Maker Fine, Maker Day, Maker Night)> Build(bool coarse, bool plain = false) => new(() => { Maker shell = new() { At = at, Across = plain }, fine = new() { At = at, Across = plain }, day = new() { At = at }, night = new() { At = at }; h.Coarse = coarse; h.Build(shell, fine, day, night); if (coarse) return (shell, new(), day, night); Dress.House(h, shell, fine); if (h.Worn) Dress.Accounts(fine, -h.X + 2 * Townhouse.Ken, h.Z); return (shell, fine, day, night); });
            var near = Build(false); var mid = Build(false, true); var far = Build(true); House Of(string part, Func<(Maker Shell, Maker Fine)> from) => new($"house-{part}-{name}", (shell, fine, _) => { var (a, b) = from(); shell.Take(a); fine.Take(b); }, round) { Throws = false };
            if (h.Opens)
            {
                int bay = Array.IndexOf(h.Front, Door); _seed = name; _bay = Matrix4x4.CreateTranslation(-h.X + bay * Townhouse.Ken, 0, h.Z) * at; _hinge = Vector3.TransformNormal(Vector3.UnitX, at); _gap = lot.At.On(-h.X + bay * Townhouse.Ken + .16f, 0, h.Z); _fact = "door." + name;
                Draft<(Maker Shell, Maker Day, Maker Night)> leaf = new(() => { Maker shell = new() { At = at }, day = new() { At = at }, night = new() { At = at }; h.Coarse = false; h.Leaf(shell, day, night, bay, 0); return (shell, day, night); });
                _leaf = Of("leaf", () => (leaf.Value.Shell, new())); _leafDay = Of("leaf-day", () => { var m = new Maker(); m.Take(leaf.Value.Shell); m.Take(leaf.Value.Day); return (m, new()); }); _leafNight = Of("leaf-night", () => (leaf.Value.Night, new())); _hall = Of("hall", () => { var m = new Maker { At = at }; Behind.Hall(m, -h.X + bay * Townhouse.Ken, h.Z); return (m, new()); }); if (name is 31 or 23 or 22 or 15) _sitter = Of("sitter", () => { var m = new Maker { At = at }; h.Sitter(m, bay); return (m, new()); }); _behind = Of("behind", () => { var m = new Maker { At = at }; Behind.Shape(m, -h.X + bay * Townhouse.Ken, h.Z, h.Seed); return (m, new()); });
            }
            _near = Of("near", () => (near.Value.Shell, near.Value.Fine)); _mid = Of("mid", () => { var m = new Maker(); m.Take(mid.Value.Shell); m.Take(mid.Value.Fine); return (m, new()); }); _far = Of("far", () => (far.Value.Shell, new())); _farDay = Of("far-day", () => { var m = new Maker(); m.Take(far.Value.Shell); m.Take(far.Value.Day); return (m, new()); });  _day = Of("day", () => (near.Value.Day, new())); _night = Of("night", () => (near.Value.Night, new())); _nightFar = Of("night-far", () => (far.Value.Night, new())); /* The street has a copy for each distance already, so each of them needs only one form. */ _near.Joined = float.PositiveInfinity; _mid.From = 8; _mid.Joined = _far.Joined = _farDay.Joined = _day.Joined = _night.Joined = _nightFar.Joined = 0; Shade = m => { m.At = lot.At.Place * Matrix4x4.CreateTranslation(-Zero); h.Shade(m); };
            foreach (var part in (House?[])[_leaf, _leafDay]) part?.Joined = round + 8;
        }
        private readonly float Round; private readonly House? _sitter, _leaf, _leafDay, _leafNight, _behind, _hall; private readonly Matrix4x4 _bay; private readonly Vector3 _hinge, _gap; private readonly string _fact = ""; private float _open, _seen; private int _seed; public readonly int Number; private readonly bool Room;
        /// <summary>The door that somebody opens by a hand's breadth when one knocks: the fact "door.HOUSE" = "ajar". "pinched" is as narrow as the neck in it, and "open" pushes it wide.</summary>
        private void Ajar(Canvas canvas, ProjectGame game, bool lit, float glow)
        {
            float wish = game.Fact(_fact) switch { "ajar" => .15f, "pinched" => .09f, "open" => .78f, _ => 0 }; if (Tale.Doors.Width(game, _seed) is >= 0 and var pushed) wish = pushed; wish = Max(Max(wish, Three.Ajar(game, _seed)), Max(ThreeYards.Width(game, _seed), Folk.Dusk.Width(game, _seed))); float pass = Math.Clamp(canvas.Time - _seen, 0, 2); _seen = canvas.Time; _open = wish > _open ? Min(wish, _open + pass * .55f * (.25f + (wish - _open) / wish)) : Max(wish, _open - pass * 1.4f); var at = Matrix4x4.CreateTranslation(Middle + _hinge * _open);
            (lit ? _leaf : _leafDay)!.Draw(canvas, at, RenderPass.Color, true); if (lit) _leafNight!.Draw(canvas, at, RenderPass.Color, true, light: glow); if (lit) { float t = canvas.Time + _seed; _sitter?.Draw(canvas, Matrix4x4.CreateTranslation(Middle + _hinge * (.016f * Sin(t * .43f) + .010f * Sin(t * 1.31f + 2 * Sin(t * .27f)))), RenderPass.Color, true, light: glow); } if (_open == 0 || Room) return;
            _hall!.Draw(canvas, Matrix4x4.CreateTranslation(Middle), RenderPass.Color); if (wish < .2f && !Yokai.Otama.Sleeps(game) && Tale.Doors.Width(game, _seed) < 0) { _behind!.Draw(canvas, Matrix4x4.CreateTranslation(Middle), RenderPass.Color); Somebody(canvas, game); } canvas.Lights.Add(LocalLight.Point(_gap + new Vector3(0, 1.2f, 0) - Vector3.Cross(_hinge, Vector3.UnitY) * .72f, new Vector3(1, .56f, .24f) * .12f * Math.Clamp(glow * 1.6f, .12f, 1), 2.6f, false) with { Scatter = .1f, Falloff = 1.6f });
        }
        private static readonly string[] Neighbours = ["sada", "gonta", "wife", "jinbei", "otama"]; private string _voice = ""; private float _said;
        /// <summary>Whoever is not somewhere else just now looks through the gap.</summary>
        private void Somebody(Canvas canvas, ProjectGame game)
        {
            var guests = game.Running is Tale.Wake ? Tale.Wake.Of(game).Guests : []; string? who = null; for (int i = 0; i < Neighbours.Length && who == null; i++) { string id = Neighbours[(i + _seed) % Neighbours.Length]; if (Folk.People.Has(id) && !(id == "gonta" && Daily.Walks(game.Hour)) && !guests.Any(g => g.Id == id) && !game.Souls.Any(s => s.Here && s.Id == id)) who = id; }
            if (who == null) return; if (game.Voice != _voice) (_voice, _said) = (game.Voice, canvas.Time); var inside = -Vector3.Cross(_hinge, Vector3.UnitY); var feet = _gap + _hinge * .015f + inside * .30f; var ahead = Vector3.Normalize(canvas.Eye - feet with { Y = canvas.Eye.Y }); if (Vector3.Dot(ahead, -inside) < .5f) ahead = -inside;
            Folk.People.Draw(canvas, new(who, feet, Vector3.Normalize(ahead - inside), canvas.Eye, false, game.VoiceTicks > 0 ? _voice : null, canvas.Time - _said, .10f, Idles: false));
        }
        public void Draw(Canvas canvas, ProjectGame game, bool lit, float glow)
        {
            var at = Matrix4x4.CreateTranslation(Middle); float away = Vector3.Distance(canvas.Eye, Middle) - Round; bool close = away < (Shades.Indoors ? 5 : 17); (away < 8 ? _near : close ? _mid : lit ? _far : _farDay).Draw(canvas, at, RenderPass.Color); if (close || lit) (!lit ? _day : close ? _night : _nightFar).Draw(canvas, at, RenderPass.Color, light: lit ? glow : 1); if (close && _leaf != null) Ajar(canvas, game, lit, glow); if (_leaf != null && away < 60 && Folk.Pasted.Fears(game)) Folk.Pasted.Covers(canvas, _bay * Matrix4x4.CreateTranslation(Middle + (close ? _hinge * _open : default)), Number);
        }
    }
    private static readonly Lazy<Row[]> All = new(() => [.. Rows.Value.Select(lot => new Row(lot))]);
    /// <summary>The plain shapes that throw the shadows of all houses of the street.</summary>
    private static readonly House Shade = new("house-shades", (shell, _, _) => { foreach (var row in All.Value) row.Shade(shell); }, 60) { Joined = 0 };

    public static void Solids(Plan plan)
    {
        foreach (var lot in Rows.Value) { if (!lot.House.Room) lot.House.Solids(lot.At, plan); if (lot.House.Loft) Loft.Solids(lot.House, lot.At, plan); }
        Three.Solids(plan); ThreeYards.Solids(plan); Outskirts.Solids(plan);
        foreach (int s in (int[])[-1, 1]) { plan.Box(On(Street.Gate, s * 2.65f), new(.34f, 4, .34f), Toward(0), Unseen); plan.Box(On(Street.Gate, s * 3.95f), new(2.2f, 1.9f, .2f), Toward(0), Unseen); }
        plan.Box(On(Street.From - .50f, Street.Channel - .05f, -.1f), new(.55f, .50f, .62f), Toward(1), Unseen);
        foreach (float s in Street.Bridges) plan.Box(On(s, Street.Channel, -.1f), new(1.35f, .35f, 1.3f), Toward(1), Unseen); foreach (var (s, a, b) in Street.Rails) foreach (float l in (float[])[a, (a + b) / 2, b]) plan.Box(On(s, l), new(.2f, 4, .2f), Toward(0), Unseen);
        Forge.Solid(plan, 0, -1.95f, 5.5f, .2f, -.2f, 3.5f); foreach (int s in (int[])[-1, 1]) Forge.Solid(plan, s * 2.72f, -.4f, .2f, 3.1f, -.2f, 3); Forge.Solid(plan, Street.Fire.X, -1.05f, 1.35f, .95f, -.2f, 1); Forge.Solid(plan, .10f, .20f, .5f, .5f, -.2f, .64f); Forge.Solid(plan, -.72f, .1f, .95f, .3f, -.2f, .34f); Forge.Solid(plan, -.62f, 1.9f, .2f, .2f, -.2f, 3);
    }
    private static readonly Vector4 Unseen = new(1, 1, 1, 0);

    // What belongs to the street.
    private static Vector3 Zero => On(0, 0); private static Matrix4x4 Along => new Matrix4x4(Way.X, 0, Way.Y, 0, 0, 1, 0, 0, -Way.Y, 0, Way.X, 0, 0, 0, 0, 1);
    private static House Part(string name, Action<Maker> build, float s, float l, float round) => new("street-" + name, (shell, _, _) => { shell.At = Matrix4x4.CreateTranslation(-Street.G(s, l)); build(shell); }, round) { Casts = name == "channel" ? 0b0011 : 0b0111, Plain = 45 };
    private static readonly (House What, float S, float L)[] Parts = [(Part("channel", Street.Water, 33, Street.Channel, 25), 33, Street.Channel), (Part("gate", Street.Doorway, Street.Gate, 0, 6), Street.Gate, 0), (Part("dyers", Street.Dyers, Street.Yard, 5.2f, 5), Street.Yard, 5.2f)];
    private static readonly House Smithy = new("smithy", (shell, _, _) => Street.Smithy(shell), 4) { Casts = 0b0011, Plain = 40 }, Coals = new("smithy-coals", (shell, _, _) => Street.Hot(shell), 4) { Layers = 1 << 5 }, Red = new("dyed", (shell, _, _) => Street.Cloth(shell), 3);
    private static readonly Mantis.Game.Assets Files = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Lazy<Mesh> Stream = new(() => { var (at, uv, corners) = Street.Surface(); return new([.. at.Select((p, i) => new Vertex(Vector3.Transform(p, Along), Vector3.UnitY, Vector4.One, uv[i]))], corners) { Shading = Files.Surface("homes_dye").CreateMaterial(new PbrMaterial(new(.10f, .07f, .075f, 1), 0, .16f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }) }; });
    private static readonly Lazy<(Mesh[] Mesh, (float S, float L)[] At)> Lengths = new(() => { var m = new Maker(); Street.Cloth(m); return (m.Done(), [.. Street.Rails.SelectMany(r => Enumerable.Range(0, (int)((r.High - r.Low) / .47f)).Select(i => (r.S + .10f, r.Low + .22f + i * .47f)))]); });
    private static readonly House Feast = new("feast", (shell, fine, _) => { foreach (var m in (Maker[])[shell, fine]) m.At = Matrix4x4.CreateTranslation(-Street.G(Street.Wake, 0)); Street.Feast(shell, fine); }, 9) { Casts = 0b0111, Plain = 40 }, Named = Own("wake-board", Street.Named), Awning = new("awning", (shell, _, _) => { shell.At = Matrix4x4.CreateTranslation(-Street.G(Street.Wake, 0)); Street.Awning(shell); }, 9) { Plain = 26 }, Roofed = new("awning-shade", (shell, _, _) => { shell.Coarse = true; shell.At = Matrix4x4.CreateTranslation(-Street.G(Street.Wake, 0)); Street.Awning(shell, true); }, 9), Paper = new("wake-lamp", (shell, _, _) => Dress.Lantern(shell, default, .17f, Looks.White, .30f), 1);
    private static House Own(string id, Action<Maker> make) => new(id, (m, _, _) => { m.At = Matrix4x4.CreateTranslation(-Street.G(Street.Wake, 0)); make(m); }, 9);
    private static readonly House[] Bowl = [Own("wake-rice", m => Street.RiceBowl(m, false)), Own("wake-eaten", m => Street.RiceBowl(m, true))], Candle = [.. Enumerable.Range(0, 6).Select(i => Own("wake-candle-" + i, m => Street.Light(m, i * .16f)))];
    private static ParticleEmitter[]? _fire, _smoke; private static int _burnt;

    /// <summary>Whether the tables of your funeral stand in the street: on the morning after the great ape, until the story clears them away with the fact "hunt.wake" = "none".</summary>
    public static bool Mourns(ProjectGame game) => game.Running is not Tale.Parade && game.Fact("parade.end") == "" && (game.Fact("hunt.ape") != "" && !(game.Fact("hunt.wake") == "none" && game.Hour > 11) || game.Hour is > 3 and < 11 && (Show.Stage is { } stage && stage.StartsWith("place:momiji", StringComparison.Ordinal)));

    private static void Things(Canvas canvas, ProjectGame game, float glow)
    {
        float hour = game.Hour; var wake = Along * Matrix4x4.CreateTranslation(On(Street.Wake, 0)); Awning.Draw(canvas, wake, RenderPass.Color); Roofed.Draw(canvas, wake, RenderPass.Shadow); bool mourns = Mourns(game); int burnt = Math.Clamp((int)((hour - 5) * 1.1f), 0, 5);
        if (mourns) { Feast.Draw(canvas, wake); if (game.Fact("wake.board") == "") Named.Draw(canvas, wake); if (Vector3.Distance(canvas.Eye, wake.Translation) < 40) { Bowl[game.Fact("wake.rice") == "" ? 0 : 1].Draw(canvas, wake); Candle[burnt].Draw(canvas, wake); } }
        if (mourns && Vector3.Distance(canvas.Eye, wake.Translation) < 60)
        {
            for (int i = 0; i < Street.Lanterns.Length; i++) { bool white = Street.Lanterns[i].White; var p = Vector3.Transform(Street.Hang(i), Along) + Zero; float t = canvas.Time + i * 1.7f; (white ? Paper : Burning).Draw(canvas, Matrix4x4.CreateTranslation(0, -.4f, 0) * Matrix4x4.CreateRotationZ(.03f * Sin(t * 1.1f)) * Matrix4x4.CreateTranslation(p + new Vector3(0, .4f, 0)), RenderPass.Color, true, 60 + i, hour < 16.5f && hour > (white ? 8 : 6.7f) ? .02f : glow); if (hour is > 16.5f || hour < (white ? 8 : 6.7f)) canvas.Lights.Add(LocalLight.Point(p, (white ? new Vector3(1, .72f, .44f) : new Vector3(1, .56f, .24f)) * .30f * (1 + .05f * Sin(t * 9)), 6, i < 1) with { Scatter = .3f, Falloff = 1.4f }); }
            if (Vector3.Distance(canvas.Eye, wake.Translation) < 24) { if (_burnt != burnt) { _burnt = burnt; _smoke = null; } var incense = Vector3.Transform(Street.Smoke, Along) + Zero; foreach (var one in _smoke ??= [new(EffectLibrary.Smoke(.030f, .6f).Layers[0].Effect, 21, incense, 0), new(EffectLibrary.Flames(.035f), 23, Vector3.Transform(Street.Wick, Along) + Zero - new Vector3(0, .0125f * burnt, 0), 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); } }
        }
        foreach (var (what, s, l) in Parts) what.Draw(canvas, Along * Matrix4x4.CreateTranslation(On(s, l))); Smithy.Draw(canvas, Forge.Place); if (Vector3.Distance(canvas.Eye, Forge.Place.Translation) < 90) Coals.Draw(canvas, Forge.Place, RenderPass.Color, light: Math.Clamp(glow * .020f, .008f, .030f));
        if (canvas.Sees(On(33, 0), 30, 400)) canvas.Scene.Batches.Add(new(Stream.Value, [new(Matrix4x4.CreateTranslation(Zero), Vector4.One)]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "street-water" });
        // Wet cloth swings slowly, and each a little after its neighbour.
        if (canvas.Sees(On(Street.Yard, 5.2f), 9, 300)) { var (mesh, at) = Lengths.Value; float t = canvas.Time; Instance[] all = [.. at.Select((p, i) => new Instance(Matrix4x4.CreateRotationZ(.05f * Sin(t * .9f - p.L * .7f + p.S) + .035f * Sin(t * 2.1f + p.L * 1.9f) + .02f) * Along * Matrix4x4.CreateTranslation(On(p.S, p.L, Street.Rail)), new(new Vector3(.80f + .35f * Maker.Dice(i, 470)), 1)))]; for (int i = 0; i < mesh.Length; i++) canvas.Scene.Batches.Add(new(mesh[i], all) { Id = "dyed" + i }); }
        var fire = Forge.On(Street.Fire.X, Street.Fire.Y, Street.Fire.Z); if (Vector3.Distance(canvas.Eye, fire) > 60) return; float f = canvas.Time, flicker = 1 + .16f * (.5f * Sin(f * 8.3f) + .3f * Sin(f * 21.7f) + .4f * Sin(f * 2.9f)); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(-.05f, .21f + .02f * Sin(f * 5.1f), .16f + .02f * Sin(f * 7.7f)), new Vector3(1, .40f, .12f) * .50f * Math.Clamp(glow * 1.6f, .38f, 1) * flicker, 8, true) with { Scatter = .3f, Falloff = 1.7f, Specular = .35f, Layers = LocalLight.AllLayers & ~(1 << 5) });
        if (Vector3.Distance(canvas.Eye, fire) < 30) foreach (var one in _fire ??= [new(EffectLibrary.Embers(.20f), 15, fire, 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }

    /// <summary>The doors of the street, by the number of their house: where one stands to knock, and the way out of the house.</summary>
    public static IReadOnlyList<(int House, Vector3 At, Vector3 Out)> Doors => Doorsteps.Value;
    private static readonly Lazy<(int, Vector3, Vector3)[]> Doorsteps = new(() => [.. Rows.Value.Where(l => l.House.Front.Contains(Door)).Select(l => { float x = (Array.IndexOf(l.House.Front, Door) + .5f) * Townhouse.Ken - l.House.X; Vector3 a = l.At.On(x, 0, l.House.Z + .5f), b = l.At.On(x, 0, l.House.Z + 1.5f); return (l.House.Seed, Ground.On(a), Vector3.Normalize((b - a) with { Y = 0 })); })]);

    /// <summary>The lamps beside the doors: where they hang, and whether they burn. The nearest ones throw light.</summary>
    private static readonly Lazy<Vector3[]> Lamps = new(() => [.. Rows.Value.Select(l => l.At.On((Array.IndexOf(l.House.Front, Door) + (Array.IndexOf(l.House.Front, Door) > l.House.Front.Length / 2 ? 0 : 1)) * Townhouse.Ken - l.House.X, 1.86f, l.House.Z + .52f))]);
    private static readonly Lazy<Vector3[]> Outs = new(() => [.. Rows.Value.Select(l => Vector3.Normalize((l.At.On(0, 0, 1) - l.At.On(0, 0, 0)) with { Y = 0 }))]);
    private static readonly Lazy<int[]> LampOf = new(() => [.. Rows.Value.Select(l => l.House.Seed)]);
    /// <summary>The same lamps for whoever goes from one to the next: the house, S and L of the street, and the place in the world.</summary>
    internal static (int House, Vector2 Street, Vector3 At)[] LampPlaces => _places ??= [.. Lamps.Value.Select((p, i) => (LampOf.Value[i], Numbers(p), p))]; private static (int, Vector2, Vector3)[]? _places;
    private static readonly House Lamp = new("door-lamp", (shell, _, _) => Dress.Lantern(shell, default, .135f, Looks.Pane), 1), Burning = new("door-lamp-lit", (shell, _, _) => Dress.Lantern(shell, default, .135f, Looks.Lit), 1);

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        float far = Vector3.Distance(canvas.Eye, Zero); if (far > 620) return; if (far > 200) Drafts.Clear(); bool burn = game.Hour is > 16 or < 8;
        float glow = Homestead.Glow(canvas);
        // Late at night only the headman still has light.
        bool sleeps = Yokai.Otama.Sleeps(game); foreach (var row in All.Value) row.Draw(canvas, game, Daily.Lit(row.Number, game.Hour) && (!sleeps || Vector3.Distance(row.Middle, On(-19, 1.5f)) < 3), glow); foreach (var lot in Rows.Value) if (Daily.Lit(lot.House.Seed, game.Hour) && !sleeps) AtHome.Draw(canvas, lot.House, lot.At, .7f); AtHome.Fall(canvas); Shade.Draw(canvas, Matrix4x4.CreateTranslation(Zero), RenderPass.Shadow); Things(canvas, game, glow); Three.Draw(canvas, game); ThreeYards.Draw(canvas, game, glow); Daily.Draw(canvas, game, glow); Outskirts.Draw(canvas);
        if (far > 160) return; var lamps = Lamps.Value; List<Instance> dark = [], bright = []; for (int i = 0; i < lamps.Length; i++) { float sway = .05f * Sin(canvas.Time * 1.3f + i * 2.1f); bool on = burn && Daily.Burns(i, game.Hour) && !Tale.Count.Dark(game, LampOf.Value[i]) && (!sleeps || Vector3.Distance(lamps[i], On(-16, 0)) < 5); (on ? bright : dark).Add(new(Matrix4x4.CreateTranslation(0, -.44f, 0) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateRotationY(Toward(1) + i) * Matrix4x4.CreateTranslation(lamps[i] + new Vector3(0, .44f, 0)), on ? new(new Vector3(glow * .72f), 1) : Vector4.One)); } bool shut = Folk.Dimmed.Fears(game), wrapped = Folk.Pasted.Fears(game); if (wrapped) Folk.Pasted.Wraps(canvas, [.. dark, .. bright]); if (shut) Folk.Dimmed.Shades(canvas, lamps.Select((p, i) => (p, Outs.Value[i]))); Lamp.Many(canvas, [.. dark], "all"); Burning.Many(canvas, [.. bright], "all");
        if (!burn) return; int n = 0; foreach (var p in lamps.Where((_, i) => Daily.Burns(i, game.Hour) && !Tale.Count.Dark(game, LampOf.Value[i])).Where(p => !sleeps || Vector3.Distance(p, On(-16, 0)) < 5).OrderBy(p => Vector3.DistanceSquared(p, canvas.Eye))) { if (n++ >= 9 || Vector3.Distance(p, canvas.Eye) > 60) break; float t = canvas.Time + p.X; canvas.Lights.Add(LocalLight.Point(shut ? p - Outs.Value[Array.IndexOf(lamps, p)] * .27f : p, new Vector3(1, .56f, .24f) * (shut ? .90f : wrapped ? .07f : .24f) * Math.Clamp(glow * 1.6f, .30f, 1) * (1 + .05f * Sin(t * 9) + .03f * Sin(t * 21)), shut ? 2.4f : 9, n <= 2) with { Scatter = shut ? 0 : .3f, Falloff = 1 }); }
    }
}
