namespace MantisProject;

/// <summary>
/// The rest of the town, out to the horizon. A building that the wind can damage while the camera looks is made of
/// pieces like those in front, only larger ones. The others stand still, so a few plates are enough. Where the
/// storm has already been, only floors, stumps of walls and heaps of boards are left.
/// </summary>
public sealed class Backdrop(Look look, uint seed, Func<float, float, float> clear, Works works, Func<float, float, bool> reached, Func<float, float, float, float> hold, Func<float, float, float> away)
{
    /// <summary>Buildings that the wind can take apart.</summary>
    public int Loose { get; private set; }
    static readonly (Vertex[], uint[]) Plain = Forms.Board(0), Edged = Forms.Box(.02f), Pipe = Forms.Tube(8), Spire = Forms.Tube(4, .02f), Cone = Forms.Tube(12, .05f), Gable = Triangle();
    readonly Dictionary<(object, Stuff), ((Vertex[] V, uint[] I) Form, Stuff Stuff, List<Instance> At, List<Vector4> Data)> _heaps = [];
    Dice _dice = new(seed * 31 + 5);

    /// <summary>How far a place is outside the strongest wind, in metres, over the whole shot.</summary>
    public float Clear(float x, float z) => clear(x, z);

    static (Vertex[], uint[]) Triangle()
    {
        var b = new Forms.Builder(); Vector3 l = new(-.5f, 0, .5f), r = new(.5f, 0, .5f), t = new(0, 1, .5f), back = new(0, 0, -1);
        var n = Vector3.UnitZ; b.Tri(b.Put(l, n, 4), b.Put(r, n, 4), b.Put(t, n, 4)); b.Tri(b.Put(r + back, -n, 5), b.Put(l + back, -n, 5), b.Put(t + back, -n, 5)); return b.Done;
    }

    void Put((Vertex[] V, uint[] I) form, Stuff stuff, Vector3 at, Quaternion turn, Vector3 size, Vector4 tint, Vector4 data)
    {
        if (!_heaps.TryGetValue((form.V, stuff), out var h)) _heaps[(form.V, stuff)] = h = (form, stuff, [], []);
        h.At.Add(new(Works.Model(size, turn, at), tint)); h.Data.Add(data);
    }

