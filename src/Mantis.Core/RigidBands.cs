using System.Numerics;

namespace Mantis.Core;

// The search for parts that may touch. It sweeps along X, and splits the world into bands across X so that a long row
// or a wide field of bodies does not compare everything at the same X. The order of pairs decides the solver's result.
// It is always the order along X, whatever the bands are, so they change the time a tick takes and nothing else.
public sealed partial class RigidWorld
{
    private const int MostBands = 256;
    private int[] _bandOf = [], _bandLast = [], _allNext = [], _allEnd = [], _movingNext = [], _movingEnd = [];
    private int[] _allBanded = [], _movingBanded = [], _partners = new int[64];

    // One part's box, grown by its body's reach.
    private struct SweepBox
    {
        public float MinX, MaxX, MinY, MaxY, MinZ, MaxZ;
        public int Body;
        public bool Dynamic;
    }

    // Each box joins every band it reaches. A band lists its boxes in sweep order. Returns the number of bands.
    private int SortIntoBands(ReadOnlySpan<SweepBox> boxes)
    {
        var (low, width, bands, upward) = ChooseBands(boxes);
        var first = Scratch(ref _bandOf, boxes.Length);
        var last = Scratch(ref _bandLast, boxes.Length);
        var allNext = Scratch(ref _allNext, bands);
        var allEnd = Scratch(ref _allEnd, bands);
        var movingNext = Scratch(ref _movingNext, bands);
        var movingEnd = Scratch(ref _movingEnd, bands);
        allEnd.Clear();
        movingEnd.Clear();
        for (int i = 0; i < boxes.Length; i++)
        {
            ref readonly var box = ref boxes[i];
            first[i] = Band(upward ? box.MinY : box.MinZ);
            last[i] = Band(upward ? box.MaxY : box.MaxZ);
            for (int band = first[i]; band <= last[i]; band++)
            {
                allEnd[band]++;
                if (box.Dynamic) movingEnd[band]++;
            }
        }
        int all = 0, moving = 0;
        for (int band = 0; band < bands; band++)
        {
            (allNext[band], movingNext[band]) = (all, moving);
            (all, moving) = (all + allEnd[band], moving + movingEnd[band]);
            (allEnd[band], movingEnd[band]) = (allNext[band], movingNext[band]);
        }
        var allBanded = Scratch(ref _allBanded, all);
        var movingBanded = Scratch(ref _movingBanded, moving);
        for (int i = 0; i < boxes.Length; i++)
            for (int band = first[i]; band <= last[i]; band++)
            {
                allBanded[allEnd[band]++] = i;
                if (boxes[i].Dynamic) movingBanded[movingEnd[band]++] = i;
            }
        return bands;

        int Band(float at) => bands == 1 ? 0 : Math.Clamp((int)((at - low) / width), 0, bands - 1);
    }

    // Bands across the longer of the two other axes, at least twice as wide as the average box.
    private static (float Low, float Width, int Bands, bool Upward) ChooseBands(ReadOnlySpan<SweepBox> boxes)
    {
        if (boxes.Length < 64) return (0, 1, 1, false);
        var low = new Vector2(float.PositiveInfinity);
        var high = new Vector2(float.NegativeInfinity);
        foreach (ref readonly var box in boxes)
        {
            if (!box.Dynamic) continue;
            low = Vector2.Min(low, new(box.MinY, box.MinZ));
            high = Vector2.Max(high, new(box.MaxY, box.MaxZ));
        }
        if (!(low.X <= high.X)) return (0, 1, 1, false);
        // Scenery counts only as far as the bodies reach.
        double sizeY = 0, sizeZ = 0;
        foreach (ref readonly var box in boxes)
        {
            sizeY += Math.Max(0, Math.Min(box.MaxY, high.X) - Math.Max(box.MinY, low.X));
            sizeZ += Math.Max(0, Math.Min(box.MaxZ, high.Y) - Math.Max(box.MinZ, low.Y));
        }
        int bandsY = Count(high.X - low.X, sizeY / boxes.Length), bandsZ = Count(high.Y - low.Y, sizeZ / boxes.Length);
        bool upward = bandsY > bandsZ;
        int bands = upward ? bandsY : bandsZ;
        float from = upward ? low.X : low.Y, range = upward ? high.X - low.X : high.Y - low.Y;
        return (from, range / bands, bands, upward);

        static int Count(float range, double size) => size > 0 ? (int)Math.Clamp(range / (2 * size), 1, MostBands) : 1;
    }

    // The boxes after this one in the sweep that meet it, in sweep order. Call it once for each box, in that order.
    private ReadOnlySpan<int> Partners(ReadOnlySpan<SweepBox> boxes, int i, int bands)
    {
        ref readonly var box = ref boxes[i];
        int count = 0;
        for (int band = _bandOf[i]; band <= _bandLast[i]; band++)
        {
            // This box is the next one in each of its bands.
            _allNext[band]++;
            if (box.Dynamic) _movingNext[band]++;
            // Two bodies that are not dynamic never collide, so scenery looks only at the dynamic parts after it.
            var list = box.Dynamic
                ? _allBanded.AsSpan(_allNext[band].._allEnd[band])
                : _movingBanded.AsSpan(_movingNext[band].._movingEnd[band]);
            foreach (int j in list)
            {
                ref readonly var next = ref boxes[j];
                if (next.MinX > box.MaxX) break;
                if (box.MinY > next.MaxY || next.MinY > box.MaxY || box.MinZ > next.MaxZ || next.MinZ > box.MaxZ
                    || box.Body == next.Body) continue;
                // Boxes that share several bands meet in the first of them.
                if (bands > 1 && band != Math.Max(_bandOf[i], _bandOf[j])) continue;
                if (count == _partners.Length) Array.Resize(ref _partners, count * 2);
                _partners[count++] = j;
            }
        }
        var partners = _partners.AsSpan(0, count);
        if (_bandLast[i] > _bandOf[i]) partners.Sort();
        return partners;
    }
}
