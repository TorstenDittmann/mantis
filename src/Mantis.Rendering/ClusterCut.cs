using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>What one instance looks like from one view: planes and depth in model units, so groups need no transform.</summary>
internal readonly struct ClusterView
{
    private readonly Vector4 _w, _near;
    private readonly float _wLength, _nearLength, _errorPerW, _ahead;
    private readonly Planes _planes;
    private readonly bool _flat, _cull;
    private readonly Matrix4x4 _model;
    private readonly Vector3 _eye;
    private readonly float _stretch, _scale;

    [System.Runtime.CompilerServices.InlineArray(6)]
    private struct Planes { private Vector4 _first; }

    /// <param name="error">Allowed error in world units per unit of clip W, see <see cref="LodProjection"/>.</param>
    /// <param name="cull">Leave out what lies outside the view.</param>
    /// <param name="ahead">Choose as if the camera were this much closer, in world units.</param>
    /// <param name="pad">How much wider than the view to keep, in clip units per W, for a jittered camera.</param>
    public ClusterView(in Matrix4x4 model, in Matrix4x4 view, float error, bool cull, float ahead = 0, float pad = 0)
    {
        Vector4 x = new(view.M11, view.M21, view.M31, view.M41), y = new(view.M12, view.M22, view.M32, view.M42),
            z = new(view.M13, view.M23, view.M33, view.M43), w = new(view.M14, view.M24, view.M34, view.M44);
        _flat = w.AsVector3() == Vector3.Zero;
        (_w, _near, _cull) = (Local(model, w), Local(model, z), cull);
        (_wLength, _nearLength) = (_w.AsVector3().Length(), _near.AsVector3().Length());
        float stretch = LodProjection.Stretch(new(model.M11, model.M12, model.M13), new(model.M21, model.M22, model.M23), new(model.M31, model.M32, model.M33));
        _errorPerW = stretch > 0 ? error / stretch : 0;
        (_model, _stretch, _scale) = (model, stretch, w.AsVector3().Length());
        _ahead = ahead * _scale;
        if (!_flat)
        {
            // The eye is where the planes in the middle of the picture and the one of W meet.
            Vector3 a = x.AsVector3(), b = y.AsVector3(), c = w.AsVector3(), bc = Vector3.Cross(b, c);
            _eye = -(x.W * bc + y.W * Vector3.Cross(c, a) + w.W * Vector3.Cross(a, b)) / Vector3.Dot(a, bc);
        }
        var wide = w * (1 + pad);
        ReadOnlySpan<Vector4> planes = [wide + x, wide - x, wide + y, wide - y, z, w - z];
        for (int i = 0; i < 6; i++)
        {
            var p = Local(model, planes[i]);
            float length = p.AsVector3().Length();
            _planes[i] = length > 0 ? p / length : new(0, 0, 0, p.W >= 0 ? float.MaxValue : float.MinValue);
        }
    }

    // A plane p for row vectors in world space is model * p in model space.
    private static Vector4 Local(in Matrix4x4 model, Vector4 p) => new(
        model.M11 * p.X + model.M12 * p.Y + model.M13 * p.Z,
        model.M21 * p.X + model.M22 * p.Y + model.M23 * p.Z,
        model.M31 * p.X + model.M32 * p.Y + model.M33 * p.Z,
        model.M41 * p.X + model.M42 * p.Y + model.M43 * p.Z + p.W);

    private static float At(in Vector4 plane, Vector3 p) => Vector3.Dot(plane.AsVector3(), p) + plane.W;

    public bool Sees(Vector3 center, float radius)
    {
        return !_cull || Inside(center, radius);
    }

    private bool Inside(Vector3 center, float radius)
    {
        for (int i = 0; i < 6; i++) if (At(_planes[i], center) < -radius) return false;
        return true;
    }

    /// <summary>
    /// The largest error in model units that this view does not show, at the nearest point of a ball. Beside and behind
    /// the camera the distance to the eye counts, because depth would ask for every triangle there.
    /// </summary>
    public float Allowed(Vector3 center, float radius)
    {
        if (_flat) return _w.W * _errorPerW;
        if (!Inside(center, radius))
            return MathF.Max(0, (Vector3.Distance(Vector3.Transform(center, _model), _eye) - radius * _stretch) * _scale - _ahead) * _errorPerW;
        if (At(_near, center) - _nearLength * radius <= 0) return 0;
        return MathF.Max(0, At(_w, center) - _wLength * radius - _ahead) * _errorPerW;
    }
}

/// <summary>
/// Chooses the clusters of one instance. A group is open when it is there, all groups with its simplified version are
/// open and the view would show the error of that version. Every cluster of an open group is drawn unless the finer
/// group behind it is open too. That covers the surface exactly once for any set of loaded groups.
/// </summary>
internal sealed class ClusterCut
{
    private int[] _tally = [], _stamp = [];
    private bool[] _open = [];
    private readonly List<int> _groups = [];
    private int _run;

    /// <summary>The open groups of the last run. A group follows the groups it depends on.</summary>
    public ReadOnlySpan<int> Groups => CollectionsMarshal.AsSpan(_groups);

