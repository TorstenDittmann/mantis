using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Convex parts for a sculpture. One hull goes around everything, and the box whose hull covers the most air is cut in two
/// until the parts fit or there are enough of them.
/// </summary>
internal sealed class SculptedParts
{
    // Hulls of round shapes keep the farthest points along these directions, which stays below the limit of a hull.
    private static readonly Double3[] Directions = Around();

    // Air is the deepest air in the hull, and Volume its sum over all samples there.
    private sealed record Box(int X0, int Y0, int Z0, int X1, int Y1, int Z1, RigidShape? Part, double Air, double Volume);

    private readonly double[] _distances;
    private readonly int _x, _y, _z, _wide, _tall, _deep;
    private readonly float _cell;

    private SculptedParts(Sculpture shape, float cell)
    {
        _cell = cell;
        var (min, max) = shape.Bounds;
        (_x, _y, _z) = (Low(min.X), Low(min.Y), Low(min.Z));
        (_wide, _tall, _deep) = (High(max.X) - _x + 1, High(max.Y) - _y + 1, High(max.Z) - _z + 1);
        _distances = new double[_wide * _tall * _deep];
        for (int z = 0, i = 0; z < _deep; z++)
            for (int y = 0; y < _tall; y++)
                for (int x = 0; x < _wide; x++, i++) _distances[i] = shape.Distance(Place(x, y, z));

        int Low(float v) => (int)MathF.Floor(v / cell) - 1;
        int High(float v) => (int)MathF.Ceiling(v / cell) + 1;
    }

    /// <summary>The parts, and the farthest that they lie from the surface.</summary>
    public static (RigidShape[] Parts, double Error) Of(Sculpture shape, float cell, int most)
    {
        var grid = new SculptedParts(shape, cell);
        var boxes = new List<Box> { grid.Fit(0, 0, 0, grid._wide - 1, grid._tall - 1, grid._deep - 1) };
        while (boxes.Count < most)
        {
            int worst = -1;
            for (int i = 0; i < boxes.Count; i++)
                if (boxes[i].Air > .5 * cell && (worst < 0 || boxes[i].Volume > boxes[worst].Volume)) worst = i;
            if (worst < 0 || grid.Split(boxes[worst]) is not var (a, b)) break;
            boxes[worst] = a;
            boxes.Insert(worst + 1, b);
        }
        for (int i = 0; i < boxes.Count; i++) boxes[i] = grid.Fit(boxes[i].X0, boxes[i].Y0, boxes[i].Z0, boxes[i].X1, boxes[i].Y1, boxes[i].Z1, true);
        var parts = ShapeParts.Solid(boxes.Select(b => b.Part));
        // Air between the samples can lie up to half a cell deeper.
        return (parts, Math.Max(boxes.Max(b => b.Air) + .5 * cell, grid.Bare(parts)));
    }

    private Vector3 Place(int x, int y, int z) => new((_x + x) * _cell, (_y + y) * _cell, (_z + z) * _cell);

    private double At(int x, int y, int z) => _distances[(z * _tall + y) * _wide + x];

    // The best of three cuts along each axis: the one after which the halves cover the least air.
    private (Box, Box)? Split(Box box)
    {
        (Box, Box)? best = null;
        double least = double.PositiveInfinity;
        for (int axis = 0; axis < 3; axis++)
            for (int quarter = 1; quarter < 4; quarter++)
            {
                int low = axis == 0 ? box.X0 : axis == 1 ? box.Y0 : box.Z0, high = axis == 0 ? box.X1 : axis == 1 ? box.Y1 : box.Z1;
                int cut = low + (high - low) * quarter / 4;
                if (cut - low < 2 || high - cut < 2) continue;
                var a = Fit(box.X0, box.Y0, box.Z0, axis == 0 ? cut : box.X1, axis == 1 ? cut : box.Y1, axis == 2 ? cut : box.Z1);
                var b = Fit(axis == 0 ? cut : box.X0, axis == 1 ? cut : box.Y0, axis == 2 ? cut : box.Z0, box.X1, box.Y1, box.Z1);
                double air = a.Volume + b.Volume;
                if (air < least) (least, best) = (air, (a, b));
            }
        return best;
    }

