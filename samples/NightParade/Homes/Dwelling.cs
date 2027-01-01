using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The inside of a house in the street of Momiji that one can enter: earth behind the door, boards at the height of a knee beside it, paper toward the street. What lies in it is told by <see cref="Three"/>.
/// The door is the one that slides anyway, and the fact "door.HOUSE" keeps whether it stands open. X runs along the front, Z out to the street, Y up from the street, all from the middle of the room.
/// </summary>
internal sealed class Dwelling
{
    public const float Earth = .30f, Raised = .68f, Lintel = 2.18f, Ken = Townhouse.Ken;
    /// <summary>Half of the room, the edge of the boards, and on which side of the earth they lie.</summary>
    public readonly float X, Z, Edge; public readonly int Side; public readonly int Number, Door;
    public readonly Townhouse House; public readonly Homestead Lot, Home; private readonly House _shut; private readonly Action<Dwelling, Maker, Maker> _things;
    private float Dice(int k) => Maker.Dice(k + Number * 211, 2400);

    public Dwelling(Townhouse house, Homestead lot, float deep, int side, Action<Dwelling, Maker, Maker> things, float daylit = .55f)
    {
        House = house; Lot = lot; Number = house.Seed; Side = side; _things = things; Door = Array.IndexOf(house.Front, Opening.Door); X = house.X - .08f; Z = deep / 2; float left = -house.X + Door * Ken; Edge = side > 0 ? left + Ken + .02f : left - .02f;
        Home = new() { House = new($"dwelling-{Number}", Build, house.X + 1.4f) { Plain = 6 }, At = lot.On(0, 0, house.Z - .08f - Z), Turn = lot.Turn, Aloft = true, Near = house.X + 2.4f, Room = new(X, 0, Z), Daylit = daylit, Moonlit = .16f, Window = new(side * X * .30f, 1.78f, Z - .42f), Rise = Raised * .3f, Walls = Boxes, Step = 1.2f };
        _shut = new($"dwelling-shade-{Number}", (m, _, _) => m.Flat(Looks.Dark, new(left, -.1f, Z), new(Ken, 0, 0), new(0, Lintel + .4f, 0), Vector3.UnitZ), 2);
    }
    public Vector3 On(Vector3 p) => Home.On(p.X, p.Y, p.Z);
    public float Left => -House.X + Door * Ken;
    /// <summary>From where to where the boards lie.</summary>
    public (float From, float To) Boards => Side > 0 ? (Edge, X) : (-X, Edge);
    public (float From, float To) Ground => Side > 0 ? (-X, Edge) : (Edge, X);
    /// <summary>The underside of what is above: the roof, or the ceiling below the upper floor.</summary>
    public float Top => House.Tall ? Townhouse.First - .06f : House.Plate;
    private float Under(float z) => House.Tall ? Top : House.Plate + .04f + (House.Z - Abs(z + House.Z - .08f - Z)) * .40f;

    // ---------------------------------------------------------------- whoever comes in

