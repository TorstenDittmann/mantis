namespace MantisProject;

/// <summary>What stands inside the buildings: inner walls, an upper floor and furniture that the wind takes once the shell is open.</summary>
public sealed partial class Works
{
    /// <summary>Where the lamps of the shops hang.</summary>
    public readonly List<Vector3> Rooms = [];
    readonly Dictionary<int, (int Heap, int Slot)[]> _more = [];
    readonly Dictionary<string, (Mesh[] Parts, Vector3 Size)> _goods = [];

    (Mesh[] Parts, Vector3 Size) Goods(string name)
    {
        if (_goods.TryGetValue(name, out var done)) return done;
        var (parts, min, max) = Props.File(name + ".2"); var lift = new Vector3(0, (max.Y - min.Y) * -.5f, 0); var list = new List<Mesh>();
        // Panes and liquids are left out. What remains is one mesh for most things.
        foreach (var p in parts.OrderByDescending(p => p.Mesh.Indices.Length))
        {
            if (p.Material.Contains("glass") || p.Material.Contains("liquid") || p.Material.Contains("bulb") || p.Material.Contains("led_")) continue;
            var f = p.Mesh.Material!.Value; var maps = p.Mesh.Maps; if (maps != null && (maps.Transmission > 0 || maps.Alpha != AlphaMode.Opaque)) maps = maps with { Transmission = 0, Alpha = AlphaMode.Opaque };
            list.Add(new([.. p.Mesh.Vertices.Select(v => v with { Position = v.Position + lift })], p.Mesh.Indices) { Shading = Look.Named("prop", f with { Emissive = default, Roughness = Max(f.Roughness, .4f) }).With("sort", new Vector4(2, .55f, 0, 0)), Maps = maps ?? new SurfaceMaps(), Uv1 = p.Mesh.Uv1 });
        }
        return _goods[name] = ([.. list], max - min);
    }

    /// <summary>A piece of furniture that stands on the floor at a place. Its front looks along its own z.</summary>
    public int Thing(string name, Vector3 floor, Quaternion turn, float mass, int support = -1, float scale = 1)
    {
        var (parts, size) = Goods(name); size *= scale; var at = floor + new Vector3(0, size.Y * .5f, 0); var tint = new Vector4(new Vector3(Dice.In(.85f, 1.1f)), .12f);
        float face = size.Y * Max(size.X, size.Z); int i = Pieces.Add(at, turn, size, mass, 900 + 55 * mass / Max(face, .1f), Building, support, (int)Stuff.Thing); Pieces.All[i].Inside = true;
        var slots = parts.Select(m => { int h = Stock.Heap(m); return (h, Stock.Put(h, Model(new(scale), turn, at), tint, new(Dice.Next(), Dice.Next(), at.Y, 0))); }).ToArray();
        _drawn.Add((slots[0].h, slots[0].Item2, new(scale))); if (slots.Length > 1) _more[i] = slots[1..]; return i;
    }

    static readonly Vector4[] Papers = [new(.80f, .84f, .74f, 1), new(.95f, .84f, .66f, 1), new(.66f, .78f, .86f, 1), new(.92f, .78f, .74f, 1), new(.94f, .92f, .86f, 1), new(.74f, .70f, .80f, 1)];

    void Partition(Vector3 a, Vector3 b, float height, float strength, Vector4 paper, float doorAt)
    {
        var x = b - a; float w = x.Length(); int first = Pieces.Count;
        Skin(a, x, Vector3.UnitY * height, .09f, Stuff.Drywall, paper, strength, 260, (u, v) => !(v < 2.1f && Abs(u - doorAt * w) < .55f), 1.1f, 3, 2); for (int i = first; i < Pieces.Count; i++) Pieces.All[i].Inside = true;
    }

