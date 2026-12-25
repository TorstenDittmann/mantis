using System.Numerics;
using MantisProject.Hounds;
using MantisProject.Island;

namespace MantisProject.Pass;

/// <summary>
/// Yunomori has eleven houses, a yard, two rooms and the people in them, and to make them takes more than a second. Nobody who starts the game shall wait for that, and nobody who
/// walks there shall stand still. So they are made while one is still some minutes away: beside the game on a computer, and one part in every few pictures in a browser.
/// </summary>
internal static class Coming
{
    private const float Far = 420;
    private static IEnumerator<Action>? _parts; private static bool _asked; private static int _pictures;
    private static IEnumerable<Action> All() { foreach (var part in ShutGate.Parts()) yield return part; foreach (var part in Nobody.Parts()) yield return part; yield return Forty.Ahead; yield return Fishing.Ahead; foreach (var part in Yunomori.Parts()) yield return part; foreach (var part in Folk.People.Ahead(Yunomori.Folk_)) yield return part; }

    public static void Come(Canvas canvas)
    {
        if (!_asked)
        {
            float far = MathF.Min(Vector3.Distance(canvas.Eye, Ground.On(Isle.Of("yunomori").At)), MathF.Min(Vector3.Distance(canvas.Eye, Tarn.Middle), Vector3.Distance(canvas.Eye, Forty.New.Feet) + 160)); far = MathF.Min(far, Vector3.Distance(canvas.Eye, Isle.Of("gatehouse").At) + 120); far = MathF.Min(far, Vector3.Distance(canvas.Eye, Isle.Of("bathhouse").At) + 120); if (far > Far) return;
            _asked = true; if (!OperatingSystem.IsBrowser()) { Task.Run(() => { foreach (var part in All()) part(); }); return; } _parts = All().GetEnumerator();
        }
        if (_parts == null || ++_pictures % 4 != 0) return; if (_parts.MoveNext()) _parts.Current(); else _parts = null;
    }
}
