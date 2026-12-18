using Mantis.Game;

namespace MantisProject;

/// <summary>A build that ran `mantis finishes` dresses imported scenes in seeded 4K detail; see Art/finishes.json.</summary>
internal static class Finishing
{
    public static ModelScene Dress(ModelScene scene, string finish, float tile) =>
        scene.WithFinish(_ => (Mantis.Game.Finishes.Find(typeof(Finishing).Assembly, finish), tile));
}