    /// <summary>Rooms of a house. x runs along the front, z toward it. Every storey has four rooms.</summary>
    void Furnish(Vector3 at, Quaternion q, float l, float d, float f, int floors, float storey, float hold, bool full)
    {
        Vector3 P(float x, float y, float z) => at + Vector3.Transform(new(x, y, z), q); Quaternion Face(float yaw) => q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        float il = l - .16f, id = d - .16f, cut = -d * .08f; const float back = 0, left = PI / 2, right = -PI / 2, front = PI; var paper = Papers[Dice.Pick(Papers.Length)];
        for (int s = 0; s < floors; s++)
        {
            float y = f + .05f + s * storey, side = s == 0 ? l * .22f : -l * .1f, bath = l * .18f; int deck = -1;
            if (s > 0)
            {
                // The floor of the storey above, in sheets that drop when the walls below them go.
                int first = Pieces.Count; Skin(P(-il, y - .01f, id), Vector3.Transform(Vector3.UnitX, q) * (2 * il), Vector3.Transform(-Vector3.UnitZ, q) * (2 * id), .05f, Stuff.Floor, new(1.1f, 1.05f, 1, 1), 4200 * hold, 420, null, 1.9f, 2, 1); for (int i = first; i < Pieces.Count; i++) Pieces.All[i].Inside = true; deck = first;
            }
int Put(string name, float x, float z, float yaw, float mass) => Thing(name, P(x, y, z), Face(yaw), mass, deck < 0 ? -1 : Under(deck, P(x, y, z)));
            if (full || floors == 1)
            {
                Partition(P(-il, y, cut), P(il, y, cut), storey - .1f, 2600 * hold, paper, .3f); Partition(P(side, y, id), P(side, y, cut), storey - .1f, 2500 * hold, paper, .7f); Partition(P(bath, y, cut), P(bath, y, -id), storey - .1f, 2500 * hold, Papers[Dice.Pick(Papers.Length)], .25f);
            }
            if (s == 0)
            {
                // Living room, front left: the sofa looks at the television.
                float mx = (-il + side) * .5f; Put("tv-stand", -il + .3f, id * .45f, left, 55); Put("sofa", side - 1.0f, id * .45f, right, 62); Put("coffee-table", mx, id * .45f, left, 22); Put("armchair", mx - .3f, cut + .75f, back, 30);
                Carpet(P(mx, y + .012f, id * .45f), new(2.4f, .015f, 1.7f), Face(0)); if (full) { Put("bookshelf", -il + 1.1f, cut + .25f, back, 75); Put("floor-lamp", side - .8f, id - .8f, front, 9); }
                // Kitchen, front right.
                Put("refrigerator", il - .45f, cut + .5f, back, 85); Put("kitchen-base-unit-sink", il - .36f, id * .35f, right, 60); if (full) { Put("kitchen-base-unit-sink", il - .36f, id * .35f + 1.25f, right, 60); Put("wood-stove", il - 1.3f, cut + .45f, back, 90); }
                float tx = (side + il) * .5f - .2f, tz = id * .5f; Put("kitchen-table", tx, tz, 0, 28); Put("wooden-chair", tx - .45f, tz + .7f, front, 6); Put("wooden-chair", tx + .4f, tz - .72f, back, 6); if (full) { Put("wooden-chair", tx - .95f, tz, left, 6); }
                // Bedroom and bathroom behind.
                Bedroom((-il + bath) * .5f, true); Put("bathtub", il - .5f, -id + 1.1f, right + PI, 70); Put("toilet", bath + .55f, -id + .45f, back, 35); if (full) Put("bathroom-vanity", bath + 1.5f, -id + .35f, back, 30);
            }
            else { Bedroom((-il + bath) * .5f, true); Bedroom((bath + il) * .5f, false); Front((-il + side) * .5f, true); Front((side + il) * .5f, false); }

            void Bedroom(float x, bool big) { Put(big ? "double-bed" : "wooden-bed", x, -id + 1.1f, back, big ? 75 : 45); if (big) Put("wardrobe", Max(x - 1.9f, -il + .6f), -id + .4f, back, 80); Put("wooden-chair", x + 1.4f, cut - .6f, front, 6); if (full) Carpet(P(x, y + .012f, -id + 2.1f), new(2.2f, .015f, 1.3f), Face(0), deck < 0 ? -1 : Under(deck, P(x, y, -id + 2.1f))); }
            void Front(float x, bool big) { Put(big ? "double-bed" : "wooden-bed", x, id - 1.1f, front, big ? 75 : 45); Put("wardrobe", x + .3f, cut + .42f, back, 80); if (full) { Put("bookshelf", x - 1.1f, cut + .25f, back, 75); Put("armchair", x + 1.6f, id - .8f, front, 30); } }
        }
    }

    /// <summary>The sheet of flooring that carries a place upstairs.</summary>
    int Under(int first, Vector3 p)
    {
        int on = -1; float best = 1e9f; for (int i = first; i < Pieces.Count; i++) { if ((Stuff)Pieces.All[i].Look != Stuff.Floor || Pieces.All[i].Strength > 1e8f) continue; float e = Vector3.DistanceSquared(Pieces.All[i].At, p); if (e < best) (best, on) = (e, i); }
        return on;
    }

    void Carpet(Vector3 at, Vector3 size, Quaternion turn, int support = -1)
    {
        int i = Block(at, size, turn, Stuff.Drywall, 1500, support, new(Dice.In(.25f, .6f), Dice.In(.12f, .3f), Dice.In(.1f, .28f), 1), 500); Pieces.All[i].Inside = true;
    }

