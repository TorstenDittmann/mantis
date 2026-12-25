using System.Numerics;
using MantisProject.Homes;

namespace MantisProject.Pass;

/// <summary>The places of the shut pass that stand alone at the road, for everything that asks all of them. A new one is added here and in Homes/Plans.cs.</summary>
internal static class Winter
{
    public static void Tick(ProjectGame w) { ShutGate.Tick(w); Nobody.Tick(w); Harp.Tick(w); Watch.Tick(w); Castle.Tick(w); White.TeaHut.Tick(w); }
    public static IEnumerable<Handle> Handles(ProjectGame w) => [.. ShutGate.Handles(w), .. Nobody.Handles(w), .. Harp.Handles(w), .. Watch.Handles(w), .. Castle.Handles(w), .. White.TeaHut.Handles(w)];
    public static void Forget(ProjectGame w) { ShutGate.Forget(w); Nobody.Forget(w); Harp.Forget(w); Watch.Forget(w); Castle.Forget(w); White.TeaHut.Forget(w); }
    public static void Draw(Canvas canvas, ProjectGame w) { ShutGate.Draw(canvas, w); Nobody.Draw(canvas, w); Harp.Draw(canvas, w); Watch.Draw(canvas, w); Castle.Draw(canvas, w); White.TeaHut.Draw(canvas, w); }
    /// <summary>Whether something that grows there would stand in one of them.</summary>
    public static bool Stands(float x, float z, float round) => ShutGate.Stands(x, z, round) || Nobody.Stands(x, z, round) || Harp.Stands(x, z, round) || Watch.Stands(x, z, round) || Castle.Stands(x, z, round) || White.TeaHut.Stands(x, z, round);
    public static bool Warm(ProjectGame w, Vector3 at) => ShutGate.Warm(w, at) || Nobody.Warm(w, at) || Watch.Warm(w, at) || Castle.Warm(w, at);
    public static Vector3? Mouth(ProjectGame w, string text) => ShutGate.Mouth(w, text) ?? Nobody.Mouth(w, text) ?? Harp.Mouth(w, text) ?? Watch.Mouth(w, text) ?? Castle.Mouth(w, text) ?? Island.Orchard.Mouth(w, text) ?? White.TeaHut.Mouth(w, text);
    public static string? Thought(ProjectGame w, string place) => place switch { "gatehouse" => ShutGate.Thought(w), "bathhouse" => Nobody.Thought(w), "icefall" => Harp.Thought(w), "watch" => Watch.Thought(w), "castle" => Castle.Thought(w), "tea" => White.TeaHut.Thought(w), _ => null };
    /// <summary>What stands below when somebody at one of them asks, and what the hands press then.</summary>
    public static bool Asks(ProjectGame w) => Nobody.Asks(w) || Watch.Asks(w) || White.TeaHut.Asks(w);
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Nobody.Choices(w) ?? Watch.Choices(w) ?? White.TeaHut.Choices(w);
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input) => Nobody.Hands(w, input) || Watch.Hands(w, input) || White.TeaHut.Hands(w, input);
    public static float Lid(ProjectGame w, float blend) => MathF.Max(Nobody.Lid(w, blend), White.TeaHut.Lid(w, blend));

    /// <summary>What is made while one is still far away.</summary>
    public static IEnumerable<Action> Parts() => [.. ShutGate.Parts(), .. Nobody.Parts(), .. Harp.Parts(), .. Watch.Parts(), .. Castle.Parts()];
    /// <summary>How far the nearest of them is.</summary>
    public static float Far(Vector3 eye) => new[] { "gatehouse", "bathhouse", "icefall", "watch", "castle" }.Min(p => Vector3.Distance(eye, Isle.Of(p).At));
}
