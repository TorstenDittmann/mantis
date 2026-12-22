using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Chooses the lights that get a shadow and gives each one its tiles in the shadow atlas. The choice and the fade
/// depend only on the current scene, so a seek shows the shadows that playing up to the tick shows. Only the tile a
/// light lands on depends on earlier frames: a light that has not moved keeps its tiles, so hosts can keep their depth.
/// </summary>
internal sealed class LocalShadowSlots
{
    private const int Columns = LocalLightBuffer.Columns;
    // A shadow fades in while its light's score rises from the one that would lose the place to half as much again.
    private const float FadeBand = .35f;
    // Below this the shadow is invisible, so the light gives up its tiles.
    private const float Faintest = 1e-3f;

    // What the depth in a light's tiles depends on, besides the casters.
    private readonly record struct Shape(Vector3 Position, float Range, bool Spot, Vector3 Direction, float Angle);
    private struct Slot
    {
        public Shape Shape;
        public bool Known, Claimed;
    }

    /// <summary>Tiles in use, in light order, and the light each belongs to.</summary>
    public int[] Tiles { get; } = new int[LocalLight.ShadowFaceLimit];
    public int[] TileLights { get; } = new int[LocalLight.ShadowFaceLimit];
    public Matrix4x4[] Matrices { get; } = new Matrix4x4[LocalLight.ShadowFaceLimit];
    public int Faces { get; private set; }
    public int Dropped { get; private set; }
    public int Rows { get; private set; } = LocalLightBuffer.MinRows;

    // Slot n starts in row n % Rows and column n / Rows. A point light takes a whole row, so its slot is the row.
    private readonly Slot[] _slots = new Slot[LocalLight.ShadowFaceLimit];
    private readonly bool[] _taken = new bool[LocalLight.ShadowFaceLimit];
    private readonly float[] _strength = new float[LocalLight.Limit];
    private readonly int[] _slotOf = new int[LocalLight.Limit];
    private readonly int[] _order = new int[LocalLight.Limit];
    private readonly float[] _score = new float[LocalLight.Limit];
    private readonly bool[] _seen = new bool[LocalLight.Limit];
    private readonly int[] _winners = new int[LocalLight.ShadowFaceLimit];

    public float Strength(int light) => _strength[light];

    /// <summary>
    /// The light record's shadow component: the slot plus one, then the part of the shadow that has faded away as a
    /// fraction. Zero without a shadow.
    /// </summary>
    public float Setting(int light) => _strength[light] == 0 ? 0 : _slotOf[light] + 1 + (1 - _strength[light]);

    public void Update(Scene scene)
    {
        if (scene.LocalShadowBudget < 0)
            throw new ArgumentOutOfRangeException(nameof(scene), "Expected a nonnegative Scene.LocalShadowBudget.");
        int budget = Math.Min(scene.LocalShadowBudget, LocalLight.ShadowFaceLimit);
        int rows = Math.Max(LocalLightBuffer.MinRows, (budget + Columns - 1) / Columns);
        if (rows != Rows) Array.Clear(_slots);
        Rows = rows;
        var lights = scene.LocalLights;
        int winners = Choose(scene, lights, budget);
        Place(lights, winners);
        Faces = 0;
        for (int i = 0; i < lights.Length; i++)
            if (_strength[i] > 0) Project(lights[i], i);
    }

    private static int FacesOf(in LocalLight light) => light.IsSpot ? 1 : Columns;