    // The hull of what is solid between two corners of the grid, which both belong to it. The careful one leaves less out.
    private Box Fit(int x0, int y0, int z0, int x1, int y1, int z1, bool careful = false)
    {
        var points = new List<Double3>();
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double d = At(x, y, z);
                    var at = new Double3(Place(x, y, z));
                    if (d < 0 && (x == x0 || y == y0 || z == z0 || x == x1 || y == y1 || z == z1)) points.Add(at);
                    if (x < x1) Cross(x + 1, y, z);
                    if (y < y1) Cross(x, y + 1, z);
                    if (z < z1) Cross(x, y, z + 1);

                    void Cross(int i, int j, int k)
                    {
                        double other = At(i, j, k);
                        if (d < 0 == other < 0) return;
                        points.Add(at + (new Double3(Place(i, j, k)) - at) * (d / (d - other)));
                    }
                }
        List<Double3> far = [];
        RigidShape? part = null;
        // Points that almost lie on one plane can defeat a hull. Fewer of them are farther apart.
        for (int step = 1; points.Count > 0 && step <= 4; step++)
        {
            far = Farthest(points, step);
            if (Hull(far, out part)) break;
        }
        while (careful && part is { } rough && far.Count < ConvexHull.MaxVertices)
        {
            var next = points.MaxBy(p => Outside(rough, p.Single));
            if (!(Outside(rough, next.Single) > .02 * _cell)) break;
            far.Add(next);
            if (!Hull(far, out var better)) break;
            part = better;
        }
        double air = 0, volume = 0;
        if (part is { } hull)
            for (int z = z0; z <= z1; z++)
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (At(x, y, z) is var d && d > 0 && Outside(hull, Place(x, y, z)) < 0) (air, volume) = (Math.Max(air, d), volume + d);
        return new(x0, y0, z0, x1, y1, z1, part, air, volume);
    }

    private static bool Hull(List<Double3> points, out RigidShape? part)
    {
        try
        {
            part = ShapeParts.Hull([.. points]);
            return true;
        }
        catch (ArgumentException)
        {
            part = null;
            return false;
        }
    }

    // One point along every direction, or along every second, third or fourth.
    private static List<Double3> Farthest(List<Double3> points, int step)
    {
        var far = new List<Double3>();
        for (int i = 0; i < Directions.Length; i += step)
        {
            var way = Directions[i];
            Double3 best = points[0];
            double most = double.NegativeInfinity;
            foreach (var p in points)
                if (Double3.Dot(p, way) is var along && along > most) (most, best) = (along, p);
            if (!far.Contains(best)) far.Add(best);
        }
        return far;
    }

    // How far a place lies outside a hull, negative inside.
    private static double Outside(RigidShape part, Vector3 at)
    {
        var p = new Double3(at) - new Double3(part.Position);
        double most = double.NegativeInfinity;
        for (int f = 0; f < part.Hull!.FaceCount; f++) most = Math.Max(most, Double3.Dot(new(part.Hull.Normals[f]), p) - part.Hull.Offsets[f]);
        return most;
    }

    // The deepest that anything solid sticks out of all parts.
    private double Bare(RigidShape[] parts)
    {
        double most = 0;
        for (int z = 0; z < _deep; z++)
            for (int y = 0; y < _tall; y++)
                for (int x = 0; x < _wide; x++)
                {
                    if (!(At(x, y, z) < 0)) continue;
                    var at = Place(x, y, z);
                    // The surface lies this much farther out than the sample.
                    double near = parts.Min(p => Outside(p, at));
                    if (At(x, y, z) > -_cell) near -= At(x, y, z);
                    most = Math.Max(most, near);
                }
        return most;
    }

    // The middles of the sides and edges of a cube, its corners, and the places between a side and its corners: 50 in all.
    private static Double3[] Around()
    {
        var ways = new List<Double3>();
        for (int z = -2; z <= 2; z++)
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    int most = Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z))), sum = Math.Abs(x) + Math.Abs(y) + Math.Abs(z);
                    if (most == 2 && sum is (2 or 4 or 6)) ways.Add(new Double3(x, y, z).Unit());
                }
        return [.. ways];
    }
}
