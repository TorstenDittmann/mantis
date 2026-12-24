namespace MantisProject;

/// <summary>
/// How whole parts of a building give way. Pieces belong to sections: a storey of a wall, a stretch of roof, a
/// parapet, a tower. A section holds or goes as one, about a hinge, and what it is made of decides the rest.
/// Timber falls as a panel and splits, a roof lifts at the eave and sails off, masonry cracks into blocks and
/// drops, a tower leans over its foot. Only what is thin and light leaves on its own.
/// </summary>
public sealed partial class Pieces
{
    public enum Frame : byte { Timber, Roof, Masonry, Tower, Whole, Shell }

    public sealed class Section
    {
        public Frame Kind; public int Building; public readonly List<int> Parts = [];
        /// <summary>A point on the line it turns about, that line, and the side that faces out.</summary>
        public Vector3 Foot, Axis, Out;
        /// <summary>Mean pressure in pascals that it takes when everything that braces it still stands.</summary>
        public float Strength;
        /// <summary>Sections that carry it, and sections that keep it upright.</summary>
        public readonly List<Section> Under = [], Brace = [];
        public bool Down; public Body? Turning;
        internal Vector3 Middle, Half, Ahead, Pivot, Line, Arm; internal Quaternion Rest; internal float Strain, Angle, Rate, Limit, Weight, Tall; internal int Drops = int.MaxValue, Id;
    }

    public readonly List<Section> Sections = [];

    public Section NewSection(Frame kind, int building, Vector3 foot, Vector3 axis, Vector3 outward, float strength)
    {
        var s = new Section { Kind = kind, Building = building, Foot = foot, Axis = Vector3.Normalize(axis), Out = Vector3.Normalize(outward), Strength = strength, Id = Sections.Count + 1 };
        Sections.Add(s); return s;
    }

    public void Join(Section s, int piece) { All[piece].Section = s.Id; s.Parts.Add(piece); }

    void Measure()
    {
        foreach (var s in Sections)
        {
            s.Rest = Works.Axes(s.Axis, Vector3.Cross(s.Out, s.Axis)); (s.Middle, s.Half, s.Weight) = Extent(s.Parts, s.Rest);
            s.Tall = Max(s.Half.Y * 2, .5f); s.Strength *= .82f + .4f * Hash(s.Id, 21);
        }
    }

    (Vector3 Middle, Vector3 Half, float Mass) Extent(List<int> parts, Quaternion turn)
    {
        var back = Quaternion.Conjugate(turn); Vector3 lo = new(1e9f), hi = new(-1e9f); float mass = 0;
        foreach (int i in parts)
        {
            ref var p = ref All[i]; mass += p.Mass; var at = Vector3.Transform(p.At, back); var q = back * p.Turn;
            var r = Vector3.Abs(Vector3.Transform(new(p.Half.X, 0, 0), q)) + Vector3.Abs(Vector3.Transform(new(0, p.Half.Y, 0), q)) + Vector3.Abs(Vector3.Transform(new(0, 0, p.Half.Z), q));
            lo = Vector3.Min(lo, at - r); hi = Vector3.Max(hi, at + r);
        }
        return (Vector3.Transform((lo + hi) * .5f, turn), Vector3.Max((hi - lo) * .5f, new(.06f)), Max(mass, 1));
    }

    static float Share(List<Section> list) { if (list.Count == 0) return 0; int n = 0; foreach (var s in list) if (s.Down) n++; return (float)n / list.Count; }

    void Yield(Storm storm, float t, int tick, float dt)
    {
        foreach (var s in Sections)
        {
            if (s.Turning != null) { Swing(s, storm, t, dt); continue; }
            if (s.Down || s.Parts.Count == 0) continue;
            var w = storm.Wind(s.Middle, t); float speed2 = Max(w.LengthSquared(), 1), q = .6f * speed2, along = Vector3.Dot(w, s.Out), face = along * along / speed2, open = Buildings[s.Building].Open;
            float load = s.Kind switch { Frame.Roof => q * (1.15f + .9f * Min(open * 3, 1)), Frame.Tower or Frame.Whole => q * 1.15f, _ => q * (.5f + .8f * face + .5f * Min(open * 3, 1)) };
            float hold = s.Strength * (1 - .58f * Share(s.Brace));
            s.Strain += Max(load / hold - .8f, 0) * dt * 4;
            if (s.Drops == int.MaxValue && Share(s.Under) >= .5f) s.Drops = tick + 2 + (int)(Hash(s.Id, 5) * 16);
            if (s.Strain > 1 || s.Drops <= tick) Yields(s, storm, t, w, s.Strain <= 1);
        }
    }