    /// <summary>The sales floor of a shop. u runs along the front, v goes back from it.</summary>
    void Stocked(Vector3 at, Vector3 x, Vector3 n, float width, float depth, int floors, int trade, int shell, float light)
    {
        var q = Axes(x, Vector3.UnitY); Vector3 P(float u, float back, float y = .09f) => at + x * u - n * back + Vector3.UnitY * y; Quaternion Face(float yaw) => q * Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw); const float left = PI / 2, right = -PI / 2;
        void Put(string name, float u, float back, float yaw, float mass) => Thing(name, P(u, back), Face(yaw), mass);
        void Table(float u, float back) { Put("marble-bistro-table", u, back, 0, 18); Put("bentwood-cafe-chair", u - .62f, back + .1f, left, 5); Put("bentwood-cafe-chair", u + .62f, back - .1f, right, 5); }
        int first = Pieces.Count; Skin(P(.3f, depth * .68f, .1f), x * (width - .6f), Vector3.UnitY * 3.5f, .09f, Stuff.Drywall, Papers[Dice.Pick(Papers.Length)], 1500, 260, (u, v) => !(v < 2.1f && Abs(u - width * .7f) < .55f), 1.3f, 3, 2); for (int i = first; i < Pieces.Count; i++) Pieces.All[i].Inside = true;
        // Plaster on the side walls, a ceiling, and lamps where there is power.
        int plaster = Pieces.Count; var paper = Papers[Dice.Pick(Papers.Length)]; float room = depth * .68f - .2f;
        Skin(P(.27f, .2f, .1f), -n * (room - .2f), Vector3.UnitY * 3.4f, .03f, Stuff.Drywall, paper, 1500, 260, null, 2.2f, 2, 1); Skin(P(width - .27f, room, .1f), n * (room - .2f), Vector3.UnitY * 3.4f, .03f, Stuff.Drywall, paper, 1500, 260, null, 2.2f, 2, 1);
        Skin(P(width - .27f, .2f, 3.5f), -x * (width - .54f), -n * (room - .2f), .03f, Stuff.Drywall, new(.95f, .95f, .92f, 1), 1500, 200, null, 2.2f, 2, 1, (_, _) => first); for (int i = plaster; i < Pieces.Count; i++) Pieces.All[i].Inside = true;
        if (light > 0) for (float u = width * .25f; u < width; u += width * .25f) for (float back = 1.6f; back < room; back += 2.6f) Lamp(P(u, back, 3.42f), q, new(.16f, .05f, 1.1f), new(1, .86f, .66f), -5);
        if (light > 0) Rooms.Add(P(width * .5f, .5f, 3.2f));
        switch (trade % 4)
        {
            case 0:
                for (float u = 1.6f; u < width - 1.2f; u += 2.3f) { Put("grocery-shelf-run", u, 3.0f, left, 210); Put("grocery-shelf-run", u, 5.8f, left, 210); }
                Put("checkout-counter", width * .5f, 1.6f, 0, 160); break;
            case 1:
                Put("tavern-bar-counter", width * .32f, 5.2f, 0, 180); Put("tavern-bar-counter", width * .32f + 3.1f, 5.2f, 0, 180); Put("back-bar-shelves", width * .32f, 7.4f, 0, 190); Put("back-bar-shelves", width * .32f + 3.1f, 7.4f, 0, 190);
                for (float u = 1.4f; u < width - 1; u += 1.9f) { Table(u, 1.5f); Table(u + .3f, 3.2f); } break;
            case 2:
                for (float u = 1.5f; u < width - 1; u += 2.1f) { Put("four-seat-restaurant-table", u, 1.8f, 0, 26); Put("wooden-chair", u - .3f, 1.1f, 0, 6); Put("wooden-chair", u + .3f, 2.5f, PI, 6); Put("wooden-chair", u - .3f, 2.5f, PI, 6); }
                Put("tavern-bar-counter", width * .35f, 5.4f, 0, 180); Put("refrigerator", width * .7f, 7.6f, 0, 85); Put("grocery-shelf-run", width - 1.1f, 5.6f, right, 210); break;
            default:
                for (float u = 1.2f; u < width - .8f; u += 1.5f) Put("armchair", u, 2.2f, u < width * .5f ? left : right, 30);
                for (float back = 1.4f; back < 7; back += 1.05f) { Put("bookshelf", .55f, back, left, 75); Put("bookshelf", width - .55f, back, right, 75); }
                Put("tavern-bar-counter", width * .5f, 4.8f, 0, 180); break;
        }
        // Rooms above the shop.
        for (int f = 1; f < floors; f++) { float y = 3.95f + (f - 1) * 3.3f; for (float u = 1.6f; u < width - 1; u += 3) { Up(Dice.Next() < .5f ? "double-bed" : "wooden-bed", u, 1.6f, PI, 60); Up(Dice.Next() < .5f ? "wardrobe" : "bookshelf", u + 1.2f, 4.4f, 0, 78); Up("armchair", u + .4f, 3.2f, 1, 30); } void Up(string name, float u, float back, float yaw, float mass) => Thing(name, P(u, back, y), Face(yaw), mass, Under(shell, P(u, back, y))); }
    }
}
