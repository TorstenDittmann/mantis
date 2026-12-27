namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The abbot of the long wind and his fight. Great. It is no place on the map: say where it is with At as soon as Reach is used.</summary>
    private static readonly Site Abbot = new("abbot") { At = () => Island.Isle.Of("monastery").At, Reach = 90, Mouth = Great.Lesson.Voice, Sky = Great.Lesson.Sky, Lid = Great.Lesson.Lid, Handles = Great.Repairs.AtHall, Draw = (canvas, w) => { Great.YardLamps.Draw(canvas, w); Great.Repairs.Hangs(canvas, w); }, Parts = Great.TenguLook.Parts };
}
