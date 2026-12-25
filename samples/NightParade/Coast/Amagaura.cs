using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>The fishing village at the head of the bay. What stands so far: the pier with its boat and its nets. Nothing here is offered during the first hour.</summary>
internal static class Amagaura
{
    private static readonly Vector4 Unseen = new(1, 1, 1, 0);
    private static readonly float Turn = MathF.Atan2(Bay.Out.X, Bay.Out.Z);
    /// <summary>The last board of the pier: 48 metres from the middle of the village.</summary>
    private static readonly Vector3 End = Bay.Village + Scale(Bay.Out, 48) + new Vector3(0, Isle.Sea + Pier.High, 0);
    /// <summary>A point in the numbers of the pier: X to the left of who looks out to sea, Z out to sea, Y from the boards up.</summary>
    public static Vector3 On(float x, float y, float z) => End + Scale(new Vector3(Bay.Out.Z, 0, -Bay.Out.X), x) + Scale(Bay.Out, z) + new Vector3(0, y, 0);
    private static Matrix4x4 Place(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn + Turn) * Matrix4x4.CreateTranslation(On(at.X, at.Y, at.Z));

    /// <summary>How deep the moored boat lies, and how it moves when nothing moves it.</summary>
    private const float Draught = .17f;
    private static readonly House Moored = new("coast-boat", (m, fine, _) => Boat.Build(m, fine, Draught + .10f), 3.6f) { Plain = 40 };

    private static readonly LiveReflection Mirror = Still(LiveReflection.Floor(new(-190, Isle.Sea, 720), new(160, .30f, 165), 12, 1024));
    private static LiveReflection Still(LiveReflection one) { one.Layers = Shades.Mirrored; one.LodError = 3; return one; }

    public static void Solids(Plan plan)
    {
        void Box(float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(wide, high - low, deep), Turn, Unseen);
        Box(0, -(Pier.Long + Pier.Head) / 2, 2 * Pier.Half, Pier.Long - Pier.Head, -.35f, 0); Box(0, -Pier.Head / 2, 2 * Pier.Wide, Pier.Head, -.35f, 0);
        // Nobody steps into the boat, because he could not climb out of it again.
        Box(Pier.Moored.X, Pier.Moored.Z, 1.7f, 6.8f, -2, .9f); Box(2.05f, -2.8f, .5f, 4.3f, 0, 2); Box(1.28f, -4.3f, .75f, 1.4f, 0, .35f);
        plan.Post(On(Pier.Ladle.X, 0, Pier.Ladle.Z), .10f, 1.7f);
    }

    public static void Draw(Canvas canvas)
    {
        if (!canvas.Sees(On(0, 0, -15), 24, 700)) return; float t = canvas.Time;
        // The water lies so still that it shows the hills on the other shore.
        if (Bay.Off(canvas.Eye.X, canvas.Eye.Z) < 40) canvas.Scene.LiveReflections.Add(Mirror);
        Pier.Made.Draw(canvas, Place(default));
        float heave = .012f * MathF.Sin(t * .9f) + .006f * MathF.Sin(t * 1.7f + 1); var sway = Matrix4x4.CreateRotationZ(.012f * MathF.Sin(t * .7f)) * Matrix4x4.CreateRotationX(.004f * MathF.Sin(t * .53f + 2));
        Moored.Draw(canvas, sway * Place(Pier.Moored with { Y = -Pier.High - Draught + heave }, .035f + .008f * MathF.Sin(t * .31f)), moves: true);
    }
}
