using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>The fishing village at the head of the bay. What stands so far: the pier with its boat and its nets. Nothing here is offered during the first hour.</summary>
internal static class Amagaura
{
    private static readonly Vector4 Unseen = new(1, 1, 1, 0);
    internal static readonly float Turn = MathF.Atan2(Bay.Out.X, Bay.Out.Z);
    /// <summary>The last board of the pier: 48 metres from the middle of the village.</summary>
    private static readonly Vector3 End = Bay.Village + Scale(Bay.Out, 48) + new Vector3(0, Isle.Sea + Pier.High, 0);
    /// <summary>A point in the numbers of the pier: X to the left of who looks out to sea, Z out to sea, Y from the boards up.</summary>
    public static Vector3 On(float x, float y, float z) => End + Scale(new Vector3(Bay.Out.Z, 0, -Bay.Out.X), x) + Scale(Bay.Out, z) + new Vector3(0, y, 0);
    private static Matrix4x4 Place(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn + Turn) * Matrix4x4.CreateTranslation(On(at.X, at.Y, at.Z));

    /// <summary>How deep the moored boat lies, and how it moves when nothing moves it.</summary>
    private const float Draught = .07f;
    private static readonly House Moored = new("coast-boat", (m, fine, _) => Boat.Build(m, fine, .27f), 3.6f) { Plain = 40 };

    // One mirror for each hand's width that the sea falls.
    private static readonly LiveReflection?[] Mirrors = new LiveReflection?[14];
    private static LiveReflection Mirror(float hour) { int k = (int)MathF.Round(Tides.Ebb(hour) * (Mirrors.Length - 1)); return Mirrors[k] ??= Still(LiveReflection.Floor(new(-190, Isle.Sea - Tides.Most * k / (Mirrors.Length - 1), 720), new(160, .30f, 165), 12, 1024)); }
    private static LiveReflection Still(LiveReflection one) { one.Layers = Shades.Mirrored & ~Shades.Around; one.LodError = 7; (one.Smallest, one.Every) = (8, 2); return one; }

    public static void Solids(Plan plan)
    {
        void Box(float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(wide, high - low, deep), Turn, Unseen); Cressets.Solids(plan);
        Box(0, -(Pier.Long + Pier.Head) / 2, 2 * Pier.Half, Pier.Long - Pier.Head, -.35f, 0); Box(0, -Pier.Head / 2, 2 * Pier.Wide, Pier.Head, -.35f, 0);
        // Nobody steps into the boat, because he could not climb out of it again.
        Box(Pier.Moored.X, Pier.Moored.Z, 1.7f, 6.8f, -2, .9f); Box(2.05f, -2.8f, .5f, 4.3f, 0, 2); Box(1.28f, -4.3f, .75f, 1.4f, 0, .35f);
        plan.Post(On(Pier.Ladle.X, 0, Pier.Ladle.Z), .10f, 1.7f);
        // The shed: its walls, its posts, and the boats. One can walk into the place that is kept.
        void Wall(float x, float z, float wide, float deep) => plan.Box(In(x, -.8f, z), new(wide, 4, deep), Turn, Unseen);
        Wall(0, -Shed.Deep, 2 * Shed.Half + .3f, .25f); foreach (int s in (int[])[-1, 1]) Wall(s * (Shed.Half + .12f), -Shed.Deep / 2, .25f, Shed.Deep);
        for (int i = 0; i <= 6; i++) foreach (float z in (float[])[0, Shed.Deep - .15f]) plan.Post(In(-Shed.Half + i * Shed.Bay, -.8f, z), .16f, 4);
        for (int bay = 0; bay < 6; bay++) if (bay != Shed.Kept) plan.Box(In(Shed.Middle(bay), Low(Shed.Middle(bay), .3f), .3f), new(1.5f, .95f, 6.4f), Turn, Unseen);
        Isa.Solids(plan);
    }

    // The shed stands beside the pier, with its open side to the water. Its numbers are those of Shed.
    private const float Aside = -17.5f, Behind = -35.5f;
    private static readonly float Level = Ground.Height(On(Aside, 0, Behind).X, On(Aside, 0, Behind).Z);
    /// <summary>A point of the shed.</summary>
    public static Vector3 In(float x, float y, float z) => On(Aside + x, 0, Behind + z) with { Y = Level + y };
    /// <summary>Whether a floor or a boat of the pier, the shed or of the house beside it lies there.</summary>
    internal static bool Taken(float x, float z) { var d = new Vector3(x, 0, z) - End; float a = d.X * Bay.Out.Z - d.Z * Bay.Out.X, o = d.X * Bay.Out.X + d.Z * Bay.Out.Z; return MathF.Abs(a - Aside) < Shed.Half + 1.2f && o > Behind - Shed.Deep - .8f && o < Behind + 5 || MathF.Abs(a - 14.5f) < 5.5f && MathF.Abs(o + 41.5f) < 5; }
    private static float Low(float x, float z) { var p = In(x, 0, z); return Ground.Height(p.X, p.Z) - Level; }
    private static Matrix4x4 Stand(Vector3 at, float turn = 0, float pitch = 0) => Matrix4x4.CreateRotationX(pitch) * Matrix4x4.CreateRotationY(turn + Turn) * Matrix4x4.CreateTranslation(In(at.X, at.Y, at.Z));
    private static readonly House Roofed = Shed.Made(Low), Dry = new("coast-dry", (m, fine, _) => Boat.Build(m, fine, 0, false), 3.6f) { Plain = 15, Within = Shades.Rooms };