    void Yields(Section s, Storm storm, float t, Vector3 w, bool drop)
    {
        s.Down = true; var parts = s.Parts.Where(i => All[i].State == Mode.Held).ToList(); if (parts.Count == 0) return;
        var b = Buildings[s.Building]; b.Broken += parts.Count; Buildings[s.Building] = b;
        // The panes go first.
        foreach (int i in parts) if ((Stuff)All[i].Look is Stuff.Glass or Stuff.Shop or Stuff.Clear) Break(i, storm, t);
        parts.RemoveAll(i => All[i].State != Mode.Held); if (parts.Count == 0) return;
        var (middle, half, mass) = Extent(parts, s.Rest);
        var body = new Body { At = middle, Was = middle, Turn = s.Rest, Turned = s.Rest, Half = half, Mass = mass, Kind = s.Kind, Free = drop || s.Kind == Frame.Whole, Seed = s.Id }; Temper(body); Bodies.Add(body);
        foreach (int i in parts) Ride(body, i);
        Great.Add((s.Kind, middle, .45f + .4f * Min(mass / (s.Kind == Frame.Masonry ? 24000 : 1600), 1)));
        for (int k = 0; k < Math.Min(parts.Count, 7); k++) { ref var p = ref All[parts[(int)(Hash(s.Id, 30 + k) * parts.Count)]]; Breaks.Add((p.At, w * .1f, .7f, p.Look)); }
        if (body.Free) { body.Speed = s.Kind == Frame.Whole ? w * .05f : Vector3.Zero; return; }
        s.Turning = body; s.Middle = middle; s.Angle = 0; s.Rate = s.Kind == Frame.Roof ? .4f : .08f;
        if (s.Kind == Frame.Tower)
        {
            // It goes over its own foot, down the wind.
            s.Ahead = Vector3.Normalize(new(w.X, 0, w.Z)); s.Line = Vector3.Cross(Vector3.UnitY, s.Ahead); s.Pivot = s.Foot + s.Ahead * (Min(half.X, half.Z) * .9f); s.Limit = 1.25f;
        }
        else
        {
            s.Ahead = s.Kind == Frame.Roof || Vector3.Dot(w, s.Out) >= 0 ? s.Out : -s.Out; s.Pivot = s.Foot; s.Line = s.Axis; float h = Hash(s.Id, 8);
            if (Vector3.Dot(Vector3.Cross(s.Line, middle - s.Pivot), s.Ahead) < 0) s.Line = -s.Line;
            s.Limit = s.Kind switch { Frame.Roof => .45f + 1.0f * h, Frame.Masonry => .26f + .4f * h, _ => 1.38f };
        }
        s.Arm = middle - s.Pivot;
    }

    void Swing(Section s, Storm storm, float t, float dt)
    {
        var b = s.Turning!; var w = storm.Wind(b.At, t); float q = .6f * w.LengthSquared(), tall = s.Kind == Frame.Tower ? s.Half.Y * 2 : s.Tall, across = 4 * s.Half.X * s.Half.Y, thick = b.Mass / Max(across, 1);
        // Gravity tips it over, the wind leans on it, and nails, studs and mortar still hold on for a while.
        float push = .9f * q / (thick * tall), rate = s.Kind switch
        {
            Frame.Roof => Min(push * .55f, 16) * Cos(s.Angle * .7f) - 9.81f / tall * Cos(s.Angle),
            Frame.Tower => 1.3f * 9.81f / tall * Sin(s.Angle + .06f) + Min(push * .3f, .25f),
            Frame.Masonry => 1.5f * 9.81f / tall * Sin(s.Angle + .03f) + Min(push * .6f, 2.2f),
            _ => 1.5f * 9.81f / tall * Sin(s.Angle + .04f) + Min(push * .22f, 6)
        };
        s.Rate = Max(s.Rate + rate * dt, .05f) * .995f; s.Angle += s.Rate * dt;
        var turn = Quaternion.CreateFromAxisAngle(s.Line, s.Angle); b.Turn = turn * s.Rest; b.At = s.Pivot + Vector3.Transform(s.Arm, turn); b.Spin = s.Line * s.Rate; b.Speed = Vector3.Cross(b.Spin, b.At - s.Pivot);
        bool torn = s.Kind == Frame.Timber && q > 3600 && s.Angle > .4f + .5f * Hash(s.Id, 12);
        if (s.Kind == Frame.Tower && s.Angle > .3f) foreach (var (i, _, _) in b.Parts) if (Hash(i, (int)(t * 60)) < .006f * (s.Angle - .2f)) Release(b, i, storm, t);
        if (s.Angle < s.Limit && !torn) return;
        s.Turning = null; b.Free = true;
        if (s.Kind == Frame.Masonry) Split(b, Math.Clamp(b.Parts.Count / 7, 2, 9), storm, t);
        else if (s.Kind == Frame.Tower) { b.Kind = Frame.Timber; b.Parts.RemoveAll(p => All[p.Piece].State != Mode.Rides); Split(b, 7, storm, t); }
    }