    private string Fact => "door." + Number;
    public bool Open(ProjectGame w) => w.Fact(Fact) == "open" || Held?.Invoke(w) == true;
    /// <summary>Whether somebody who lives here keeps the door open. Then nobody else shuts it.</summary>
    public Func<ProjectGame, bool>? Held;
    public Vector3 Local(Vector3 p) { var o = Home.On(0, 0, 0); var x = Home.On(1, 0, 0) - o; var z = Home.On(0, 0, 1) - o; p -= o; return new(Exact.Dot(p, x), p.Y, Exact.Dot(p, z)); }
    public bool Inside(Vector3 feet) { var p = Local(feet); return Math.Abs(p.X) < X && p.Z > -Z && p.Z < Z + .04f && p.Y is > -.2f and < 2.4f; }
    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; float far = Exact.Far(h.Feet, Home.At); if (Open(w)) { if (far > 45) w.Facts.Remove(Fact); return; } if (far > 9) return;
        // A shut door is as hard as the wall beside it.
        var p = Local(h.Feet); if (p.X < Left - .1f || p.X > Left + Ken + .1f || p.Z < Z - .34f || p.Z > Z + .42f || p.Y > 2) return; bool outside = p.Z > Z + .05f; h.Feet = Home.On(p.X, 0, outside ? Z + .42f : Z - .34f) with { Y = h.Feet.Y };
    }
    public void Solids(Plan plan, Func<ProjectGame, string?>? bolted = null)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); float side = House.X + .05f, back = Z + .08f - 2 * House.Z - .05f, front = Z + .10f, tall = House.Plate; var (a, b) = Boards; var (c, d) = Ground;
        Box(-side, side, back, -Z, -.3f, tall); Box(-side, -X, back, front, -.3f, tall); Box(X, side, back, front, -.3f, tall); Box(-side, Left + .06f, Z, front + .1f, -.3f, tall); Box(Left + .93f, side, Z, front + .1f, -.3f, tall); Box(Left, Left + Ken, Z, front, Lintel, tall);
        Box(c, d, -Z, front, -.3f, Earth); Box(a, b, -Z, Z, -.3f, Raised); if (House.Tall) Box(-X, X, -Z, Z, Top + .05f, tall);
        var door = On(new(Left + .80f, 1.16f, Z + .06f));
        plan.Handles.Add(new($"dwelling.{Number}.open", door, "Slide the door open", g => { if (bolted?.Invoke(g) is { } why && !Inside(g.Hunter.Feet)) { g.Cue("wood", door, .5f); g.Tell(why, 220); return; } g.Facts[Fact] = "open"; g.Cue("door", door, .7f); }) { Reach = 1.9f, When = g => !Open(g) });
        plan.Handles.Add(new($"dwelling.{Number}.shut", door, "Slide the door shut", g => { g.Facts.Remove(Fact); g.Cue("door", door, .6f); }) { Reach = 1.7f, When = g => Open(g) && Held?.Invoke(g) != true && Exact.Dot(g.Hunter.Sight, Exact.Unit(door - g.Hunter.Eyes)) > .93f });
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>Behind shut paper nobody sees the room.</summary>
    public bool Shows(Canvas canvas, ProjectGame w) { float far = Vector3.Distance(canvas.Eye, Home.On(0, 1, 0)); return far < 40 && (Inside(canvas.Eye - new Vector3(0, 1.5f, 0)) || Inside(w.Hunter.Feet) || Open(w) || Slit(canvas, w)); }
    /// <summary>Through a door that stands ajar one sees the room from a few steps away. From farther off the gap is dark.</summary>
    private bool Slit(Canvas canvas, ProjectGame w) => Three.Ajar(w, Number) > 0 && Local(canvas.Eye) is var p && p.Z > Z && Vector3.Distance(canvas.Eye, On(new(Left + .5f, 1.2f, Z))) < 6;
    public void Shade(Canvas canvas, ProjectGame w) { if (!Open(w) && Vector3.Distance(canvas.Eye, Home.At) < 30) _shut.Draw(canvas, Home.Place, Three.Ajar(w, Number) > 0 && !Shows(canvas, w) ? RenderPass.Both : RenderPass.Shadow); }

    private Vector4 Smoke(Vector3 p) { float w = .5f + .5f * Maker.Wave(p.X * 1.3f + p.Z * 1.7f, p.Y * 1.4f, 2401), high = Math.Clamp((p.Y - 1.9f + .4f * w) / 1.6f, 0, 1), foot = Math.Clamp((p.Y - .3f) / .35f, 0, 1); return new(new Vector3(1.28f, 1.19f, 1.05f) * (.84f + .22f * w) * (1 - (House.Tall ? .35f : .66f) * high) * (.72f + .28f * foot), 1); }

    private void Build(Maker m, Maker fine, Maker _)
    {
        var (a, b) = Boards; var (c, d) = Ground; float plate = House.Plate, top = Top; var frame = new Vector3(.72f, .64f, .57f);
        void Wall(Vector3 from, Vector3 to, float low, float high, Vector3 toward) { var way = to - from; float wide = way.Length(); m.Flat(Looks.Room, from + new Vector3(0, low, 0), way, new(0, high - low, 0), toward, null, Math.Max(2, (int)(wide / .26f)), Math.Max(2, (int)((high - low) / .26f)), .006f, Smoke); }
        foreach (int s in (int[])[-1, 1])
        {
            // The side walls reach up under the slope of the roof.
            float x = s * X; m.Sheet(Looks.Room, (u, v) => { float z = float.Lerp(-Z, Z, u); return new(x, float.Lerp(0, Under(z), v), z); }, 18, 14, new(-s, 0, 0), (u, v) => new(u * Z * 2, -v * 3.4f), (u, v) => { float z = float.Lerp(-Z, Z, u); return Smoke(new(x, float.Lerp(0, Under(z), v), z)); });
            for (float z = -Z + .06f; z < Z; z += (Z * 2 - .12f) / 2 - .001f) m.Timber(Looks.Smoked, new(x - s * .02f, 0, z), new(x - s * .02f, Under(z), z), .125f, .125f, Vector3.UnitX, null, .004f, default, .009f);
            foreach (float y in (float[])[2.10f]) m.Timber(Looks.Smoked, new(x - s * .025f, y, -Z), new(x - s * .025f, y, Z), .10f, .05f, Vector3.UnitY, frame, .003f);
        }
        // The back: clay over the earth, and two doors of old paper to the rooms that are nobody's business.
        Wall(new(c, 0, -Z), new(d, 0, -Z), 0, Under(-Z), Vector3.UnitZ); float mid = (a + b) / 2; Wall(new(a, 0, -Z), new(mid - .86f, 0, -Z), 0, Under(-Z), Vector3.UnitZ); Wall(new(mid + .86f, 0, -Z), new(b, 0, -Z), 0, Under(-Z), Vector3.UnitZ); Wall(new(mid - .86f, 0, -Z), new(mid + .86f, 0, -Z), Raised + 1.74f, Under(-Z), Vector3.UnitZ);
        foreach (int s in (int[])[0, 1])
        {
            float x0 = mid - .85f + s * .84f, z = -Z + .03f + s * .035f; m.Flat(Looks.Sheet, new(x0 + .03f, Raised + .05f, z), new(.80f, 0, 0), new(0, 1.62f, 0), Vector3.UnitZ, null, 6, 9, .002f, p => { float w = .5f + .5f * Maker.Wave(p.X * 2.3f, p.Y * 1.7f, 2402), hand = Exp(-Pow((p.X - x0 - (s == 0 ? .74f : .12f)) / .10f, 2) - Pow((p.Y - Raised - .80f) / .16f, 2)); return new(Vector3.Lerp(new(.74f, .64f, .47f), new(.56f, .46f, .32f), w) * (1 - .35f * hand), 1); });
            foreach (float x in (float[])[x0 + .02f, x0 + .84f]) m.Timber(Looks.Smoked, new(x, Raised, z + .008f), new(x, Raised + 1.70f, z + .008f), .040f, .030f, Vector3.UnitX, frame, .001f); foreach (float y in (float[])[.02f, 1.69f]) m.Timber(Looks.Smoked, new(x0, Raised + y, z + .008f), new(x0 + .86f, Raised + y, z + .008f), .045f, .030f, Vector3.UnitY, frame, .001f); m.Turned(Looks.Iron, new(x0 + (s == 0 ? .74f : .12f), Raised + .80f, z + .004f), [new(0, .001f), new(.022f, .001f), new(.027f, .004f), new(.029f, 0)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        }
        m.Timber(Looks.Smoked, new(a, Raised + 1.77f, -Z + .05f), new(b, Raised + 1.77f, -Z + .05f), .11f, .10f, Vector3.UnitY, frame, .003f); foreach (float x in (float[])[mid - .91f, mid + .91f, Edge]) m.Timber(Looks.Smoked, new(x, 0, -Z + .03f), new(x, Under(-Z), -Z + .03f), .12f, .12f, Vector3.UnitX, null, .004f, default, .009f);
        // Earth that feet have beaten, darker where water drips, and hollow before the step.
        m.Sheet(Looks.Doma, (u, v) => { float x = float.Lerp(c, d, u), z = float.Lerp(-Z, Z + .02f, v); return new(x, Earth + .010f * Maker.Wave(x * 1.9f, z * 1.9f, 2403) - .012f * Exp(-Pow((x - Left - .6f) / .45f, 2)), z); }, 20, 30, Vector3.UnitY, (u, v) => new(u * (d - c), v * Z * 2), (u, v) => { float x = float.Lerp(c, d, u), z = float.Lerp(-Z, Z, v), way = Exp(-Pow((x - Left - .6f) / .5f, 2)), w = .5f + .5f * Maker.Wave(x * 1.3f, z * 1.3f, 2404); return new(new Vector3(1.12f, 1.02f, .92f) * (.80f + .22f * w - .16f * way), 1); });
        int rows = (int)(Z * 2 / .235f); float each = Z * 2 / rows; for (int i = 0; i < rows; i++) { float z = -Z + (i + .5f) * each, seam = float.Lerp(a, b, .3f + .4f * Dice(i + 50)); foreach (var (p, q, k) in ((float, float, int)[])[(a, seam - .002f, 0), (seam + .002f, b, 1)]) { bool near = Side > 0 == (k == 0); m.Timber(Looks.Floor, new(p, Raised - .018f, z), new(q, Raised - .018f, z), each - .004f, .036f, Vector3.UnitZ, new Vector3(1.05f, .88f, .74f) * (.74f + .34f * Dice(i * 2 + k + 70) + (near ? .22f : 0)), .0012f); } }
        m.Timber(Looks.Pillar, new(Edge, Raised - .07f, -Z), new(Edge, Raised - .07f, Z), .15f, .14f, Vector3.UnitX, new(1.2f, 1.05f, .92f), .003f, default, .016f); m.Flat(Looks.Dark, new(Edge + Side * .05f, 0, -Z), new(0, 0, Z * 2), new(0, Raised - .1f, 0), new(-Side, 0, 0)); foreach (float z in (float[])[-Z + .5f, 0, Z - .5f]) m.Stone(Looks.Field, new(Edge, Earth + .05f, z), new(.24f, .24f, .22f), z, .6f, null, 12);
        // The front from inside: paper on a grid, a strip of it over the beam, clay above.
        for (int i = 0; i < House.Front.Length; i++)
        {
            float x0 = -House.X + i * Ken; bool door = i == Door; float low = Raised < .7f ? .66f : Raised, z = Z - .02f; m.Timber(Looks.Smoked, new(x0, 0, Z - .03f), new(x0, Under(Z), Z - .03f), .13f, .13f, Vector3.UnitX, null, .004f, default, .009f);
            Wall(new(x0, 0, z), new(x0 + Ken, 0, z), 2.50f, Under(Z), -Vector3.UnitZ); m.Timber(Looks.Smoked, new(x0, Lintel + .05f, Z - .05f), new(x0 + Ken, Lintel + .05f, Z - .05f), .12f, .12f, Vector3.UnitY, frame, .003f); m.Timber(Looks.Smoked, new(x0, 2.52f, Z - .04f), new(x0 + Ken, 2.52f, Z - .04f), .07f, .08f, Vector3.UnitY, frame, .003f); Paper(m, x0 + .05f, x0 + Ken - .05f, Lintel + .10f, 2.49f, z, 9, 1);
            if (door) continue; Wall(new(x0, 0, z), new(x0 + Ken, 0, z), 0, low, -Vector3.UnitZ); foreach (int s in (int[])[0, 1]) { float p = x0 + .07f + s * .82f, t = z - .02f - s * .035f; Paper(m, p + .03f, p + .82f, low + .05f, Lintel - .06f, t, 4, 6); foreach (float x in (float[])[p + .018f, p + .832f]) m.Timber(Looks.Hinoki, new(x, low, t - .005f), new(x, Lintel - .01f, t - .005f), .036f, .030f, Vector3.UnitX, frame * 1.2f, .001f); foreach (float y in (float[])[low + .03f, Lintel - .03f]) m.Timber(Looks.Hinoki, new(p, y, t - .005f), new(p + .85f, y, t - .005f), .045f, .030f, Vector3.UnitY, frame * 1.2f, .001f); }
        }
        m.Timber(Looks.Smoked, new(X, 0, Z - .03f), new(X, Under(Z), Z - .03f), .13f, .13f, Vector3.UnitX, null, .004f, default, .009f);
        // Whoever stands in the room sees the front against the day outside.
        m.Tone((look, p, to) => p.Z > Z - .16f && to.Z < -.25f ? Townhouse.Warm(look) : Vector3.One);
        if (House.Tall)
        {
            m.Flat(Looks.Dark, new(-X - .1f, top + .034f, -Z - .1f), new(X * 2 + .2f, 0, 0), new(0, 0, Z * 2 + .2f), -Vector3.UnitY);
            int n = (int)(X * 2 / .27f); float w = X * 2 / n; for (int i = 0; i < n; i++) m.Timber(Looks.Smoked, new(-X + (i + .5f) * w, top + .02f, -Z), new(-X + (i + .5f) * w, top + .02f, Z), w - .003f, .02f, Vector3.UnitX, new Vector3(1.25f, 1.12f, 1.0f) * (.7f + .5f * Dice(i + 20)), .001f); for (int i = 0; i * .90f < Z * 2; i++) m.Log(Looks.Smoked, new(-X, top - .05f, -Z + .4f + i * .90f), new(X, top - .05f, -Z + .42f + i * .90f), .062f, .055f, default, null, .05f, 9);
        }
        else
        {
            // Boards below the rafters of the shell, and rafters of their own: the sun finds its way through a thin roof, and nobody wants to see that from inside.
            float ridge = -(House.Z - .08f - Z); foreach (float end in (float[])[-Z, Z]) { float run = end - ridge; var down = new Vector3(0, Under(end) - Under(ridge), run); if (Abs(run) < .1f) continue; m.Flat(Looks.Reed, new(-X, Under(ridge) - .04f, ridge), new(X * 2, 0, 0), down, -Vector3.UnitY, new(1.5f, 1.35f, 1.2f), 8, 5); for (float x = -X + .3f; x < X; x += .60f) m.Timber(Looks.Smoked, new Vector3(x, Under(ridge) - .075f, ridge), new Vector3(x, Under(ridge) - .075f, ridge) + down, .06f, .07f, Vector3.UnitX, new(1.0f, .88f, .78f), .002f); }
            // Under an open roof: trunks from wall to wall, as crooked as they grew, and posts on them.
            foreach (float z in (float[])[-Z * .42f, Z * .46f]) { m.Log(Looks.Smoked, new(-X, plate - .12f, z), new(X, plate - .08f, z + .1f), .125f, .110f, new(0, .11f, .05f), new(.72f, .66f, .60f), .06f, 12); foreach (float x in (float[])[-X * .45f, X * .5f]) m.Log(Looks.Smoked, new(x, plate, z + .04f), new(x, Under(z) - .06f, z + .04f), .055f, .050f, default, new(.60f, .55f, .50f), .04f, 8); }
        }
        _things(this, m, fine);
    }
    /// <summary>Paper on a grid of thin bars. The day comes through it.</summary>
    private static void Paper(Maker m, float x0, float x1, float low, float high, float z, int across, int up)
    {
        m.Sheet(Looks.Paper, (u, v) => new(float.Lerp(x0, x1, u), float.Lerp(low, high, v), z), 6, 6, -Vector3.UnitZ, (u, v) => new(u * (x1 - x0) * 3.4f, v * (high - low) * 3.4f), (u, v) => new(new Vector3(.86f, .78f, .64f) * (.90f + .10f * Maker.Wave((x0 + u) * 5, v * 4, 2405)), 1));
        for (int i = 1; i < across; i++) { float x = float.Lerp(x0, x1, i / (float)across); m.Timber(Looks.Hinoki, new(x, low, z - .012f), new(x, high, z - .012f), .014f, .018f, Vector3.UnitX, new(.62f, .52f, .42f), .0004f); } for (int i = 1; i < up; i++) { float y = float.Lerp(low, high, i / (float)up); m.Timber(Looks.Hinoki, new(x0, y, z - .013f), new(x1, y, z - .013f), .014f, .016f, Vector3.UnitY, new(.62f, .52f, .42f), .0004f); }
    }

    /// <summary>What the light is followed through.</summary>
    private IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 clay = new(.26f, .19f, .12f), wood = new(.12f, .075f, .045f), floor = new(.20f, .125f, .08f), earth = new(.11f, .085f, .06f); (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c); const float t = .12f; float high = Under(0) + .2f; var (a, b) = Boards;
        yield return Box(-9, 9, -.4f, .02f, -9, 9, earth); yield return Box(-X, X, -.1f, Earth, -Z, Z, earth); yield return Box(a, b, 0, Raised, -Z, Z, floor); yield return Box(-X - t, -X, 0, high, -Z, Z, clay); yield return Box(X, X + t, 0, high, -Z, Z, clay); yield return Box(-X, X, 0, high, -Z - t, -Z, clay);
        for (int i = 0; i < House.Front.Length; i++) { float x = -House.X + i * Ken; if (i != Door) yield return Box(x, x + Ken, 0, .66f, Z, Z + t, clay); yield return Box(x, x + Ken, Lintel, House.Plate, Z, Z + t, clay); yield return Box(x - .06f, x + .06f, 0, 2.2f, Z, Z + t, wood); }
        if (House.Tall) { yield return Box(-X, X, Top, Top + .2f, -Z, Z, wood); yield break; }
        float run = House.Z + 1, pitch = Atan(.40f), middle = Z + .08f - House.Z; foreach (int s in (int[])[-1, 1]) yield return (new(0, House.Plate + .14f + (House.Z - run / 2) * .40f, middle + s * run / 2), new(X * 2 + 1, .16f, run / Cos(pitch)), s * pitch, wood);
    }
}
