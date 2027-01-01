namespace MantisProject;

/// <summary>Everything too small or too soft to be a piece: dust clouds, sparks, spray, leaves, scraps and rain.</summary>
public sealed class Puffs
{
    struct Puff { public Vector3 At, Was, Speed, Color; public float Age, Life, Size, Grow, Turn, Thick, Heavy; }
    struct Spark { public Vector3 At, Was, Speed; public float Age, Life, Heat; }
    struct Mote { public Vector3 At, Was, Speed; public float Phase, Rate, Size; }
    readonly Puff[] _puffs = new Puff[700]; readonly Spark[] _sparks = new Spark[900]; Mote[] _motes = []; readonly Spark[] _drops = new Spark[5000]; int _nextPuff, _nextSpark, _nextDrop, _live; Dice _dice;
    readonly DynamicInstances _puffAt = new(700), _sparkAt = new(900), _dropAt = new(5000); DynamicInstances? _moteAt; readonly Vector4[] _puffData = new Vector4[700]; Vector4[] _moteData = [];
    public readonly Mesh Arc;
    readonly Mesh _puff, _spark, _mote, _drop, _bead; readonly Look _look; Vector3 _middle, _span; Instance[]? _rain;

    public Puffs(Look look, uint seed)
    {
        _dice = new(seed + 99); _look = look;
        Vertex V(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x + .5f, .5f - y)); Vertex[] quad = [V(-.5f, -.5f), V(.5f, -.5f), V(.5f, .5f), V(-.5f, .5f)]; uint[] ids = [0, 1, 2, 0, 2, 3];
        _puff = new(quad, ids) { Shading = look.Named("puff", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Fog = false, Order = 2 }).With("gas", Sky.Noise) };
        _spark = new((Vertex[])quad.Clone(), ids) { Shading = look.Named("spark", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Fog = false, Order = 3 }) };
        Arc = new((Vertex[])quad.Clone(), ids) { Shading = look.Named("arc", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Fog = false, Order = -12 }) };
        _drop = new((Vertex[])quad.Clone(), ids) { Shading = look.Named("rain", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Fog = false, Order = 4 }) };
        // A scrap is a bent little sheet, so it glints as it turns.
        Vertex W(float x, float y, float z) => new(new(x, y, z), Vector3.Normalize(new(-z * 1.5f, 0, 1)), Vector4.One, new(x + .5f, y + .5f));
        _mote = new([W(-.5f, -.35f, .16f), W(0, -.5f, 0), W(.5f, -.3f, .2f), W(.45f, .4f, .16f), W(0, .5f, 0), W(-.5f, .3f, .2f)], [0, 1, 4, 0, 4, 5, 1, 2, 3, 1, 3, 4]) { Shading = look.Named("scrap", new PbrMaterial(Vector4.One, 0, .8f)) };
        for (int i = 0; i < 700; i++) _puffAt[i] = new(Matrix4x4.CreateScale(0), default);
        _bead = new((Vertex[])quad.Clone(), ids) { Shading = look.Named("bead", new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Mix, Fog = false, Order = 3 }) };
        for (int i = 0; i < 5000; i++) _dropAt[i] = new(Matrix4x4.CreateScale(0), default);
        for (int i = 0; i < 900; i++) _sparkAt[i] = new(Matrix4x4.CreateScale(0), default);
    }

    /// <summary>Fill a box of air with leaves and scraps. They leave on one side and come back on the other.</summary>
    public void Fill(Vector3 middle, Vector3 span, int count)
    {
        (_middle, _span) = (middle, span); _motes = new Mote[count]; _moteData = new Vector4[count]; var first = new Instance[count];
        for (int i = 0; i < count; i++)
        {
            var p = middle + _dice.Ball() * span; float kind = _dice.Next(), size = kind < .6f ? _dice.In(.05f, .11f) : kind < .9f ? _dice.In(.08f, .28f) : _dice.In(.2f, .5f);
            _motes[i] = new() { At = p, Was = p, Phase = _dice.In(0, 6), Rate = _dice.In(4, 17), Size = size };
            var c = kind < .6f ? new Vector3(.10f, .13f, .04f) * _dice.In(.6f, 1.6f) : kind < .8f ? new Vector3(.30f, .22f, .14f) * _dice.In(.4f, 1.3f) : kind < .93f ? new Vector3(.62f, .60f, .55f) * _dice.In(.6f, 1.1f) : new Vector3(.13f, .075f, .05f);
            first[i] = new(Matrix4x4.CreateScale(size), new(c, 1)); _moteData[i] = new(_dice.Next());
        }
        if (count > 0) _moteAt = new(first);
    }

    /// <summary>Rain streaks in a box around the camera.</summary>
    public void Rain(int count) { _rain = new Instance[count]; for (int i = 0; i < count; i++) _rain[i] = new(Matrix4x4.Identity, new(_dice.Next(), _dice.Next(), _dice.Next(), _dice.Next())); }

    public void Ready() { }

    public void Dust(Vector3 at, Vector3 speed, float size, Stuff stuff)
    {
        var c = stuff switch { Stuff.Brick => new Vector3(.25f, .185f, .15f), Stuff.Drywall or Stuff.Concrete => new(.37f, .35f, .32f), Stuff.Glass or Stuff.Shop or Stuff.Clear => new(.5f, .54f, .56f), Stuff.Roof => new(.25f, .235f, .22f), _ => new(.29f, .24f, .185f) };
        bool glass = stuff is Stuff.Glass or Stuff.Shop or Stuff.Clear;
        Add(at, speed * .5f + _dice.Ball() * 1.5f, size * .7f, size * (glass ? 1 : 2.2f), glass ? .5f : _dice.In(1.2f, 2.8f), c, glass ? .22f : .55f);
    }

    public void Add(Vector3 at, Vector3 speed, float size, float grow, float life, Vector3 color, float thick)
    {
        _puffs[_nextPuff++ % _puffs.Length] = new() { At = at, Was = at, Speed = speed, Size = size, Grow = grow, Life = life, Color = color, Thick = thick, Turn = _dice.In(0, 6) };
    }

    /// <summary>Water: a soft white body with droplets that fly ahead of it.</summary>
    public void Spray(Vector3 at, Vector3 speed, float size, int drops)
    {
        _puffs[_nextPuff++ % _puffs.Length] = new() { At = at, Was = at, Speed = speed, Size = size, Grow = size * 2.2f, Life = _dice.In(.5f, 1.3f), Color = new(.50f, .56f, .60f), Thick = .5f, Turn = _dice.In(0, 6), Heavy = 1 };
        for (int i = 0; i < drops; i++) _drops[_nextDrop++ % _drops.Length] = new() { At = at, Was = at, Speed = speed * _dice.In(.8f, 1.5f) + _dice.Ball() * 3.5f, Life = _dice.In(.6f, 1.8f), Heat = _dice.In(.5f, 1.3f) };
    }

    public void Sparks(Vector3 at, Vector3 speed, float spread, int count, float life = 1.6f)
    {
        for (int i = 0; i < count; i++)
        {
            var d = _dice.Ball(); d = Vector3.Normalize(d + new Vector3(0, .001f, 0)) * Pow(_dice.Next(), .6f);
            _sparks[_nextSpark++ % _sparks.Length] = new() { At = at, Was = at, Speed = speed + d * spread, Life = life * _dice.In(.35f, 1.2f), Heat = _dice.In(.6f, 1.4f) };
        }
    }

    public void Step(Storm storm, float t, Func<float, float, float> ground)
    {
        const float dt = 1f / 60;
        Parallel.For(0, _puffs.Length, i =>
        {
            ref var p = ref _puffs[i]; if (p.Life <= 0) return; p.Was = p.At; p.Age += dt; if (p.Age > p.Life) { p.Life = 0; return; }
            p.Speed += (storm.Wind(p.At, t) * .8f - p.Speed) * (dt * (p.Heavy > 0 ? .5f : 2.4f)); p.Speed.Y -= 9.81f * dt * p.Heavy; p.At += p.Speed * dt; float g = ground(p.At.X, p.At.Z) + .1f; if (p.At.Y < g) p.At.Y = g; p.Turn += dt * .5f;
        });
        for (int i = 0; i < _sparks.Length; i++)
        {
            ref var s = ref _sparks[i]; if (s.Life <= 0) continue; s.Was = s.At; s.Age += dt; if (s.Age > s.Life) { s.Life = 0; continue; }
            s.Speed += (storm.Wind(s.At, t) - s.Speed) * (dt * .55f); s.Speed.Y -= 9.81f * dt; s.At += s.Speed * dt;
            float g = ground(s.At.X, s.At.Z) + .02f; if (s.At.Y < g) { s.At.Y = g; s.Speed = new(s.Speed.X * .55f + (i % 7 - 3) * .5f, Abs(s.Speed.Y) * .42f, s.Speed.Z * .55f + (i % 5 - 2) * .5f); }
        }
        _live = 0;
        for (int i = 0; i < _drops.Length; i++)
        {
            ref var s = ref _drops[i]; if (s.Life <= 0) continue; _live++; s.Was = s.At; s.Age += dt; if (s.Age > s.Life) { s.Life = 0; continue; }
            s.Speed += (storm.Wind(s.At, t) - s.Speed) * (dt * .8f); s.Speed.Y -= 9.81f * dt; s.At += s.Speed * dt; float g = ground(s.At.X, s.At.Z) + .03f; if (s.At.Y < g) { s.At.Y = g; s.Speed = new(s.Speed.X * .7f, Abs(s.Speed.Y) * .25f, s.Speed.Z * .7f); }
        }
        Parallel.For(0, (_motes.Length + 127) / 128, b =>
        {
            for (int i = b * 128, end = Math.Min(_motes.Length, i + 128); i < end; i++)
            {
                ref var m = ref _motes[i]; m.Was = m.At; var w = storm.Wind(m.At, t);
                m.Speed += (w - m.Speed) * (dt * (m.Size < .12f ? 6 : 3.4f)); m.Speed.Y -= (m.Size < .12f ? 1.2f : 2.6f) * dt; m.At += m.Speed * dt; m.Phase += m.Rate * dt;
                float g = ground(m.At.X, m.At.Z) + .03f; if (m.At.Y < g) { m.At.Y = g; m.Speed.Y = Abs(m.Speed.Y) * .5f + Abs(m.Speed.X) * .06f; }
                var d = (m.At - _middle) / _span; var o = m.At;
                if (d.X > 1) o.X -= 2 * _span.X; else if (d.X < -1) o.X += 2 * _span.X;
                if (d.Z > 1) o.Z -= 2 * _span.Z; else if (d.Z < -1) o.Z += 2 * _span.Z;
                if (d.Y > 1) o.Y = _middle.Y - _span.Y; if (o != m.At) m.At = m.Was = o;
            }
        });
    }

    public void Draw(Scene scene, float blend, Vector3 eye)
    {
        bool any = false;
        for (int i = 0; i < _puffs.Length; i++)
        {
            ref var p = ref _puffs[i]; float k = p.Life > 0 ? Math.Clamp((p.Age - (1 - blend) / 60) / p.Life, 0, 1) : 1;
            if (p.Life <= 0) { if (_puffData[i].W > 0) { _puffAt[i] = new(Matrix4x4.CreateScale(0), default); _puffData[i] = default; any = true; } continue; }
            float size = p.Size + p.Grow * Sqrt(k) * 1.6f;
            var center = Vector3.Lerp(p.Was, p.At, blend);
            // Ease the dust in as it forms, then thin it when passing
            // through the cloud so its billboard cannot fill the lens.
            float rise = Min(1, k * 12);
            float near = Math.Clamp((Vector3.Distance(center, eye) - .25f) / Max(.5f, size * .75f), 0, 1);
            float fade = p.Thick * rise * rise * (3 - 2 * rise) * (1 - k) * (1 - k) * near;
            any = true;
            _puffAt[i] = new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), new(p.Color, fade));
            _puffData[i] = new(p.Turn, i * .137f, k, 1);
        }
        if (any) { InstanceData.MarkChanged(_puffData); scene.Batches.Add(_puffAt.Bind(_puff, RenderPass.Transparent) with { Data = _puffData, SoftDistance = 1.2f }); }
        bool hot = false;
        for (int i = 0; i < _sparks.Length; i++)
        {
            ref var s = ref _sparks[i]; if (s.Life <= 0) { if (_sparkAt[i].Model.M11 != 0) _sparkAt[i] = new(Matrix4x4.CreateScale(0), default); continue; }
            hot = true; var at = Vector3.Lerp(s.Was, s.At, blend); float k = Math.Clamp((s.Age - (1 - blend) / 60) / s.Life, 0, 1);
            // The matrix carries the streak: the vertex function draws from tail to head.
            var tail = s.Speed * -.022f; _sparkAt[i] = new(new(.016f, 0, 0, 0, tail.X, tail.Y, tail.Z, 0, 0, 0, .016f, 0, at.X, at.Y, at.Z, 1), new(s.Heat * (1 - k), k, 0, 1));
        }
        if (hot) scene.Batches.Add(_sparkAt.Bind(_spark, RenderPass.Transparent));
        if (_live > 0)
        {
            for (int i = 0; i < _drops.Length; i++)
            {
                ref var s = ref _drops[i]; if (s.Life <= 0) { if (_dropAt[i].Model.M11 != 0) _dropAt[i] = new(Matrix4x4.CreateScale(0), default); continue; }
                var at = Vector3.Lerp(s.Was, s.At, blend); var tail = s.Speed * -.012f; float w = .03f * s.Heat; _dropAt[i] = new(new(w, 0, 0, 0, tail.X, tail.Y, tail.Z, 0, 0, 0, w, 0, at.X, at.Y, at.Z, 1), new(1, 1, 1, Min(1, (1 - s.Age / s.Life) * 3)));
            }
            scene.Batches.Add(_dropAt.Bind(_bead, RenderPass.Transparent));
        }
        if (_moteAt != null)
        {
            for (int i = 0; i < _motes.Length; i++)
            {
                ref var m = ref _motes[i]; float a = m.Phase - (1 - blend) * m.Rate / 60; var p = Vector3.Lerp(m.Was, m.At, blend);
                // A scrap right at the lens would black out the whole picture for a frame.
                float size = m.Size * Math.Clamp(Vector3.Distance(p, eye) / (m.Size * 5) - .4f, 0, 1);
                _moteAt[i] = _moteAt[i] with { Model = Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(a, a * .73f + i, a * .41f + i * 2) * Matrix4x4.CreateTranslation(p) };
            }
            scene.Batches.Add(_moteAt.Bind(_mote) with { Data = _moteData });
        }
        if (_rain != null) scene.Batches.Add(new(_drop, _rain) { Passes = RenderPass.Transparent, Bounds = new(new(-9000), new(9000)) });
    }
}