    static void Temper(Body b)
    {
        float h = Hash(b.Seed, 40 + b.Depth);
        (b.Drag, b.Lift, b.Tough, b.Grip, b.Tear) = b.Kind switch
        {
            Frame.Roof => (1.2f, .75f, 6, .6f, .5f + 1.5f * h), Frame.Masonry => (.75f, .02f, 1.6f, .8f, 9f), Frame.Whole => (.55f, .22f, 5, .45f, .9f + .9f * h), Frame.Shell => (.8f, .04f, 13, .9f, 99f), _ => (1.1f, .3f, 4.5f, .7f, .5f + 1.4f * h)
        };
    }

    /// <summary>What a flying or falling part does next: it splits along its weakest lines, then comes apart.</summary>
    void Wear(Body b, Storm storm, float t, float dt)
    {
        b.Age += dt; if (b.Kind is not { } kind) return;
        bool struck = b.Hit > b.Tough; if (struck && b.Mass > 120) Great.Add((kind, b.At, Min(.25f + b.Hit * .03f + b.Mass / (kind == Frame.Masonry ? 30000 : 4000), 1))); if (struck) for (int k = 0; k < 3 && b.Parts.Count > 0; k++) { var (i, _, _) = b.Parts[(int)(Hash(b.Seed, 60 + k) * b.Parts.Count)]; Breaks.Add((All[i].At, b.Speed * .4f, kind == Frame.Masonry ? 1.6f : .9f, All[i].Look)); }
        if (kind == Frame.Whole) { if (struck && b.Age > .4f || b.Age > b.Tear) Open(b, storm, t); return; }
        if (struck || b.Age > b.Tear)
        {
            if (b.Parts.Count > (kind == Frame.Masonry ? 5 : 8) && b.Depth < 3) Split(b, kind == Frame.Masonry ? 4 : 2 + (int)(Hash(b.Seed, 3) * 2), storm, t);
            else foreach (var (i, _, _) in b.Parts.ToArray()) Release(b, i, storm, t);
        }
        else if (b.Age > .6f && b.Speed.LengthSquared() < .4f && b.Spin.LengthSquared() < .1f)
        {
            // It lies still: part of the rubble from now on.
            foreach (var (i, _, _) in b.Parts) if (All[i].State == Mode.Rides) { All[i].State = Mode.Rest; All[i].Speed = All[i].Spin = default; }
            b.Parts.Clear();
        }
    }

    /// <summary>Break a body into parts that stay whole for now, each around a random piece of it.</summary>
    public void Split(Body b, int n, Storm storm, float t, Func<int, bool>? which = null)
    {
        var parts = b.Parts.Where(p => All[p.Piece].State == Mode.Rides && (which?.Invoke(p.Piece) ?? true)).ToList(); if (parts.Count == 0) return;
        var seeds = Enumerable.Range(0, n).Select(k => parts[(int)(Hash(b.Seed * 7 + b.Depth, 70 + k) * parts.Count)].At).ToArray(); var groups = new List<int>[n];
        foreach (var (i, at, _) in parts) { int best = 0; float m = 1e9f; for (int k = 0; k < n; k++) { float e = Vector3.DistanceSquared(seeds[k], at) * (.85f + .3f * Hash(i, k)); if (e < m) (m, best) = (e, k); } (groups[best] ??= []).Add(i); }
        Divide(b, groups.Where(g => g != null), b.Kind ?? Frame.Shell, storm, t);
        var gone = parts.Select(p => p.Piece).ToHashSet(); b.Parts.RemoveAll(p => gone.Contains(p.Piece));
    }

