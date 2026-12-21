using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Static loads in a standing structure. Every piece is rigid and every bond is an elastic seam that resists
/// stretching, sliding, bending and twisting. The solver finds the small displacements that balance gravity, so each
/// bond's force and moment follow the real load path, and removing a support shifts its load to the others. It factors
/// the stiffness matrix within its skyline, in double precision and with only basic arithmetic in a fixed order.
/// </summary>
internal sealed class StructureSolver
{
    private const double ShearStiffness = .4;

    private readonly StructureDesign _design;
    private readonly StructureDesign.Seam[] _seams;
    private readonly Link[] _links;
    // Displacements by piece. The other arrays follow the order of elimination.
    private readonly double[] _x;
    private readonly int[] _place;
    private readonly List<int> _order = [];
    private double[] _matrix = [], _y = [];
    private int[] _first = [], _row = [];

    public StructureSolver(StructureDesign design)
    {
        _design = design;
        _seams = design.Seams;
        _x = new double[design.Pieces.Count * 6];
        _place = new int[design.Pieces.Count];
        _links = new Link[_seams.Length];
        for (int i = 0; i < _seams.Length; i++)
        {
            var s = _seams[i];
            var (point, normal) = (s.Shape.Point, s.Shape.Normal);
            Vector3 armA = s.A < 0 ? default : point - design.Pieces[s.A].Position, armB = point - design.Pieces[s.B].Position;
            // Each half of the span between the two centers deforms with the seam's section.
            double span = Math.Max(Math.Abs(RigidMath.Dot(armB, normal)) + Math.Abs(RigidMath.Dot(armA, normal)), 1e-2);
            double i1 = s.Shape.Inertia1, i2 = s.Shape.Inertia2;
            _links[i] = new()
            {
                A = s.A, B = s.B, ArmA = new(armA), ArmB = new(armB), N = new(normal), T1 = new(s.Shape.Tangent1), T2 = new(s.Shape.Tangent2),
                Stretch = s.Shape.Area / span, Slide = ShearStiffness * s.Shape.Area / span,
                Bend1 = i1 / span, Bend2 = i2 / span, Twist = ShearStiffness * (i1 + i2) / span
            };
        }
    }

    /// <summary>
    /// Solve one connected group and write how close each of its bonds is to failure. One means that it fails.
    /// </summary>
    public void Solve(List<int> pieces, List<int> bonds, Vector3 gravity, ReadOnlySpan<float> health, Span<float> stress)
    {
        Sort(pieces, bonds);
        int count = pieces.Count, size = count * 6;
        if (_y.Length < size)
        {
            _y = new double[size];
            _first = new int[size];
            _row = new int[size];
        }
        // Each row runs from its first neighbor to the diagonal.
        for (int k = 0; k < size; k++) _first[k] = k / 6 * 6;
        foreach (int i in bonds)
        {
            if (_links[i].A < 0) continue;
            int a = _place[_links[i].A], b = _place[_links[i].B];
            if (a > b) (a, b) = (b, a);
            for (int k = 0; k < 6; k++) _first[b * 6 + k] = Math.Min(_first[b * 6 + k], a * 6);
        }
        int length = 0;
        for (int k = 0; k < size; k++)
        {
            // The offset of column zero, so that an element lies at _row[k] + column.
            _row[k] = length - _first[k];
            length += k - _first[k] + 1;
        }
        if (_matrix.Length < length) _matrix = new double[length];
        else Array.Clear(_matrix, 0, length);
        foreach (int i in bonds) Assemble(_links[i]);
        for (int at = 0; at < count; at++)
        {
            var piece = _design.Pieces[_order[at]];
            double mass = (double)piece.Hull.Volume * piece.Material.Density;
            (_y[at * 6], _y[at * 6 + 1], _y[at * 6 + 2]) = (mass * gravity.X, mass * gravity.Y, mass * gravity.Z);
            _y[at * 6 + 3] = _y[at * 6 + 4] = _y[at * 6 + 5] = 0;
        }
        Eliminate(size);
        for (int k = 0; k < size; k++) _x[_order[k / 6] * 6 + k % 6] = _y[k];
        foreach (int i in bonds) stress[i] = Load(_links[i], _seams[i]) / health[i];
    }

    // The largest ratio of stress to strength over the section.
    private float Load(in Link link, in StructureDesign.Seam seam)
    {
        var (force, moment) = Reaction(link, _x);
        var shape = seam.Shape;
        double area = shape.Area, pull = D3.Dot(force, link.N) / area;
        double bend = Math.Abs(D3.Dot(moment, link.T1)) * shape.Reach1 / shape.Inertia1 + Math.Abs(D3.Dot(moment, link.T2)) * shape.Reach2 / shape.Inertia2;
        double s1 = D3.Dot(force, link.T1), s2 = D3.Dot(force, link.T2);
        double slide = Math.Sqrt(s1 * s1 + s2 * s2) / area;
        double reach = Math.Sqrt((double)shape.Reach1 * shape.Reach1 + (double)shape.Reach2 * shape.Reach2);
        slide += Math.Abs(D3.Dot(moment, link.N)) * reach / ((double)shape.Inertia1 + shape.Inertia2);
        // Pressure adds friction, which is what holds dry masonry.
        double grip = seam.Shear + .6 * Math.Max(-pull, 0);
        return (float)Math.Max(slide / grip, Math.Max((pull + bend) / seam.Tension, (bend - pull) / seam.Compression));
    }