    /// <summary>A box by its middle, size and heading.</summary>
    public void Box(Vector3 at, Vector3 size, Quaternion turn, Stuff stuff, Vector3 tint) => Put(Plain, stuff, at, turn, size, new(tint, 1), new(0, size.Y * .5f, at.Y, _dice.Next()));
    /// <summary>Four outer walls: the scan shows on every side, not only on the front.</summary>
    void Shaft(Vector3 at, Vector3 size, Quaternion turn, Stuff stuff, Vector3 tint)
    {
        for (int s = 0; s < 4; s++) { var t = turn * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * PI / 2); float w = s % 2 == 0 ? size.X : size.Z, off = (s % 2 == 0 ? size.Z : size.X) * .5f - .1f; Put(Plain, stuff, at + Vector3.Transform(Vector3.UnitZ, t) * off, t, new(w, size.Y, .2f), new(tint, 1), new(s * 4, size.Y * .5f, at.Y, .4f)); }
    }
    public void Pole(Vector3 at, float height, float wide, Stuff stuff, Vector3 tint) => Put(Pipe, stuff, at + new Vector3(0, height * .5f, 0), Quaternion.Identity, new(wide, height, wide), new(tint, 1), new(0, 0, height * .5f, _dice.Next()));

    /// <summary>A sash window: casing, pane and cross bar, standing out of a wall that faces the third axis.</summary>
    public void Window(Vector3 at, Quaternion turn, float w, float h, Vector3 trim, float light, Stuff glass = Stuff.Glass)
    {
        var n = Vector3.Transform(Vector3.UnitZ, turn); float s = _dice.Next();
        Put(Plain, Stuff.Trim, at + n * .03f, turn, new(w + .24f, h + .24f, .10f), new(trim, 1), new(0, 0, at.Y, s));
        Put(Plain, glass, at + n * .06f, turn, new(w, h, .10f), new(_dice.Next() < .45f ? light : 0, .7f, _dice.Next() < .3f ? 1 : .1f, 1), new(w * .5f, h * .5f + .7f, at.Y, s));
        if (glass == Stuff.Glass) Put(Plain, Stuff.Trim, at + n * .08f, turn, new(w, .06f, .10f), new(trim, 1), new(0, 0, at.Y, s));
    }

    static readonly Vector3[] Paints = [new(1.2f, 1.26f, 1.28f), new(.50f, .66f, .74f), new(1.18f, 1.06f, .78f), new(.66f, .78f, .64f), new(1.0f, .60f, .50f), new(.42f, .47f, .55f), new(1.25f, 1.2f, 1.1f), new(.80f, .74f, .66f), new(.62f, .24f, .18f)];
    static readonly Vector3[] Shingles = [new(.52f, .52f, .56f), new(.62f, .52f, .46f), new(.42f, .43f, .46f), new(.7f, .62f, .56f), new(.5f, .36f, .3f)];

    /// <summary>A wooden house. The ridge runs along x, or a wing crosses it. The front faces z.</summary>
    public void House(Vector3 at, float yaw, float light = 0)
    {
        float left = Clear(at.X, at.Z); if (left < 4) { Ruin(at, yaw); return; } bool plain = away(at.X, at.Z) > 380;
        bool torn = left < 22 && _dice.Next() < .7f; int floors = _dice.Next() < .42f ? 2 : 1; float l = _dice.In(9.5f, 14), d = _dice.In(7.4f, 9.6f);
        var paint = Paints[_dice.Pick(Paints.Length)] * _dice.In(.85f, 1.05f); var roof = Shingles[_dice.Pick(Shingles.Length)]; var clad = _dice.Next() < .6f ? Stuff.Siding : Stuff.Clapboard;
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q); var white = new Vector3(.95f, .95f, .93f); float side = _dice.Next() < .5f ? -1 : 1;
        if (reached(at.X, at.Z))
        {
            Loose++; works.House(at, yaw, l, d, floors, clad, paint, roof, hold(at.X, at.Z, 2700), false, _dice.Next() < .12f, true);
            Box(P(0, -.15f, d * .5f + 4.6f), new(1.2f, .5f, 5.4f), q, Stuff.Concrete, Vector3.One); Box(P(side * (l * .5f + 2), -.15f, d * .5f + 3), new(2.9f, .5f, 9), q, Stuff.Concrete, new(.9f)); return;
        }
        Body(at, yaw, l, d, floors, clad, paint, roof, light, torn, true, 1, plain); if (plain) return;
        // A wing toward the street, a porch, a garage or a chimney: no two roofs in a row look alike.
        float kind = _dice.Next();
        if (kind < .38f) Body(P(side * l * .26f, 0, d * .5f + 1), yaw + PI / 2, 5.5f, l * .40f, floors, clad, paint, roof, light, false);
        else if (kind < .85f)
        {
            float w = l * _dice.In(.45f, .95f), y = 2.9f; Box(P(0, .22f, d * .5f + 1), new(w, .44f, 2), q, Stuff.Board, Vector3.One);
            for (int i = 0; i < 4; i++) Box(P(w * (i / 3f - .5f) * .96f, 1.65f, d * .5f + 1.85f), new(.13f, 2.5f, .13f), q, Stuff.Trim, white);
            Put(Plain, Stuff.Roof, P(0, y + .22f, d * .5f + 1), q * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .2f - PI / 2), new(w + .5f, 2.4f, .1f), new(roof, 1), new(0, 0, 3, _dice.Next()));
        }
        if (_dice.Next() < .45f)
        {
            float gx = side * (l * .5f + 2); Body(P(gx, 0, -.8f), yaw + PI / 2, 6.5f, 3.9f, 1, clad, paint, roof, 0, false, false);
            Box(P(gx, 1.35f, 2.47f), new(2.8f, 2.2f, .08f), q, Stuff.Trim, white * .85f);
        }
        Box(P(-side * l * .3f, .45f + floors * 2.75f + d * .33f + .8f, -d * .12f), new(.75f, 2.4f, .75f), q, Stuff.Brick, Vector3.One);
        // The path, the drive and what stands in the garden.
        Box(P(0, -.15f, d * .5f + 4.6f), new(1.2f, .5f, 5.4f), q, Stuff.Concrete, Vector3.One); Box(P(side * (l * .5f + 2), -.15f, d * .5f + 3), new(2.9f, .5f, 9), q, Stuff.Concrete, new(.9f));
        if (_dice.Next() < .5f) Body(P(-side * l * .4f, 0, -d * .5f - 8), yaw + _dice.Pick(2) * PI / 2, 3.4f, 2.6f, 1, Stuff.Board, new(.9f), roof, 0, false, false, .8f);
        if (_dice.Next() < .6f) { var c = new Vector3(_dice.In(.6f, 1)); Box(P(0, .8f, -d * .5f - 12), new(l + 6, 1.55f, .05f), q, Stuff.Board, c); foreach (float s in (float[])[-1, 1]) Box(P(s * (l * .5f + 3), .8f, -d * .5f - 7), new(.05f, 1.55f, 10), q, Stuff.Board, c); }
    }

    /// <summary>Walls with windows on every side below a gable roof.</summary>
    void Body(Vector3 at, float yaw, float l, float d, int floors, Stuff clad, Vector3 paint, Vector3 roof, float light, bool torn, bool windows = true, float scale = 1, bool plain = false)
    {
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); float f = .45f * scale, h = floors * 2.75f * scale, rise = d * .33f, over = .45f * scale; float tone = _dice.Next(); var trim = new Vector3(.95f, .95f, .93f);
        Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q);
        Box(P(0, f * .5f - .3f, 0), new(l, f + .6f, d), q, Stuff.Concrete, Vector3.One);
        for (int s = 0; s < 4; s++)
        {
            float w = s % 2 == 0 ? l : d, off = (s % 2 == 0 ? d : l) * .5f; var t = q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * PI / 2); var n = Vector3.Transform(Vector3.UnitZ, t); var x = Vector3.Transform(Vector3.UnitX, t);
            var middle = P(0, f + h * .5f, 0) + n * (off - .1f); Put(Plain, clad, middle, t, new(w, h, .2f), new(paint, 1), new(s * 5, h * .5f, middle.Y, tone));
            if (!plain) foreach (float e in (float[])[-1, 1]) Put(Plain, Stuff.Trim, middle + x * (e * (w * .5f - .06f)) + n * .1f, t, new(.14f, h, .05f), new(trim, 1), new(0, 0, middle.Y, tone));
            if (s % 2 == 1) Put(Gable, clad, P(0, f + h, 0) + n * (off - .1f), t, new(w, rise, .2f), new(paint, 1), new(s * 5, h, f + h, tone));
            if (!windows) continue; int count = Math.Max(1, (int)(w / 3.1f));
            for (int k = 0; k < floors; k++) for (int i = 0; i < count; i++)
            {
                var c = P(0, f + k * 2.75f + 1.55f, 0) + n * (off + .01f) + x * (w * ((i + .5f) / count - .5f));
                if (s == 0 && k == 0 && i == count / 2) { Put(Plain, Stuff.Trim, c - new Vector3(0, .45f, 0), t, new(1.25f, 2.25f, .1f), new(trim, 1), new(0, 0, c.Y, tone)); Put(Plain, Stuff.Trim, c - new Vector3(0, .5f, 0) + n * .03f, t, new(.95f, 2.1f, .1f), new(paint.X * .3f + .1f, paint.Y * .25f, paint.Z * .25f, 1), new(0, 0, c.Y, tone)); continue; }
                if (plain) Put(Plain, Stuff.Glass, c, t, new(1.1f, 1.5f, .1f), new(0, .7f, .1f, 1), new(.5f, 1.4f, c.Y, tone)); else Window(c, t, 1.0f, 1.4f, trim, light);
            }
        }
        float slope = Sqrt(d * d * .25f + rise * rise), pitch = Atan2(rise, d * .5f), long_ = slope + over;
        for (int s = 0; s < 2; s++)
        {
            var t = q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * PI); var lay = t * Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch - PI / 2); Vector3 up = Vector3.Transform(Vector3.UnitY, lay), n = Vector3.Transform(Vector3.UnitZ, lay), x = Vector3.Transform(Vector3.UnitX, lay);
            var ridge = P(0, f + h + rise, 0); var middle = ridge - up * (long_ * .5f) + n * .1f;
            if (torn && s == 0)
            {
                // The wind has peeled this side: rafters, and what is left of the shingles.
                for (float u = -l * .5f; u <= l * .5f; u += 1.2f) Put(Plain, Stuff.Lumber, middle + x * u - n * .05f, lay, new(.07f, long_, .16f), Vector4.One, new(0, 0, middle.Y, tone));
                float part = _dice.In(.2f, .5f); Put(Plain, Stuff.Roof, middle + x * (l * (.5f - part * .5f)), lay, new(l * part, long_, .1f), new(roof, 1), new(0, 0, middle.Y, tone)); continue;
            }
            Put(Plain, Stuff.Roof, middle, lay, new(l + 2 * over, long_, .1f), new(roof, 1), new(s * 9, long_ * .5f, middle.Y, tone)); if (plain) continue;
            Put(Plain, Stuff.Trim, middle - up * (long_ * .5f) - n * .08f, t, new(l + 2 * over, .18f, .08f), new(trim, 1), new(0, 0, middle.Y, tone));
            foreach (float e in (float[])[-1, 1]) Put(Plain, Stuff.Trim, middle + x * (e * (l * .5f + over)) - n * .07f, lay, new(.05f, long_, .2f), new(trim, 1), new(0, 0, middle.Y, tone));
        }
    }

    /// <summary>What the storm has left of a house.</summary>
    public void Ruin(Vector3 at, float yaw)
    {
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); float l = _dice.In(10, 13), d = _dice.In(7.5f, 9); var paint = Paints[_dice.Pick(Paints.Length)];
        Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q);
        Box(P(0, .2f, 0), new(l, .5f, d), q, Stuff.Concrete, Vector3.One); Box(P(0, .46f, 0), new(l - .3f, .06f, d - .3f), q, Stuff.Floor, Vector3.One);
        for (int i = 0; i < 5; i++) { float w = _dice.In(.8f, 3), h = _dice.In(.5f, 2.6f); bool side = _dice.Next() < .5f; Box(P(side ? _dice.In(-l, l) * .4f : (_dice.Pick(2) - .5f) * l, .45f + h * .5f, side ? (_dice.Pick(2) - .5f) * d : _dice.In(-d, d) * .4f), side ? new(w, h, .18f) : new(.18f, h, w), q, Stuff.Siding, paint); }
        for (int i = 0; i < 46; i++)
        {
            float r = _dice.In(0, 11), a = _dice.In(0, 2 * PI), pile = Exp(-r * r / 30) * 1.4f; var p = at + new Vector3(Cos(a) * r, .12f + pile * _dice.Next(), Sin(a) * r); var t = Quaternion.CreateFromYawPitchRoll(_dice.In(0, 6.3f), _dice.In(-.35f, .35f), _dice.In(-.35f, .35f)); int k = i % 6;
            if (k < 3) Box(p, new(_dice.In(1, 4.5f), .05f, .14f), t, Stuff.Lumber, Vector3.One);
            else Box(p, new(_dice.In(.5f, 2.4f), .06f, _dice.In(.4f, 1.6f)), t, k == 3 ? Stuff.Roof : k == 4 ? Stuff.Siding : Stuff.Plywood, k == 3 ? Shingles[0] : k == 4 ? paint : Vector3.One);
        }
    }

    /// <summary>A brick block of the old centre: shop windows below, rows of sashes above, a cornice and things on the roof. The front faces z.</summary>
    public void Block(Vector3 at, float yaw, float w, float d, int floors, Stuff brick, Vector3 trim, float light = 0)
    {
        if (Clear(at.X, at.Z) < 2) { Ruin(at, yaw); return; }
        if (reached(at.X, at.Z))
        {
            // The clamps of the roof give way before the walls, which stand by their weight.
            Loose++; var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); Vector3 along = Vector3.Transform(Vector3.UnitX, turn), ahead = Vector3.Transform(Vector3.UnitZ, turn);
            works.Shop(at - along * (w * .5f) + ahead * (d * .5f), along, w, d, floors, brick, trim, default, new(.2f), hold(at.X, at.Z, 3500), light, false, 0, true); return;
        }
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); float h = 3.9f + (floors - 1) * 3.3f + 1.1f, tone = _dice.Next(); var tint = new Vector4(new Vector3(_dice.In(.8f, 1.1f)), 1);
        Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q);
        for (int s = 0; s < 4; s++)
        {
            float wide = s % 2 == 0 ? w : d, off = (s % 2 == 0 ? d : w) * .5f; var t = q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * PI / 2); var n = Vector3.Transform(Vector3.UnitZ, t); var x = Vector3.Transform(Vector3.UnitX, t);
            var c = P(0, h * .5f, 0) + n * (off - .15f); Put(Plain, brick, c, t, new(wide, h, .3f), tint, new(s * 7, h * .5f, c.Y, tone));
            int bays = Math.Max(2, (int)(wide / 2.7f));
            for (int k = s == 0 ? 1 : 0; k < floors; k++) for (int i = 0; i < bays; i++)
            {
                if (s != 0 && _dice.Next() < .3f) continue; var m = P(0, k == 0 ? 2 : 3.9f + (k - 1) * 3.3f + 1.65f, 0) + n * off + x * (wide * ((i + .5f) / bays - .5f));
                Window(m, t, 1.05f, 1.9f, trim, light); Put(Plain, Stuff.Concrete, m - new Vector3(0, 1.1f, 0) + n * .06f, t, new(1.5f, .16f, .24f), Vector4.One, new(0, 0, m.Y, tone)); Put(Plain, Stuff.Concrete, m + new Vector3(0, 1.12f, 0) + n * .04f, t, new(1.5f, .26f, .16f), Vector4.One, new(0, 0, m.Y, tone));
            }
            if (s == 0)
            {
                int panes = Math.Max(2, (int)(w / 2.4f)); for (int i = 0; i < panes; i++) Window(P(0, 1.75f, 0) + n * off + x * ((w - 1) * ((i + .5f) / panes - .5f)), t, (w - 1) / panes - .3f, 2.4f, trim, light * 1.5f, Stuff.Shop);
                Put(Plain, Stuff.Trim, P(0, 3.35f, 0) + n * (off + .1f), t, new(w - .8f, .75f, .3f), new(trim, 1), new(0, 0, 3.3f, tone));
            }
            for (int k = 0; k < 3; k++) Put(Plain, Stuff.Trim, P(0, h - .45f + k * .17f, 0) + n * (off + (s == 0 ? .08f + k * .1f : .03f)), t, new(wide + .1f, .17f, s == 0 ? .3f + k * .2f : .12f), new(trim, 1), new(0, 0, h, tone));
        }
        Box(P(0, h - 1, 0), new(w - .3f, .2f, d - .3f), q, Stuff.Dark, Vector3.One);
        for (int i = 0; i < 2 + _dice.Pick(3); i++) { var size = new Vector3(_dice.In(1, 2.6f), _dice.In(.9f, 2), _dice.In(1, 2.2f)); Box(P(_dice.In(-.35f, .35f) * w, h - .9f + size.Y * .5f, _dice.In(-.35f, .35f) * d), size, q, Stuff.Corrugated, new(.9f)); }
        Box(P(w * .38f, h + .6f, -d * .3f), new(.9f, 3, .9f), q, brick, new(.9f)); if (_dice.Next() < .5f) Pole(P(-w * .3f, h - 1, d * .1f), 5, .06f, Stuff.Steel, Vector3.One);
    }

    /// <summary>A white wooden church with its steeple, the tallest thing in most small towns.</summary>
    public void Church(Vector3 at, float yaw)
    {
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); Vector3 white = new(1.25f, 1.25f, 1.2f), slate = new(.42f, .43f, .48f); Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q);
        if (Clear(at.X, at.Z) < 2) { Ruin(at, yaw); Ruin(P(0, 0, 9), yaw); return; }
        if (reached(at.X, at.Z)) { Loose++; float firm = hold(at.X, at.Z, 2700); works.House(at, yaw + PI / 2, 22, 11, 2, Stuff.Clapboard, white, slate, firm, false, false, true); works.Steeple(P(0, 0, 12), q, white, slate, firm); return; }
        Body(at, yaw + PI / 2, 22, 11, 2, Stuff.Clapboard, white, slate, 0, false);
        Shaft(P(0, 8, 12), new(4.6f, 16, 4.6f), q, Stuff.Clapboard, white); Box(P(0, 16.1f, 12), new(5.2f, .4f, 5.2f), q, Stuff.Trim, white); Shaft(P(0, 18.2f, 12), new(3.6f, 3.8f, 3.6f), q, Stuff.Clapboard, white); Box(P(0, 20.2f, 12), new(4.1f, .3f, 4.1f), q, Stuff.Trim, white);
        Put(Spire, Stuff.Roof, P(0, 26.3f, 12), q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI / 4), new(4.9f, 12, 4.9f), new(slate, 1), new(0, 0, 20, .4f));
        for (int s = 0; s < 4; s++) { var t = q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * PI / 2); var n = Vector3.Transform(Vector3.UnitZ, t); Window(P(0, 18.2f, 12) + n * 1.8f, t, 1.2f, 2.2f, white, 0); Window(P(0, 11, 12) + n * 2.3f, t, 1.1f, 2.4f, white, 0); }
    }

    /// <summary>A grain elevator: a row of concrete silos with the head house on top.</summary>
    public void Elevator(Vector3 at, float yaw, int silos = 5)
    {
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); Vector3 P(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), q); float w = silos * 7.2f;
        for (int i = 0; i < silos; i++) for (int s = -1; s <= 1; s += 2) Pole(P((i + .5f) * 7.2f - w * .5f, 0, s * 3.6f), 30, 7.4f, Stuff.Concrete, new(1.15f));
        Box(P(0, 32.2f, 0), new(w - 2, 4.4f, 6), q, Stuff.Concrete, new(1.1f)); Box(P(-w * .5f - 4, 21, 0), new(8, 42, 9), q, Stuff.Concrete, new(1.12f)); Box(P(-w * .5f - 4, 42.3f, 0), new(8.6f, .6f, 9.6f), q, Stuff.Concrete, Vector3.One);
        for (int i = 0; i < 5; i++) Window(P(-w * .5f - 4, 10 + i * 6.5f, 4.5f), q, 1.2f, 1.6f, new(.5f), 0); Body(P(w * .5f + 9, 0, 0), yaw, 16, 11, 2, Stuff.Corrugated, new(.95f), new(.8f), 0, false, false);
    }

    /// <summary>A water tower on six legs.</summary>
    public void Tower(Vector3 at)
    {
        for (int i = 0; i < 6; i++) { float a = i * PI / 3; var o = new Vector3(Cos(a), 0, Sin(a)); Vector3 p = at + o * 7, r = at + o * 5.2f + new Vector3(0, 25, 0), y = r - p; Put(Pipe, Stuff.Steel, (p + r) * .5f, Works.Axes(Vector3.Cross(y, o), y), new(.6f, y.Length(), .6f), Vector4.One, new(0, 0, 9, .3f)); }
        Pole(at, 25, 1.2f, Stuff.Tank, new(.8f)); Pole(at + new Vector3(0, 25, 0), 7.5f, 11.4f, Stuff.Tank, new(.85f)); Put(Cone, Stuff.Tank, at + new Vector3(0, 33.8f, 0), Quaternion.Identity, new(11.8f, 2.7f, 11.8f), new(.62f, .67f, .68f, 1), new(0, 0, 30, .2f));
    }

    /// <summary>A long metal shed with a low roof.</summary>
    public void Shed(Vector3 at, float yaw, float l, float d, Vector3 paint) { if (Clear(at.X, at.Z) < 2) Ruin(at, yaw); else if (reached(at.X, at.Z)) { Loose++; works.Shed(at, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), l, d, paint, hold(at.X, at.Z, 2600)); } else Body(at, yaw, l, d, 2, Stuff.Corrugated, paint, new(.8f), 0, false, false); }

    /// <summary>A utility pole with its cross arm, for lines too far away to swing.</summary>
    public void Mast(Vector3 at, Vector3 along, float span)
    {
        along = Vector3.Normalize(along); var side = Vector3.Cross(Vector3.UnitY, along); var q = Works.Axes(side, Vector3.UnitY); float lean = _dice.In(-.02f, .02f); Pole(at, 10, .3f, Stuff.Timber, new(.8f)); Box(at + new Vector3(0, 9.3f, 0), new(2.4f, .12f, .1f), q, Stuff.Timber, new(.8f + lean));
        if (span <= 0) return;
        foreach (float s in (float[])[-1.05f, -.4f, 1.05f]) for (int i = 0; i < 6; i++)
        {
            Vector3 Hang(float k) => at + along * (span * k) + side * s + new Vector3(0, 9.5f - 4 * k * (1 - k) * .9f, 0); Vector3 a = Hang(i / 6f), b = Hang((i + 1) / 6f), y = b - a;
            Put(Plain, Stuff.Dark, (a + b) * .5f, Works.Axes(side, y), new(.035f, y.Length(), .035f), Vector4.One, new(0, 0, 9, .5f));
        }
    }

    public IEnumerable<Batch> Batches()
    {
        foreach (var (form, stuff, at, data) in _heaps.Values)
            yield return new(new(form.V, form.I) { Shading = look.Of(stuff) }, [.. at]) { Data = [.. data], StaticTransforms = true };
    }
    public int Count => _heaps.Values.Sum(h => h.At.Count);
}
