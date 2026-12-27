using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// Grass, ferns and reeds give way where somebody goes, and swing back behind them. The hunter, the dog and whoever can be fought part them by themselves.
/// Anything else that runs through the grass calls <see cref="Touch"/> in every tick, and one hard gust of wind or a landing calls <see cref="Blast"/> once.
/// </summary>
internal sealed class Yielding
{
    private static readonly ConditionalWeakTable<ProjectGame, Yielding> Games = [];
    public static Yielding Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>Beyond this nobody sees a blade of grass move.</summary>
    private const float Sees = 45;
    private readonly PlantContacts _plants = new(1.1f); private Vector3 _eye;

    public void Touch(Vector3 feet, float radius, float strength = 1) { if (Vector3.DistanceSquared(feet, _eye) < Sees * Sees) _plants.Touch(feet, radius, strength); }
    public void Blast(Vector3 at, float radius, float strength = 1.5f) { if (Vector3.DistanceSquared(at, _eye) < (Sees + radius) * (Sees + radius)) _plants.Blast(at, radius, strength); }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; _eye = h.Feet; if (!h.Seated) Touch(h.Feet, h.Crouched ? .62f : .52f, .9f);
        if (w.Dog.Mood != Dogs.Away) Touch(w.Dog.Feet, .42f, .8f);
        foreach (var foe in w.Foes) if (foe.Here && foe.Treads) Touch(foe.Feet, Math.Clamp(.34f * (foe.Head.Y - foe.Feet.Y), .40f, 1.5f));
        if (w.Ape.Here && !w.Foes.Contains(w.Ape)) Touch(w.Ape.Feet, 1.4f);
        _plants.Step();
    }
    public void Draw(Canvas canvas) => canvas.Scene.PlantContacts = _plants.At(canvas.Eye, canvas.Blend);
}