    // The force and moment that the bond puts on A. The opposite acts on B.
    private static (D3 Force, D3 Moment) Reaction(in Link link, double[] x)
    {
        D3 move = Read(x, link.B * 6), turn = Read(x, link.B * 6 + 3);
        move += D3.Cross(turn, link.ArmB);
        if (link.A >= 0)
        {
            D3 turnA = Read(x, link.A * 6 + 3);
            move -= Read(x, link.A * 6) + D3.Cross(turnA, link.ArmA);
            turn -= turnA;
        }
        return Reaction(link, move, turn);
    }

    private static (D3 Force, D3 Moment) Reaction(in Link link, D3 move, D3 turn)
    {
        double along = D3.Dot(move, link.N), about = D3.Dot(turn, link.N);
        var force = link.N * ((link.Stretch - link.Slide) * along) + move * link.Slide;
        var moment = link.T1 * (link.Bend1 * D3.Dot(turn, link.T1)) + link.T2 * (link.Bend2 * D3.Dot(turn, link.T2)) + link.N * (link.Twist * about);
        return (force, moment);
    }

    private static D3 Read(double[] x, int at) => new(x[at], x[at + 1], x[at + 2]);

    // Breadth first from a far end keeps neighbors close, which keeps the rows short.
    private void Sort(List<int> pieces, List<int> bonds)
    {
        var near = new Dictionary<int, List<int>>(pieces.Count);
        foreach (int p in pieces) near[p] = [];
        foreach (int i in bonds)
        {
            if (_links[i].A < 0) continue;
            near[_links[i].A].Add(_links[i].B);
            near[_links[i].B].Add(_links[i].A);
        }
        int start = pieces[0];
        for (int pass = 0; pass < 3; pass++)
        {
            foreach (int p in pieces) _place[p] = -1;
            _order.Clear();
            _order.Add(start);
            _place[start] = 0;
            for (int next = 0; next < _order.Count; next++)
                foreach (int q in near[_order[next]])
                {
                    if (_place[q] >= 0) continue;
                    _place[q] = _order.Count;
                    _order.Add(q);
                }
            start = _order[^1];
        }
    }

    // Add one bond's stiffness to the lower triangle, one unit motion at a time.
    private void Assemble(in Link link)
    {
        for (int side = link.A < 0 ? 1 : 0; side < 2; side++)
            for (int k = 0; k < 6; k++)
            {
                D3 unit = new(k % 3 == 0 ? 1 : 0, k % 3 == 1 ? 1 : 0, k % 3 == 2 ? 1 : 0);
                D3 move = k < 3 ? unit : D3.Cross(unit, side == 0 ? link.ArmA : link.ArmB), turn = k < 3 ? default : unit;
                if (side == 0) (move, turn) = (move * -1, turn * -1);
                var (force, moment) = Reaction(link, move, turn);
                int column = _place[side == 0 ? link.A : link.B] * 6 + k;
                Add(_place[link.B] * 6, column, force, moment + D3.Cross(link.ArmB, force));
                if (link.A >= 0) Add(_place[link.A] * 6, column, force * -1, (moment + D3.Cross(link.ArmA, force)) * -1);
            }
    }

    private void Add(int row, int column, D3 force, D3 moment)
    {
        ReadOnlySpan<double> values = [force.X, force.Y, force.Z, moment.X, moment.Y, moment.Z];
        for (int k = 0; k < 6; k++)
            if (row + k >= column) _matrix[_row[row + k] + column] += values[k];
    }

    // Cholesky factorization within the skyline, then both substitutions.
    private void Eliminate(int size)
    {
        var m = _matrix.AsSpan();
        for (int i = 0; i < size; i++)
        {
            int rowI = _row[i], firstI = _first[i];
            for (int j = firstI; j < i; j++)
            {
                int rowJ = _row[j], from = Math.Max(firstI, _first[j]);
                double sum = m[rowI + j] - Dot(m.Slice(rowI + from, j - from), m.Slice(rowJ + from, j - from));
                m[rowI + j] = sum / m[rowJ + j];
            }
            var row = m.Slice(rowI + firstI, i - firstI);
            m[rowI + i] = Math.Sqrt(Math.Max(m[rowI + i] - Dot(row, row), 1e-18));
            _y[i] = (_y[i] - Dot(row, _y.AsSpan(firstI, i - firstI))) / m[rowI + i];
        }
        for (int i = size - 1; i >= 0; i--)
        {
            int rowI = _row[i];
            _y[i] /= m[rowI + i];
            for (int j = _first[i]; j < i; j++) _y[j] -= m[rowI + j] * _y[i];
        }
    }

    // Four running sums, always added up in the same order.
    private static double Dot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        double s0 = 0, s1 = 0, s2 = 0, s3 = 0;
        int i = 0;
        for (; i + 4 <= a.Length && i + 4 <= b.Length; i += 4)
        {
            s0 += a[i] * b[i];
            s1 += a[i + 1] * b[i + 1];
            s2 += a[i + 2] * b[i + 2];
            s3 += a[i + 3] * b[i + 3];
        }
        for (; i < a.Length; i++) s0 += a[i] * b[i];
        return s0 + s1 + (s2 + s3);
    }

    private struct Link
    {
        public int A, B;
        public D3 ArmA, ArmB, N, T1, T2;
        public double Stretch, Slide, Bend1, Bend2, Twist;
    }

    private readonly record struct D3(double X, double Y, double Z)
    {
        public D3(Vector3 v) : this(v.X, v.Y, v.Z) { }
        public static D3 operator +(D3 a, D3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static D3 operator -(D3 a, D3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static D3 operator *(D3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
        public static double Dot(D3 a, D3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static D3 Cross(D3 a, D3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }
}
