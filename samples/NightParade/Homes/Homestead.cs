using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Homes;

/// <summary>A building at its place on the island. X runs to the right of its front, Z out of it, and Y up from the land under its middle.</summary>
internal sealed class Homestead
{
    public required House House;
    public required Vector3 At;
    /// <summary>Where the front looks, in radians from +Z toward +X.</summary>
    public required float Turn;
    /// <summary>Flat boxes that stand for walls, floors and roof when light is followed through the rooms: the middle, the size, the turn about X and the color.</summary>
    public Func<IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)>>? Walls;
    /// <summary>Half of the box in which light is followed, and the lamps of the house.</summary>
    public Vector3 Room;
    /// <summary>How much of the day comes back from boards and walls, so that by day no wood in the room is black, and how high the floor lies.</summary>
    public float Daylit, Rise;
    /// <summary>How much of the moon comes through the paper of the front by night, for rooms whose lamp is out.</summary>
    public float Moonlit { get => _moon ?? Daylit; init => _moon = value; }
    private readonly float? _moon;
    /// <summary>Where the light of the front comes in, for a room with one clear light: from there the day and the moon throw shadows, and what they do not reach is blue by day.</summary>
    public Vector3? Window;
    /// <summary>How much brighter its lamps burn once it is dark, for a wide room with dark boards.</summary>
    public float Late = 1;
    public (Vector3 At, Vector3 Light, float Range, bool Shadows)[] Lamps = [];

    /// <summary>For a room that lies above the ground: At is the middle of its floor.</summary>
    public bool Aloft;
    /// <summary>From how far light is followed through it.</summary>
    public float Near = 26;
    /// <summary>How many metres lie between two places at which light is followed.</summary>
    public float Step = 1.4f;
    public Vector3 On(float x, float y, float z) { var (s, c) = SinCos(Turn); return (Aloft ? At : Ground.On(At)) + new Vector3(x * c + z * s, y, -x * s + z * c); }
    private static readonly Vector4 Unseen = new(1, 1, 1, 0);
    /// <summary>Something solid that the house itself draws: its middle, how wide and deep it is, and from where to where it stands.</summary>
    public void Solid(Plan plan, float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(wide, high - low, deep), Turn, Unseen);

    /// <summary>The miller's house stands between the road and the pond. The pond is behind it.</summary>
    public static readonly Homestead Mill = new()
    {
        House = Farmhouse.Made, At = new(-251, 0, -409), Turn = -2.162f, Walls = Farmhouse.Walls, Room = new(6, 0, 3.3f), Daylit = .35f, Rise = .5f, Hearth = Farmhouse.Fire + new Vector3(0, -.10f, 0),
        Lamps = [(Farmhouse.Fire + new Vector3(.02f, .13f, .02f), new Vector3(1, .50f, .20f) * .72f, 9, true), (new(2.30f, .5f + .36f, -.62f), new Vector3(1, .60f, .27f) * .16f, 7, false)]
    };
    internal static Homestead[] All => _all ??= [Mill, Loft.Home, Kitchen.Home, .. Three.All.Select(d => d.Home), .. Pass.Rooms.All, Coast.Isa.Home, Menders.Home, Capes.Home, White.Kume.Room.Home, Mountain.Hermit.Home, Yokai.SilkHouse.Home, Yokai.PaperHouse.Home, Pass.Castle.Room, Pass.Roots.Room]; private static Homestead[]? _all;

    /// <summary>A room by its name, for pictures: Art/ and the stage "room".</summary>
    internal static Homestead Named(string name) => name switch { "mill" => Mill, "loft" => Loft.Home, "kitchen" => Kitchen.Home, "lamps" => Three.All[0].Home, "washing" => Three.All[1].Home, "nobody" => Three.All[2].Home, "bath" => Pass.Rooms.All[0], "fishers" => Pass.Rooms.All[1], "isa" => Coast.Isa.Home, "menders" => Menders.Home, "capes" => Capes.Home, "kume" => White.Kume.Room.Home, "hermit" => Mountain.Hermit.Home, "silk" => Yokai.SilkHouse.Home, "paper" => Yokai.PaperHouse.Home, "castle" => Pass.Castle.Room, "roots" => Pass.Roots.Room, _ => throw new ArgumentException($"There is no room {name}.") };

    public Matrix4x4 Place { get { var (s, c) = MathF.SinCos(Turn); return new Matrix4x4(c, 0, -s, 0, 0, 1, 0, 0, s, 0, c, 0, 0, 0, 0, 1) * Matrix4x4.CreateTranslation(On(0, 0, 0)); } }
    /// <summary>Where a fire burns.</summary>
    public Vector3? Hearth;
    private ParticleEmitter[]? _fire;
    private LiveLight? _light;
    /// <summary>One hardly sees the ground outside from here, so the mirror in the room leaves it out.</summary>
    public bool Shut;
    private LiveReflection? _mirror;
    /// <summary>Light that bounces through the rooms. It follows simple boxes instead of every bowl.</summary>
    private LiveLight Light
    {
        get
        {
            if (_light != null) return _light;
            Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { var p = On(x * (Room.X + 1.7f), .45f, z * (Room.Z + 1.7f)); low = Vector3.Min(low, p with { Y = p.Y - Room.Y }); high = Vector3.Max(high, p with { Y = p.Y + 8.4f }); }
            _light = new(new(low, high), Step) { Reach = 14 };
            foreach (var group in Walls!().GroupBy(w => w.Color)) _light.Add(new Batch(Mantis.Rendering.Solid.Box(new(1)).With(new PbrMaterial(new(group.Key, 1), 0, 1)), [.. group.Select(w => new Instance(Matrix4x4.CreateScale(w.Size) * Matrix4x4.CreateRotationX(w.Pitch) * Matrix4x4.CreateTranslation(w.At) * Place, Vector4.One))]) { StaticTransforms = true }, group.Key);
            return _light;
        }
    }

    internal static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private ParticleEmitter[]? _smoke;
    /// <summary>What tells from outside that somebody is at home: paper with the fire behind it, and smoke.</summary>
    private static void Evening(Canvas canvas, Homestead home, float hour, float far)
    {
        if (home != Mill || far > 260) return; if (hour is > 15.6f or < 7) Farmhouse.Panes.Draw(canvas, home.Place, RenderPass.Color, light: Glow(canvas));
        if (far < 140) for (int i = 0; i < 2; i++) { var one = (home._smoke ??= [.. Farmhouse.Vents.Select((v, k) => new ParticleEmitter(EffectLibrary.Smoke(.55f, .42f).Layers[0].Effect, 31 + (uint)k, home.On(v.X, v.Y, v.Z), 0))])[i]; one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }
    /// <summary>Paper with a lamp behind it looks alike to eyes that are used to the hour.</summary>
    public static float Glow(Canvas canvas) => Math.Clamp(1.9f * MathF.Pow(2, -(canvas.Scene.HdrExposure ?? 0)), .04f, 1.6f);
    public static void Draw(Canvas canvas, ProjectGame game)
    {
        if (game.Wetted) Sheet.Ready(canvas);
        Sites.All.Draw(canvas, game); Weight.Part("All", canvas.Scene);
        Momiji.Draw(canvas, game); Weight.Part("Momiji", canvas.Scene); Watermill.Draw(canvas, game); Weight.Part("Watermill", canvas.Scene); Ruin.Draw(canvas, game); Weight.Part("Ruin", canvas.Scene); Seven.Draw(canvas, game); Weight.Part("Seven", canvas.Scene); Ridge.Draw(canvas, game); Weight.Part("Ridge", canvas.Scene); FoxGate.Draw(canvas, game); Weight.Part("FoxGate", canvas.Scene); Great.Fireside.Place(canvas, game); Weight.Part("Fireside", canvas.Scene); Pass.Coming.Come(canvas); Pass.Yunomori.Draw(canvas, game); Weight.Part("Yunomori", canvas.Scene); Pass.Fishing.Draw(canvas, game); Weight.Part("Fishing", canvas.Scene); Pass.Forty.Draw(canvas, game); Weight.Part("Forty", canvas.Scene); Pass.Wolves.Draw(canvas, game); Weight.Part("Wolves", canvas.Scene); Pass.Tunnel.Draw(canvas, game); Weight.Part("Tunnel", canvas.Scene); Pass.Cold.Breath(canvas, game); Blade.WarmBreath.Draw(canvas, game); Blade.HalfSecond.Draw(canvas, game); Pass.Breath.Draw(canvas, game); Weight.Part("Breath", canvas.Scene);
        White.Tokowa.Draw(canvas, game); Weight.Part("Tokowa", canvas.Scene);
        Mountain.Hermit.Draw(canvas, game); Weight.Part("Hermit", canvas.Scene);
        canvas.Scene.LiveLight = null; Shades.Indoors = false; canvas.Scene.LiveReflections.Clear(); canvas.Scene.LocalShadowSize = 512; Coast.Amagaura.Draw(canvas, game); Weight.Part("Amagaura", canvas.Scene);
        Coast.Ferry.Of(game).Draw(canvas, game); Weight.Part("Ferry", canvas.Scene);
        foreach (var home in All)
        {
            if (home == Yokai.SilkHouse.Home && !Yokai.SilkPicture.Stands(canvas) || home == Coast.Isa.Home && !Coast.Amagaura.Stands || home == Menders.Home && !Menders.Stands(canvas) || home == Capes.Home && !Capes.Stands(canvas) || home == White.Kume.Room.Home && !White.Kume.Shows(canvas, game) || home == Mountain.Hermit.Home && !Mountain.Hermit.Stands(canvas) || home == Pass.Castle.Room && !Pass.Castle.Shows(canvas, game) || home == Pass.Roots.Room && !Pass.Roots.Shows(canvas) || !Three.Shows(canvas, game, home)) continue; float far = Vector3.Distance(canvas.Eye, home.On(0, 1, 0)); if (home == Kitchen.Home) { if (!Kitchen.Draw(canvas, game)) continue; } else if (home == Yokai.PaperHouse.Home) { if (!Yokai.PaperPicture.Room(canvas, game)) continue; } else if (home == Yokai.SilkHouse.Home) Yokai.SilkHouse.Draw(canvas, Yokai.Silk.Of(game).Torn, Yokai.CountToTen.Owned(game)); else if (home == Loft.Home) Loft.Draw(canvas, game, far); else home.House.Draw(canvas, home.Place); bool dark = home == Mill && Yokai.MillHouse.Dark(game); if (!dark) Evening(canvas, home, game.Hour, far); if (far > 40) continue;
            if (home.Walls != null && far < home.Near && (home != Kitchen.Home || canvas.Eye.Y < home.On(0, 2.6f, 0).Y)) canvas.Scene.LiveLight = home.Light;
            // Eyes that come in from the day open to the dark. By night they are open already.
            if (home.Room != default)
            {
                var (s, c) = MathF.SinCos(home.Turn); var to = canvas.Eye - home.On(0, 0, 0); float deep = MathF.Min(home.Room.X + .3f - MathF.Abs(to.X * c - to.Z * s), home.Room.Z + .3f - MathF.Abs(to.X * s + to.Z * c)), day = Smooth(5.2f, 7.5f, game.Hour) * (1 - Smooth(17.2f, 19.4f, game.Hour));
                if (to.Y is > 0 and < 5) {
                    // By night they get used to the fire instead: whoever steps in from the dark sees the room, and not a white hearth.
                    if (home.Window is { } pane)
                    {
                        float seen = Smooth(-.8f, .3f, deep), eyes = Glow(canvas) * seen; if (eyes * day > 0) canvas.Lights.Add(LocalLight.Point(home.On(pane.X, pane.Y, pane.Z), new Vector3(1, .84f, .60f) * (home.Daylit * 1.9f * eyes * day), 9, true) with { Falloff = 1.15f, Scatter = .1f });
                        if (eyes * day > 0) canvas.Lights.Add(LocalLight.Point(home.On(-pane.X * .8f, 2.1f + home.Rise, -home.Room.Z * .5f), new Vector3(.34f, .50f, 1) * (home.Daylit * 1.3f * eyes * day), 7, false) with { Falloff = 1, Specular = 0 });
                        if (home.Moonlit > 0 && day < 1) canvas.Lights.Add(LocalLight.Point(home.On(pane.X, pane.Y, pane.Z), new Vector3(.38f, .56f, 1) * (home.Moonlit * 5 * eyes * (1 - day)), 9, true) with { Falloff = 1.1f, Scatter = .1f });
                    }
                    else if (home.Daylit > 0 && day > 0 && deep > 0) canvas.Lights.Add(LocalLight.Point(home.On(0, 1.55f + home.Rise, -home.Room.Z * .25f), new Vector3(1, .80f, .56f) * (home.Daylit * Glow(canvas) * day * Smooth(0, .5f, deep)), 8, false) with { Falloff = 1.1f });
                    if (home.Window == null && home.Moonlit > 0 && day < 1 && deep > -.8f) canvas.Lights.Add(LocalLight.Point(home.On(home.Room.X * .15f, 1.45f + home.Rise, home.Room.Z - 1.35f), new Vector3(.38f, .56f, 1) * (home.Moonlit * 5 * Glow(canvas) * (1 - day) * Smooth(-.8f, .2f, deep)), 9, false) with { Falloff = 1.1f });
                    // The blue of the night lies on far hills. In a room it would lie on every wall like milk.
                    if (canvas.Scene.Grading is { } tone) canvas.Scene.Grading = tone with { Lift = tone.Lift * (1 - .7f * Smooth(-.4f, .6f, deep)) }; if (canvas.Scene.Atmosphere is { } air) canvas.Scene.Atmosphere = air with { Density = air.Density * (1 - .7f * Smooth(-.4f, .6f, deep)) };
                    float into = Smooth(-1.2f, 1.6f, deep), open = (canvas.Scene.HdrExposure ?? 0) + 2.8f * day * into; canvas.Scene.HdrExposure = float.Lerp(open, MathF.Min(open, 4.3f), into);
                }
                if (deep > 0) Shades.Indoors = true;
                if (deep > -4) canvas.Scene.LiveReflections.Add(home._mirror ??= new(home.On(.6f, 1.75f, 0), new(home.Room.X * .92f, 2.2f, home.Room.X * .92f), 1.2f, 128) { Layers = home.House.Within != 0 ? Shades.Around | Shades.Soil : Shades.Mirrored & ~(Yokai.LanternShape.Own | (home.Shut ? Shades.Soil : 0)), LodError = 4 }); canvas.Scene.LiveReflectionBudget = 1;
            }
            if (dark) continue; if (far < 20 && home.Hearth is { } hearth) foreach (var fire in home._fire ??= [new(EffectLibrary.Flames(.17f), 3, home.On(hearth.X, hearth.Y, hearth.Z), 0), new(EffectLibrary.Embers(.16f), 5, home.On(hearth.X, hearth.Y + .04f, hearth.Z), 0)]) { fire.Advance(canvas.Time); fire.Draw(canvas.Scene); }
            int k = 0; foreach (var (at, light, full, inside) in home.Lamps) { bool shadows = inside && far < 11; float range = inside && !shadows ? full * .8f : full; float t = canvas.Time + k++ * 7.3f, flicker = 1 + (shadows ? .16f : .04f) * (MathF.Sin(t * 9.1f) * .5f + MathF.Sin(t * 23.7f) * .3f + MathF.Sin(t * 3.3f) * .4f); canvas.Lights.Add(LocalLight.Point(home.On(at.X, at.Y, at.Z), light * flicker * float.Lerp(home.Late, 1, Smooth(5.2f, 7.5f, game.Hour) * (1 - Smooth(17.2f, 19.4f, game.Hour))), range, shadows) with { Scatter = .3f, Falloff = 1.3f }); }
        }
    }
}