    /// <summary>From how far one sees the village. Whoever comes nearer has it made for him then, and sees it when all of it is there.</summary>
    private const float Used = 5.2f, Reach = 420, Late = 90;
    public static bool Stands { get; private set; }

    public static void Draw(Canvas canvas, ProjectGame game)
    {
        float hour = game.Hour, t = canvas.Time, away = Vector3.Distance(canvas.Eye, On(-6, 0, -20)); Stands = away < Reach && (away < Late || !Isa.Ahead() && !Roofed.Beside() && !Dry.Beside() && !Pier.Made.Beside() && !Moored.Beside() && !Neighbours.Stake.Beside() && !Neighbours.Mat.Beside() && !Skiff.Ahead());
        if (away < Reach) Neighbours.Come(); if (!Stands) return; if (!canvas.Sees(On(-6, 0, -20), 40, 700)) return;
        // Whoever sits by these lamps does not see as far into the dark as somebody who has stood in it for an hour.
        if (canvas.Scene.HdrExposure is > Used and var stops) { float dusk = MathF.Max(Easing.Smooth((hour - 17.6f) / .5f), Easing.Smooth((5.6f - hour) / .5f)), near = 1 - Easing.Smooth((away - 45) / 60); canvas.Scene.HdrExposure = float.Lerp(stops, Used, .85f * dusk * near); }
        // The water lies so still that it shows the hills on the other shore.
        if (Bay.Off(canvas.Eye.X, canvas.Eye.Z) < 40) canvas.Scene.LiveReflections.Add(Mirror(hour));
        Pier.Made.Draw(canvas, Place(default));
        float heave = .012f * MathF.Sin(t * .9f) + .006f * MathF.Sin(t * 1.7f + 1); var sway = Matrix4x4.CreateRotationZ(.012f * MathF.Sin(t * .7f)) * Matrix4x4.CreateRotationX(.004f * MathF.Sin(t * .53f + 2));
        Moored.Draw(canvas, sway * Place(Pier.Moored with { Y = -Pier.High - Draught + heave - Tides.Most * Tides.Ebb(hour) }, .035f + .008f * MathF.Sin(t * .31f)), moves: true);
        Beach(canvas, game, t, hour); Drift.Draw(canvas); Cressets.Draw(canvas, hour); Isa.Draw(canvas, game); Neighbours.Of(game).Draw(canvas, game); Skiff.Of(game).Draw(canvas, game); Knocks.Of(game).Draw(canvas, game, Skiff.At(Skiff.Of(game), canvas.Blend), Place(default));
    }

    private static void Beach(Canvas canvas, ProjectGame w, float t, float hour)
    {
        float far = Vector3.Distance(canvas.Eye, In(0, 0, 0)); if (far > 400) return; Roofed.Draw(canvas, Stand(default));
        bool used = Folk.Bailed.Out(w); for (int bay = 0; bay < 6; bay++)
        {
            if (bay == Shed.Kept && !Lend.Six_(w)) continue; if (used) { Folk.Bailed.Trestles.Draw(canvas, Stand(new(Shed.Middle(bay), Low(Shed.Middle(bay), 0), .3f), 0, MathF.Atan2(Low(Shed.Middle(bay), -1.7f) - Low(Shed.Middle(bay), 1.5f), 3.2f)), copy: bay); continue; } float x = Shed.Middle(bay) + .10f * (Maker.Dice(bay, 960) - .5f), z = .35f + .7f * (Maker.Dice(bay, 961) - .5f), back = Low(x, -1.7f), front = Low(x, 1.5f);
            Dry.Draw(canvas, Stand(new(x, back + .13f + (front - back) * (z + 1.7f) / 3.2f, z), .05f * (Maker.Dice(bay, 962) - .5f), MathF.Atan2(back - front, 3.2f)), copy: bay);
        }
        // Every evening somebody lights a lamp in the place where no boat is.
        if (hour is > 5.6f and < 17.6f || Lend.Done(w) != "") return; float glow = Homestead.Glow(canvas), flicker = 1 + .05f * MathF.Sin(t * 7.3f) + .04f * MathF.Sin(t * 17.1f);
        Shed.Paper.Draw(canvas, Stand(Shed.Lamp), RenderPass.Color, light: glow * flicker);
        canvas.Lights.Add(LocalLight.Point(In(Shed.Lamp.X, Shed.Lamp.Y - .05f, Shed.Lamp.Z), new Vector3(1, .56f, .24f) * .30f * flicker, 9, far < 24) with { Scatter = .25f, Falloff = 1.4f });
    }
}