    private void Begin(ClusterGeometry geometry)
    {
        if (_tally.Length < geometry.Groups.Length)
        {
            (_tally, _stamp, _open) = (new int[geometry.Groups.Length], new int[geometry.Groups.Length], new bool[geometry.Groups.Length]);
            _run = 0;
        }
        if (_run == int.MaxValue)
        {
            Array.Clear(_stamp);
            _run = 0;
        }
        _run++;
        _groups.Clear();
    }

    private bool IsOpen(int group) => _stamp[group] == _run && _open[group];

    /// <summary>Find the open groups. Ready says which are there, or is empty for all.</summary>
    public void Open(ClusterGeometry geometry, in ClusterView view, ReadOnlySpan<bool> ready)
    {
        Begin(geometry);
        var groups = geometry.Groups;
        for (int g = 0; g < geometry.Coarsest; g++) if (ready.IsEmpty || ready[g]) Add(g, view);
        for (int next = 0; next < _groups.Count; next++)
        {
            ref readonly var group = ref groups[_groups[next]];
            foreach (ref readonly var cluster in geometry.Clusters.AsSpan(group.First, group.Count))
            {
                int finer = cluster.Finer;
                if (finer < 0) continue;
                if (_stamp[finer] != _run) (_stamp[finer], _tally[finer], _open[finer]) = (_run, 0, false);
                // Its last cluster was reached, so everything that holds the simplified version is open.
                if (++_tally[finer] != groups[finer].Outputs || !ready.IsEmpty && !ready[finer]) continue;
                if (groups[finer].Error > view.Allowed(groups[finer].Center, groups[finer].Radius)) Add(finer, view);
            }
        }

        void Add(int g, in ClusterView view)
        {
            // Everything below a group lies inside its ball.
            if (!view.Sees(geometry.Groups[g].Center, geometry.Groups[g].Radius)) return;
            (_stamp[g], _open[g]) = (_run, true);
            _groups.Add(g);
        }
    }

    /// <summary>List the clusters to draw after <see cref="Open"/>. Returns their triangles.</summary>
    public int Clusters(ClusterGeometry geometry, in ClusterView view, List<(int Group, int Cluster)> into)
    {
        int triangles = 0;
        foreach (int g in _groups)
        {
            ref readonly var group = ref geometry.Groups[g];
            for (int c = group.First; c < group.First + group.Count; c++)
            {
                ref readonly var cluster = ref geometry.Clusters[c];
                if (cluster.Finer >= 0 && IsOpen(cluster.Finer) || !view.Sees(cluster.Center, cluster.Radius)) continue;
                into.Add((g, c));
                triangles += cluster.Triangles;
            }
        }
        return triangles;
    }
}

/// <summary>
/// What to load for a view. Each group gets the largest score that any instance gives it, and a group never scores more
/// than those it depends on. So the best groups that fit a budget are always a set that can be drawn.
/// </summary>
internal sealed class ClusterWants
{
    private const float Visible = 2e6f, Near = 1e6f, Most = 9e5f;
    private readonly ClusterCut _cut = new();
    private float[] _scores = [], _own = [];
    private readonly List<int> _found = [];

    /// <summary>Groups that some instance needs, in no useful order.</summary>
    public ReadOnlySpan<int> Found => CollectionsMarshal.AsSpan(_found);
    public float Score(int group) => _scores[group];
    /// <summary>Whether the view needs the group now, not only soon.</summary>
    public static bool Now(float score) => score >= Near;
    public static bool InView(float score) => score >= Visible;

    /// <summary>Start over for a new view.</summary>
    public void Clear()
    {
        foreach (int g in _found) _scores[g] = 0;
        _found.Clear();
    }

    /// <summary>Add what these instances need. One object serves one geometry.</summary>
    public void Find(ClusterGeometry geometry, ReadOnlySpan<Instance> instances, in Matrix4x4 view, float error, float ahead)
    {
        if (_scores.Length < geometry.Groups.Length) (_scores, _own) = (new float[geometry.Groups.Length], new float[geometry.Groups.Length]);
        foreach (ref readonly var instance in instances)
        {
            var now = new ClusterView(instance.Model, view, error, cull: true);
            var soon = ahead > 0 ? new ClusterView(instance.Model, view, error, cull: false, ahead) : new(instance.Model, view, error, cull: false);
            _cut.Open(geometry, soon, []);
            foreach (int g in _cut.Groups)
            {
                ref readonly var group = ref geometry.Groups[g];
                float score = 3e6f;
                if (g >= geometry.Coarsest)
                {
                    float limit = now.Allowed(group.Center, group.Radius);
                    float ratio = limit > 0 ? MathF.Min(group.Error / limit, Most) : Most;
                    score = ratio > 1 ? ratio + (now.Sees(group.Center, group.Radius) ? Visible : Near) : ratio;
                    foreach (int parent in geometry.Parents[g]) score = MathF.Min(score, _own[parent]);
                }
                _own[g] = score;
                if (_scores[g] == 0) _found.Add(g);
                _scores[g] = MathF.Max(_scores[g], score);
            }
        }
    }
}