    // Rank the lights that ask by their score and admit them while they fit. A light's strength follows from the score
    // at which it would lose its place. That score moves continuously with every light, so no shadow pops. The price is
    // that two lights with equal scores and room for one both go without.
    private int Choose(Scene scene, LocalLight[] lights, int budget)
    {
        Array.Clear(_strength);
        Dropped = 0;
        int count = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i].Casts) continue;
            float score = Score(scene, lights[i], out _seen[i]);
            if (score <= 0) continue;
            _score[count] = -score;
            _order[count++] = i;
        }
        Array.Sort(_score, _order, 0, count);
        int winners = 0, before = 0;
        for (int rank = 0; rank < count; rank++)
        {
            int faces = FacesOf(lights[_order[rank]]);
            float strength = 0;
            if (before + faces <= budget)
            {
                strength = 1;
                int used = before + faces;
                for (int next = rank + 1; next < count; next++)
                {
                    used += FacesOf(lights[_order[next]]);
                    if (used <= budget) continue;
                    float t = Math.Clamp((1 - _score[next] / _score[rank]) / FadeBand, 0, 1);
                    strength = t * t * (3 - 2 * t);
                    break;
                }
            }
            before += faces;
            // Nothing on screen reads the shadow of a light outside the view. It keeps its claim but costs no tiles.
            if (!_seen[_order[rank]]) continue;
            if (strength > Faintest)
            {
                _strength[_order[rank]] = strength;
                _winners[winners++] = _order[rank];
            }
            else Dropped++;
        }
        return winners;
    }

    // Brightness times size on screen, less the further the light lies outside the view. Lights out of sight take part,
    // or turning past one would free its place at once and pop the shadow of another.
    private static float Score(Scene scene, in LocalLight light, out bool seen)
    {
        var eye = scene.Lighting.GetValueOrDefault().EyeTime;
        float weight = Weight(light, scene.ViewProjection, new(eye.X, eye.Y, eye.Z), out seen);
        foreach (var view in scene.Views)
        {
            weight = MathF.Max(weight, Weight(light, view.ViewProjection, view.Eye, out bool also));
            seen |= also;
        }
        return MathF.Sqrt(Vector3.Dot(light.Intensity, new(.2126f, .7152f, .0722f))) * weight;
    }

    private static float Weight(in LocalLight light, in Matrix4x4 vp, Vector3 eye, out bool seen)
    {
        var x = new Vector4(vp.M11, vp.M21, vp.M31, vp.M41);
        var y = new Vector4(vp.M12, vp.M22, vp.M32, vp.M42);
        var z = new Vector4(vp.M13, vp.M23, vp.M33, vp.M43);
        var w = new Vector4(vp.M14, vp.M24, vp.M34, vp.M44);
        var center = new Vector4(light.Position, 1);
        float r2 = light.Range * light.Range, d2 = Vector3.DistanceSquared(eye, light.Position);
        // The largest distance outside a plane, in units of the range.
        float beside = MathF.Max(MathF.Max(Outside(w + x, light.Range), Outside(w - x, light.Range)),
            MathF.Max(Outside(w + y, light.Range), Outside(w - y, light.Range)));
        seen = beside <= 1 && Outside(z, light.Range) <= 1 && Outside(w - z, light.Range) <= 1;
        // About the sine of the angle between the light and the edge of the view. The range keeps it from swinging
        // around as the eye passes a lamp. The exponential fades a turn at the same speed near and far.
        float turned = MathF.Max(beside, 0) * light.Range / MathF.Sqrt(d2 + .25f * r2);
        return MathF.Exp(-2 * MathF.Min(turned, 1)) * r2 / (r2 + d2);

        float Outside(Vector4 plane, float range)
        {
            float length = new Vector3(plane.X, plane.Y, plane.Z).Length();
            return length > 0 ? -Vector4.Dot(center, plane) / (length * range) : -1;
        }
    }

    private void Place(LocalLight[] lights, int winners)
    {
        for (int n = 0; n < _slots.Length; n++) _slots[n].Claimed = false;
        Array.Clear(_taken);
        // Up to one light per row, every light starts a row of its own. Surfaces prepared for four rows rely on it.
        bool roomy = winners <= Rows;
        for (int k = 0; k < winners; k++)
        {
            int light = _winners[k];
            var shape = ShapeOf(lights[light]);
            _slotOf[light] = -1;
            for (int n = 0; n < (roomy ? Rows : Rows * Columns); n++)
            {
                if (!_slots[n].Known || _slots[n].Claimed || _slots[n].Shape != shape) continue;
                Claim(light, n, shape);
                break;
            }
        }
        if (Fill(lights, winners, roomy)) return;
        // Lone spotlights hold the rows a point light needs. Start over with whole rows first, which always fits.
        Array.Clear(_slots);
        Array.Clear(_taken);
        for (int k = 0; k < winners; k++) _slotOf[_winners[k]] = -1;
        if (!Fill(lights, winners, roomy)) throw new InvalidOperationException("The shadow atlas has no room for its lights.");
    }

    private bool Fill(LocalLight[] lights, int winners, bool roomy)
    {
        foreach (bool spot in (ReadOnlySpan<bool>)[false, true])
            for (int k = 0; k < winners; k++)
            {
                int light = _winners[k];
                if (_slotOf[light] >= 0 || lights[light].IsSpot != spot) continue;
                int slot = Free(spot && !roomy);
                if (slot < 0) return false;
                Claim(light, slot, ShapeOf(lights[light]));
            }
        return true;
    }

    // An unused row, or a single tile counted from the end of the atlas.
    private int Free(bool single)
    {
        if (single)
        {
            for (int tile = Rows * Columns - 1; tile >= 0; tile--)
                if (!_taken[tile]) return tile / Columns + Rows * (tile % Columns);
            return -1;
        }
        for (int row = 0; row < Rows; row++)
            if (!_taken.AsSpan(row * Columns, Columns).Contains(true)) return row;
        return -1;
    }

    private void Claim(int light, int slot, in Shape shape)
    {
        int row = slot % Rows, column = slot / Rows, count = shape.Spot ? 1 : Columns;
        _taken.AsSpan(row * Columns + column, count).Fill(true);
        // Forget the lights that last used these tiles.
        for (int i = 0; i < count; i++) _slots[row + Rows * (column + i)].Known = false;
        if (!_slots[row].Shape.Spot && !_slots[row].Claimed) _slots[row].Known = false;
        _slots[slot] = new Slot { Shape = shape, Known = true, Claimed = true };
        _slotOf[light] = slot;
    }

    private static Shape ShapeOf(in LocalLight light) => new(light.Position, light.Range, light.IsSpot,
        light.IsSpot ? light.Direction : default, light.IsSpot ? light.OuterAngle : 0);

    private void Project(in LocalLight light, int index)
    {
        int slot = _slotOf[index], first = slot % Rows * Columns + slot / Rows;
        float fov = light.IsSpot ? light.OuterAngle * 2 : MathF.PI / 2;
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(fov, 1, MathF.Min(.02f, light.Range * .005f), light.Range);
        for (int face = 0; face < FacesOf(light); face++)
        {
            var forward = light.IsSpot ? Vector3.Normalize(light.Direction) : face switch
            {
                0 => Vector3.UnitX, 1 => -Vector3.UnitX,
                2 => Vector3.UnitY, 3 => -Vector3.UnitY,
                4 => Vector3.UnitZ, _ => -Vector3.UnitZ
            };
            var up = MathF.Abs(forward.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
            Tiles[Faces] = first + face;
            TileLights[Faces++] = index;
            Matrices[first + face] = Matrix4x4.CreateLookTo(light.Position, forward, up) * projection;
        }
    }
}