    // A house that has left its foundation opens into its own walls and roofs.
    void Open(Body b, Storm storm, float t)
    {
        foreach (var g in b.Parts.Where(p => All[p.Piece].State == Mode.Rides).Select(p => p.Piece).GroupBy(i => All[i].Panel)) Divide(b, [[.. g]], g.Key == 0 ? Frame.Timber : (Frame)(g.Key >> 8), storm, t);
        b.Parts.Clear();
    }

    void Divide(Body b, IEnumerable<List<int>> groups, Frame kind, Storm storm, float t)
    {
        int k = 0;
        foreach (var g in groups)
        {
            k++; if (g.Count < 3) { foreach (int i in g) Release(b, i, storm, t); continue; }
            var (middle, half, mass) = Extent(g, b.Turn); var r = middle - b.At; int seed = b.Seed * 5 + k * 13 + b.Depth;
            var c = new Body { At = middle, Was = middle, Turn = b.Turn, Turned = b.Turn, Half = half, Mass = mass, Kind = kind, Depth = b.Depth + 1, Seed = seed, Speed = b.Speed + Vector3.Cross(b.Spin, r) + r * .25f, Spin = b.Spin * .85f + (new Vector3(Hash(seed, 1), Hash(seed, 2), Hash(seed, 3)) - new Vector3(.5f)) * (kind == Frame.Masonry ? 1.2f : 2.4f) };
            Temper(c); foreach (int i in g) Ride(c, i); _born.Add(c);
        }
    }
    readonly List<Body> _born = [];

    // Sheets --------------------------------------------------------------------------------------------------------

    sealed class Flap { public int Piece, Until; public Vector3 Pivot, Line, Arm; public Quaternion Rest; public float Angle, Rate; }
    readonly List<Flap> _flaps = [];

    /// <summary>A metal sheet does not snap. It lifts at one edge, beats in the wind, bends, and then tears off.</summary>
    void Peel(int i, Storm storm, float t, int tick)
    {
        ref var p = ref All[i]; var w = storm.Wind(p.At, t); Vector3 x = Vector3.Transform(Vector3.UnitX, p.Turn), y = Vector3.Transform(Vector3.UnitY, p.Turn), n = Vector3.Transform(Vector3.UnitZ, p.Turn);
        // The downwind edge holds longest.
        float a = Vector3.Dot(w, x) * .6f, b = Vector3.Dot(w, y) + 12; var edge = Abs(a) > Abs(b) ? x * (MathF.Sign(a) * p.Half.X) : y * (MathF.Sign(b) * p.Half.Y); var line = Vector3.Normalize(Vector3.Cross(edge, n)); if (Vector3.Dot(Vector3.Cross(line, -edge), n) < 0) line = -line;
        p.State = Mode.Flap; _flaps.Add(new() { Piece = i, Until = tick + 14 + (int)(Hash(i, 15) * 80), Pivot = p.At + edge, Arm = -edge, Line = line, Rest = p.Turn });
        if (p.Building > 0) { var h = Buildings[p.Building]; h.Broken++; Buildings[p.Building] = h; } BrokenTotal++;
    }

    void Beat(Storm storm, float t, int tick, float dt)
    {
        for (int k = _flaps.Count - 1; k >= 0; k--)
        {
            var f = _flaps[k]; ref var p = ref All[f.Piece]; var w = storm.Wind(p.At, t); float speed = w.Length();
            float aim = Min(speed / 60, 1.6f) + .35f * Sin(t * (19 + 9 * Hash(f.Piece, 16)) + f.Piece); f.Rate += ((aim - f.Angle) * 90 - f.Rate * 9) * dt; f.Angle = Clamp(f.Angle + f.Rate * dt, .02f, 2.4f);
            var turn = Quaternion.CreateFromAxisAngle(f.Line, f.Angle); p.Turn = turn * f.Rest; p.At = f.Pivot + Vector3.Transform(f.Arm, turn); p.Curl = Clamp(f.Angle * .55f, 0, 1);
            if (tick < f.Until) continue;
            p.State = Mode.Free; p.Speed = w * .2f; p.Spin = f.Line * f.Rate; Breaks.Add((p.At, w * .2f, .5f, p.Look)); _flaps[k] = _flaps[^1]; _flaps.RemoveAt(_flaps.Count - 1);
        }
    }
}
