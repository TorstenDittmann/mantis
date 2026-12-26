using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Flight along a route by itself, for a body without a plane: the old thing that remembers its way home. The player only looks around.
/// Real wings for it are ready in <see cref="Airfoil"/> and <see cref="Aloft"/>. The role ends in <see cref="Walk"/> at the last point.
/// </summary>
/// <param name="route">Where it goes, in metres.</param>
/// <param name="speed">In metres per second.</param>
internal sealed class Soar(Vector3[] route, float speed = 24) : Role
{
    private float _along; private readonly float _long = Enumerable.Range(1, route.Length - 1).Sum(i => Vector3.Distance(route[i - 1], route[i])); private Vector3 _at = route[0]; private double _yaw; private bool _over;
    /// <summary>How much of the route is behind the plane, from 0 to 1.</summary>
    public float Share => _along / _long;
    public Vector3 At => _at;

    private Vector3 Point(float along)
    {
        for (int i = 1; i < route.Length; i++) { float leg = Exact.Length(route[i] - route[i - 1]); if (along <= leg || i == route.Length - 1) return Exact.Lerp(route[i - 1], route[i], Math.Clamp(along / leg, 0, 1)); along -= leg; }
        return route[^1];
    }
    public override void Begin(World world) { var way = Point(40) - route[0]; world.Hero.Yaw = _yaw = Math.Atan2(way.X, -way.Z); world.Hero.Eye = _at; world.Cut = true; world.Say("wings", _at, who: "hero"); }
    public override void Tick(World world, in PlayerCommand command)
    {
        // Slow at both ends, as if it took off and landed.
        float edge = MathF.Min(_along, _long - _along); _along += speed * Math.Clamp(.15f + edge / 400, .15f, 1) * World.Dt; var next = Point(_along + 30); var way = next - _at; _at = Exact.Lerp(_at, Point(_along), .08f);
        double turn = Math.Atan2(way.X, -way.Z) - _yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; _yaw += turn * .03; var hero = world.Hero; hero.Roll = (float)(turn * .5); Turn(world, command, -1, 1); hero.Yaw += turn * .03; hero.Eye = _at; hero.Feet = _at - new Vector3(0, Hero.EyeHeight, 0);
        if (_along >= _long && !_over) { _over = true; world.Veil(() => { if (!ReferenceEquals(world.Role, this)) return; world.Hero.Feet = route[^1]; world.Be(new Walk(), cut: true); }); }
    }
}
