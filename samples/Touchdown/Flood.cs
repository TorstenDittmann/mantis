namespace MantisProject;

/// <summary>
/// Water that runs over the ground: the shallow-water equations on a grid, so that a column collapses, a bore
/// races ahead of it, kerbs steer it and grass brakes it. Sheets of thrown water fly on their own and fall back in.
/// </summary>
public sealed class Flood
{
    const float Cell = .4f; const int Sub = 3, Sheets = 4200;
    struct Sheet { public Vector3 At, Was, Speed; public float Age, Life, Wide, Seed, Thick, Soil; }

    readonly int _nx, _nz; readonly float _x0, _z0;
    readonly float[] _bed, _drag, _next, _was; float[] _h, _u, _w, _u2, _w2, _foam, _foam2;
    readonly Vertex[] _v; readonly Mesh _mesh, _card; readonly Instance[] _one = [new(Matrix4x4.Identity, Vector4.One)];
    readonly Sheet[] _sheets = new Sheet[Sheets]; readonly DynamicInstances _at = new(Sheets); readonly Vector4[] _data = new Vector4[Sheets];
    int _nextSheet, _flying; Dice _dice = new(4711);
    public bool Wet { get; private set; }

    public Flood(Look look, float x0, float z0, float x1, float z1, Func<float, float, float> bed, Func<float, float, float> drag)
    {
        (_x0, _z0) = (x0, z0); _nx = (int)((x1 - x0) / Cell); _nz = (int)((z1 - z0) / Cell); int n = _nx * _nz;
        (_bed, _drag, _h, _next, _was, _foam, _foam2) = (new float[n], new float[n], new float[n], new float[n], new float[n], new float[n], new float[n]);
        (_u, _u2, _w, _w2) = (new float[n], new float[n], new float[n], new float[n]); _v = new Vertex[n]; var ids = new uint[(_nx - 1) * (_nz - 1) * 6]; int k = 0;
        for (int j = 0; j < _nz; j++) for (int i = 0; i < _nx; i++) { float x = X(i), z = Z(j); _bed[j * _nx + i] = bed(x, z); _drag[j * _nx + i] = drag(x, z); _v[j * _nx + i] = new(new(x, _bed[j * _nx + i] - .1f, z), Vector3.UnitY, default, default); }
        for (uint j = 0; j < _nz - 1; j++) for (uint i = 0; i < _nx - 1; i++) { uint a = j * (uint)_nx + i, b = a + 1, c = a + (uint)_nx, d = c + 1; ids[k++] = a; ids[k++] = c; ids[k++] = b; ids[k++] = b; ids[k++] = c; ids[k++] = d; }
        _mesh = new(_v, ids) { Shading = look.Named("flood", new PbrMaterial(Vector4.One, 0, .2f)), Maps = new SurfaceMaps(Alpha: AlphaMode.Blend, DoubleSided: true), Uv1 = new Vector2[n] };
        Vertex Q(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x + .5f, .5f - y));
        _card = new([Q(-.5f, -.5f), Q(.5f, -.5f), Q(.5f, .5f), Q(-.5f, .5f)], [0, 1, 2, 0, 2, 3]) { Shading = look.Named("sheet", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Fog = false, Order = 1 }).With("gas", Sky.Noise) };
        for (int i = 0; i < Sheets; i++) _at[i] = new(Matrix4x4.CreateScale(0), default);
    }

    float X(int i) => _x0 + (i + .5f) * Cell;
    float Z(int j) => _z0 + (j + .5f) * Cell;

    /// <summary>Add water in a round heap, with the speed that it brings along.</summary>
    public void Pour(Vector3 at, float radius, float cubic, Vector3 speed, float outward)
    {
        Wet = true; float weight = 0; int r = (int)(radius / Cell) + 1, ci = (int)((at.X - _x0) / Cell), cj = (int)((at.Z - _z0) / Cell);
        for (int pass = 0; pass < 2; pass++)
        for (int j = Math.Max(2, cj - r); j <= Math.Min(_nz - 3, cj + r); j++) for (int i = Math.Max(2, ci - r); i <= Math.Min(_nx - 3, ci + r); i++)
        {
            float dx = X(i) - at.X, dz = Z(j) - at.Z, q = (dx * dx + dz * dz) / (radius * radius); if (q >= 1) continue; float s = Sqrt(1 - q);
            if (pass == 0) { weight += s; continue; }
            int c = j * _nx + i; float add = cubic * s / (weight * Cell * Cell), old = _h[c], k = add / (old + add); _h[c] = old + add; _foam[c] = Max(_foam[c], .8f);
            float l = Sqrt(q); _u[c] += (speed.X + dx / radius * outward * l - _u[c]) * k; _w[c] += (speed.Z + dz / radius * outward * l - _w[c]) * k;
        }
    }

    public void Throw(Vector3 at, Vector3 speed, float wide, float life, float thick = 1, float soil = .25f)
    {
        _sheets[_nextSheet++ % Sheets] = new() { At = at, Was = at, Speed = speed, Wide = wide, Life = life, Seed = _dice.Next(), Thick = thick, Soil = soil };
    }

    /// <summary>Depth and speed at a place.</summary>
    public (float Depth, Vector2 Speed) At(float x, float z)
    {
        int i = (int)((x - _x0) / Cell), j = (int)((z - _z0) / Cell); if (i < 1 || j < 1 || i >= _nx - 1 || j >= _nz - 1) return default; int c = j * _nx + i;
        return (_h[c], new(_u[c], _w[c]));
    }

    /// <summary>Push a body that stands or lies in the water, and lift it by what it displaces.</summary>
    public void Carry(Pieces.Body b, float dt)
    {
        float depth = 0; var speed = Vector2.Zero; const int N = 3;
        for (int k = -1; k <= 1; k++) { var p = b.At + Vector3.Transform(new Vector3(0, 0, b.Half.Z * .8f * k), b.Turn); var (d, v) = At(p.X, p.Z); depth += d / N; speed += v * d; }
        if (depth < .06f) return; speed /= depth * N; float low = b.At.Y - b.Half.Y, sunk = Clamp(depth + .05f - low, 0, b.Half.Y * 2); if (sunk < .03f) return; b.Asleep = false;
        var rel = new Vector3(speed.X - b.Speed.X, 0, speed.Y - b.Speed.Z); float fast = rel.Length();
        var side = Vector3.Transform(Vector3.UnitX, b.Turn); float face = 2 * (b.Half.Z * Abs(Vector3.Dot(side, rel)) + b.Half.X * Abs(Vector3.Dot(Vector3.Cross(side, Vector3.UnitY), rel))) / Max(fast, .01f);
        // Splash runs up a wall it cannot pass, so the water presses higher than it is deep.
        float high = Min(sunk + fast * fast / 40, b.Half.Y * 2); var push = rel * (fast * 600 * face * high) / b.Mass; float a = push.Length(); if (a > 60) push *= 60 / a;
        b.Speed += push * dt; b.Speed.Y += Min(9810 * .55f * b.Half.X * b.Half.Z * 4 * sunk / b.Mass, 14) * dt; b.Speed.X *= 1 - .8f * dt; b.Speed.Z *= 1 - .8f * dt;
        b.Spin.Y += (_dice.Next() - .42f) * a * .05f * dt * 6;
    }

    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

    void Rows(Action<int> row) => Parallel.For(1, _nz - 1, row);

    public void Step(Storm storm, float t)
    {
        const float dt = 1f / 60, s = dt / Sub, Max0 = 17;
        _h.CopyTo(_was, 0); int nx = _nx;
        if (Wet) for (int sub = 0; sub < Sub; sub++)
        {
            // u and w live on the faces towards smaller x and z. First they carry themselves along.
            Rows(j =>
            {
                for (int i = 1; i < nx - 1; i++)
                {
                    int c = j * nx + i; if (_h[c] + _h[c - 1] + _h[c - nx] <= 1e-4f) { _u2[c] = _w2[c] = 0; continue; }
                    float w = (_w[c] + _w[c - 1] + _w[c + nx] + _w[c + nx - 1]) * .25f, u = (_u[c] + _u[c + 1] + _u[c - nx] + _u[c - nx + 1]) * .25f, k = s / Cell;
                    _u2[c] = _u[c] - k * (_u[c] > 0 ? _u[c] * (_u[c] - _u[c - 1]) : _u[c] * (_u[c + 1] - _u[c])) - k * (w > 0 ? w * (_u[c] - _u[c - nx]) : w * (_u[c + nx] - _u[c]));
                    _w2[c] = _w[c] - k * (_w[c] > 0 ? _w[c] * (_w[c] - _w[c - nx]) : _w[c] * (_w[c + nx] - _w[c])) - k * (u > 0 ? u * (_w[c] - _w[c - 1]) : u * (_w[c + 1] - _w[c]));
                    // The front takes the speed of the water behind it. Starting from rest in every cell, it would crawl.
                    const float dry = 4e-3f; if (_h[c] < dry && _h[c - 1] > dry) _u2[c] = Max(_u2[c], _u[c - 1]); else if (_h[c - 1] < dry && _h[c] > dry) _u2[c] = Min(_u2[c], _u[c + 1]);
                    if (_h[c] < dry && _h[c - nx] > dry) _w2[c] = Max(_w2[c], _w[c - nx]); else if (_h[c - nx] < dry && _h[c] > dry) _w2[c] = Min(_w2[c], _w[c + nx]);
                }
            });
            (_u, _u2) = (_u2, _u); (_w, _w2) = (_w2, _w);
            // Then the slope of the surface pushes, and the ground brakes.
            Rows(j =>
            {
                for (int i = 1; i < nx - 1; i++)
                {
                    int c = j * nx + i; _u[c] = Push(_u[c], c, c - 1); _w[c] = Push(_w[c], c, c - nx);
                }
            });
            Rows(j =>
            {
                for (int i = 1; i < nx - 1; i++)
                {
                    int c = j * nx + i; float a = _u[c], b = _u[c + 1], d = _w[c], e = _w[c + nx];
                    float flux = a * _h[a > 0 ? c - 1 : c] - b * _h[b > 0 ? c : c + 1] + d * _h[d > 0 ? c - nx : c] - e * _h[e > 0 ? c : c + nx];
                    _next[c] = Max(0, _h[c] + flux * s / Cell);
                }
            });
            _next.CopyTo(_h, 0);
            float Push(float v, int c, int o)
            {
                float hc = _h[c], ho = _h[o], ec = hc + _bed[c], eo = ho + _bed[o]; const float dry = 2e-3f;
                if (hc < dry && ho < dry || hc < dry && _bed[c] > eo || ho < dry && _bed[o] > ec) return 0;
                v -= 9.81f * s * (ec - eo) / Cell; float deep = Max(v > 0 ? ho : hc, .012f); v /= 1 + s * _drag[c] * Abs(v) / deep; return Clamp(v, -Max0, Max0);
            }
        }
        if (Wet)
        {
            // Foam: made where the surface is steep or torn, carried along, gone after a few seconds.
            Rows(j =>
            {
                for (int i = 1; i < nx - 1; i++)
                {
                    int c = j * nx + i; float h = _h[c]; if (h < 1e-3f) { _foam2[c] = 0; continue; }
                    float u = (_u[c] + _u[c + 1]) * .5f, w = (_w[c] + _w[c + nx]) * .5f, x = Clamp(i - u * dt / Cell, 0, nx - 1.01f), z = Clamp(j - w * dt / Cell, 0, _nz - 1.01f); int a = (int)x, b = (int)z; float fx = x - a, fz = z - b; int q = b * nx + a;
                    float old = (_foam[q] * (1 - fx) + _foam[q + 1] * fx) * (1 - fz) + (_foam[q + nx] * (1 - fx) + _foam[q + nx + 1] * fx) * fz;
                    float steep = (Abs(Top(c + 1) - Top(c - 1)) + Abs(Top(c + nx) - Top(c - nx))) / (2 * Cell), torn = Abs(_u[c + 1] - _u[c]) + Abs(_w[c + nx] - _w[c]);
                    float make = Clamp(steep * .9f - .22f, 0, 1) + Clamp(torn * .13f - .16f, 0, .8f) + Clamp((Sqrt(u * u + w * w) - 6) * .04f, 0, .3f);
                    _foam2[c] = Max(old * (1 - 1.1f * dt), Min(make, 1));
                }
            });
            (_foam, _foam2) = (_foam2, _foam);
            // The bore breaks: water leaps off its front.
            for (int n = 0; n < 7000; n++)
            {
                int c = (1 + _dice.Pick(_nz - 2)) * nx + 1 + _dice.Pick(nx - 2); float h = _h[c]; if (h < .10f || _foam[c] < .3f) continue; var v = new Vector3(_u[c], 0, _w[c]); float fast = v.Length(); if (fast < 2.4f) continue;
                int o = c + (int)Round(v.X / fast * 1.4f) + nx * (int)Round(v.Z / fast * 1.4f); float drop = Top(c) - Top(o); if (_dice.Next() > (drop > .18f ? .35f + drop : .012f * fast)) continue;
                Throw(new(X(c % nx) + _dice.In(-.3f, .3f), _bed[c] + h * _dice.In(.55f, 1), Z(c / nx) + _dice.In(-.3f, .3f)), v * _dice.In(.9f, 1.35f) + new Vector3(0, _dice.In(.3f, 1 + fast * .30f), 0) + _dice.Ball() * 1.3f, _dice.In(.25f, .5f + Min(h, 1.4f) * .6f), _dice.In(.35f, .85f), .9f, _dice.In(.5f, 1));
            }
        }
        _flying = 0;
        for (int k = 0; k < Sheets; k++)
        {
            ref var p = ref _sheets[k]; if (p.Life <= 0) continue; p.Was = p.At; p.Age += dt; if (p.Age >= p.Life) { p.Life = 0; continue; }
            _flying++; p.Speed += (storm.Wind(p.At, t) * .5f - p.Speed) * (dt * (.25f + 1.1f * p.Age / p.Life)); p.Speed.Y -= 9.81f * dt; p.At += p.Speed * dt;
            int i = (int)((p.At.X - _x0) / Cell), j = (int)((p.At.Z - _z0) / Cell); bool inside = i > 1 && j > 1 && i < nx - 2 && j < _nz - 2; int c = inside ? j * nx + i : 0; float ground = inside ? _bed[c] + _h[c] : .05f;
            if (p.At.Y < ground && p.Speed.Y < 0) { if (inside) { _foam[c] = 1; _h[c] += .012f * p.Wide * p.Thick; Wet = true; } p.At.Y = ground; p.Speed = new(p.Speed.X * .5f, -p.Speed.Y * .16f, p.Speed.Z * .5f); p.Life = Min(p.Life, p.Age + .22f); }
        }
    }

    float Top(int c) => _h[c] + _bed[c];

    public void Draw(Scene scene, float blend)
    {
        if (Wet)
        {
            int nx = _nx; float H(int c) => _was[c] + (_h[c] - _was[c]) * blend;
            // A light blur takes the grid out of the picture.
            float Soft(int c) => (H(c) * 4 + (H(c - 1) + H(c + 1) + H(c - nx) + H(c + nx)) * 2 + H(c - nx - 1) + H(c - nx + 1) + H(c + nx - 1) + H(c + nx + 1)) / 16;
            Parallel.For(2, _nz - 2, j =>
            {
                for (int i = 2; i < nx - 2; i++)
                {
                    int c = j * nx + i; float h = Soft(c); if (h < .002f) { if (_v[c].Color != default) _v[c] = new(new(X(i), _bed[c] - .1f, Z(j)), Vector3.UnitY, default, default); continue; }
                    float u = (_u[c] + _u[c + 1]) * .5f, w = (_w[c] + _w[c + nx]) * .5f, l = Soft(c - 1) + _bed[c - 1], r = Soft(c + 1) + _bed[c + 1], a = Soft(c - nx) + _bed[c - nx], b = Soft(c + nx) + _bed[c + nx];
                    _v[c] = new(new(X(i), _bed[c] + h - .012f, Z(j)), Vector3.Normalize(new(l - r, 2 * Cell, a - b)), new(_foam[c], h, 0, 1), new(u, w));
                }
            });
            _mesh.MarkVerticesChanged();
            scene.Batches.Add(new(_mesh, _one) { Passes = RenderPass.Transparent, Bounds = new(new(_x0, -1, _z0), new(_x0 + _nx * Cell, 12, _z0 + _nz * Cell)) });
        }
        if (_flying == 0) return;
        for (int k = 0; k < Sheets; k++)
        {
            ref var p = ref _sheets[k]; if (p.Life <= 0) { if (_at[k].Model.M11 != 0) _at[k] = new(Matrix4x4.CreateScale(0), default); continue; }
            float age = Max(0, p.Age - (1 - blend) / 60), q = age / p.Life; var at = Vector3.Lerp(p.Was, p.At, blend); float fast = p.Speed.Length(), wide = p.Wide * (.7f + 1.5f * q), tall = wide * (1.1f + Min(fast * .09f, 1.6f)); var tail = p.Speed * (-tall / Max(fast, .1f));
            _at[k] = new(new(wide, 0, 0, 0, tail.X, tail.Y, tail.Z, 0, 0, 0, wide, 0, at.X, at.Y, at.Z, 1), new(p.Thick, p.Soil, 0, 1)); _data[k] = new(p.Seed, q, wide, tall);
        }
        InstanceData.MarkChanged(_data); scene.Batches.Add(_at.Bind(_card, RenderPass.Transparent) with { Data = _data, SoftDistance = .5f });
    }
}
