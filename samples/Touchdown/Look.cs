namespace MantisProject;

/// <summary>What a piece is made of: the scans on its front and on its other sides, and how the weather has treated it.</summary>
public enum Stuff
{
    Brick, Buff, PaintedBrick, Siding, Clapboard, Roof, Lumber, Trim, Drywall, Plywood, Concrete, Corrugated, Tank, Steel, Car, Glass, Shop, Floor, Dark, Timber, Sign, Board, Neon, Lamp, Thing, Clear
}

/// <summary>Materials, and one instance buffer for every mesh and material that the pieces of a set use.</summary>
public sealed class Look
{
    static readonly Dictionary<string, Atlas> Scans = [];
    static readonly Lock Gate = new();
    static Atlas Scan(string name) { lock (Gate) return Scans.TryGetValue(name, out var a) ? a : Scans[name] = Sky.Picture("scans/" + name + ".jpg"); }

    /// <summary>Decode every scan at once instead of one after another.</summary>
    public static void Load(IEnumerable<string> names) => Parallel.ForEach(names, n => { var a = Sky.Picture("scans/" + n + ".jpg"); lock (Gate) Scans.TryAdd(n, a); });

    public static TextureMap Map(string name) => new(Scan(name), Anisotropy: 8);

    readonly Assets _assets = Assets.Load(typeof(Look).Assembly);
    readonly Dictionary<Stuff, ShaderMaterial> _made = [];

    public ShaderMaterial Of(Stuff stuff)
    {
        if (_made.TryGetValue(stuff, out var done)) return done;
        // front, tint, metres per picture; back, tint, metres; roughness, metal, relief, turned; grime, worn edges, soak, glow
        ShaderMaterial Make(string a, Vector3 ta, float ma, string b, Vector3 tb, float mb, Vector4 traits, Vector4 wear) =>
            _assets.Surface("solid").CreateMaterial(new PbrMaterial(Vector4.One, traits.Y, 1))
                .With("skina", new Vector4(ta, ma)).With("skinb", new Vector4(tb, mb)).With("traits", traits).With("wear", wear)
                .With("fronts", Map(a)).With("frontn", Map(a + "-n")).With("backs", Map(b)).With("backn", Map(b + "-n"));
        var one = Vector3.One; var pine = new Vector3(1.05f, .92f, .74f);
        return _made[stuff] = stuff switch
        {
            Stuff.Brick => Make("brick", new(1.35f, 1.12f, 1.0f), 1.25f, "debris", new(.8f, .55f, .45f), 1.2f, new(1.15f, 0, 1.2f, 0), new(1, .2f, .8f, 0)),
            Stuff.Buff => Make("brickb", new(.95f, .87f, .78f), 1.9f, "debris", new(.8f, .66f, .55f), 1.2f, new(1, 0, 1.2f, 0), new(1, .2f, .8f, 0)),
            Stuff.PaintedBrick => Make("brickb", new(1.15f, 1.2f, 1.2f), 1.9f, "debris", new(.8f, .66f, .55f), 1.2f, new(.8f, 0, 1, 2), new(1.2f, .5f, .6f, 0)),
            Stuff.Siding => Make("siding", new(1.25f, 1.3f, 1.36f), 3.1f, "plywood", pine, 1.2f, new(1, 0, 1.6f, 1), new(.5f, .3f, .4f, 0)),
            Stuff.Clapboard => Make("siding", new(1.2f, 1.25f, 1.3f), 3.9f, "planks", pine, 1.8f, new(1, 0, 1.8f, 1), new(.8f, .5f, .5f, 0)),
            Stuff.Roof => Make("roof", new(.55f, .53f, .52f), 2.1f, "plywood", pine, 1.2f, new(.95f, 0, 1.3f, 0), new(.7f, .3f, .9f, 0)),
            Stuff.Lumber => Make("plywood", new(1.35f, 1.2f, .95f), .5f, "plywood", new(1.35f, 1.2f, .95f), .5f, new(1, 0, 1, 1), new(.35f, 0, .8f, 0)),
            Stuff.Trim => Make("siding", new(1.15f, 1.18f, 1.2f), 5, "siding", new(1.15f, 1.18f, 1.2f), 5, new(.9f, 0, .2f, 0), new(.4f, .6f, .35f, 0)),
            Stuff.Drywall => Make("concrete", new(1.75f, 1.8f, 1.85f), 3, "plywood", new(1.1f, 1.1f, 1), 1.4f, new(1.1f, 0, .4f, 0), new(.5f, .2f, .7f, 0)),
            Stuff.Plywood => Make("plywood", pine, 1.2f, "plywood", pine, 1.2f, new(1, 0, 1, 0), new(.5f, .2f, .8f, 0)),
            Stuff.Concrete => Make("concrete", new(1.15f, 1.16f, 1.16f), 2.5f, "debris", new(.9f, .9f, .9f), 1.6f, new(1, 0, 1, 0), new(1.2f, .3f, .9f, 0)),
            Stuff.Corrugated => Make("corrugated", one, 1.8f, "corrugated", new(.8f, .8f, .8f), 1.8f, new(.9f, .6f, 1.4f, 0), new(1, .3f, .3f, 0)),
            Stuff.Tank => Make("concrete", new(1.75f, 1.9f, 1.95f), 4, "metal", new(.45f, .4f, .4f), 2, new(.62f, 0, .25f, 3), new(1, .42f, .3f, 0)),
            Stuff.Steel => Make("paint", new(.75f, .78f, .8f), 1.6f, "paint", new(.75f, .78f, .8f), 1.6f, new(.8f, .35f, .8f, 0), new(1, .3f, .3f, 0)),
            Stuff.Car => Make("profile", new(1.05f, 1.1f, 1.1f), 2, "corrugated", new(.55f, .45f, .4f), 1.8f, new(1.1f, .0f, 1.6f, 3), new(1.6f, .9f, .3f, 0)),
            Stuff.Floor => Make("planks", new(.55f, .5f, .45f), 1.8f, "planks", new(.55f, .5f, .45f), 1.8f, new(.8f, 0, 1, 0), new(.6f, .1f, .5f, 0)),
            Stuff.Timber => Make("lumber", new(.8f, .72f, .62f), .8f, "lumber", new(.8f, .72f, .62f), .8f, new(1.2f, 0, 1.2f, 0), new(.8f, .2f, .9f, 0)),
            Stuff.Board => Make("planks", new(.8f, .74f, .66f), 1.8f, "planks", new(.8f, .74f, .66f), 1.8f, new(1, 0, 1, 0), new(.9f, .2f, .8f, 0)),
            Stuff.Dark => Make("concrete", new(.16f, .16f, .17f), 2, "concrete", new(.16f, .16f, .17f), 2, new(.7f, 0, .3f, 0), new(.4f, .2f, .3f, 0)),
            Stuff.Glass => Pane(new(3.2f, 2.8f, 4, .25f)),
            Stuff.Shop => Pane(new(4.2f, 3.4f, 6, 1)),
            Stuff.Clear => _assets.Surface("clear").CreateMaterial(new PbrMaterial(new(.012f, .015f, .017f, 1), 0, .08f)),
            Stuff.Sign => Signs(0),
            Stuff.Neon => Signs(1),
            Stuff.Lamp => _assets.Surface("lamp").CreateMaterial(new PbrMaterial(new(.05f, .05f, .05f, 1), 0, .3f)),
            _ => throw new ArgumentOutOfRangeException(nameof(stuff))
        };
        ShaderMaterial Pane(Vector4 room) => _assets.Surface("pane").CreateMaterial(new PbrMaterial(new(.012f, .015f, .017f, 1), 0, .05f)).With("room", room).With("goods", Map("goods"));
        ShaderMaterial Signs(float glow) => _assets.Surface("sign").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f)).With("sort", new Vector4(glow, 0, 0, 0)).With("letters", Map("signs")).With("tubes", Map("signs-glow"));
    }

    public ShaderMaterial Land(string a, float ma, Vector3 ta, string b, float mb, Vector3 tb, Vector4 kind) =>
        _assets.Surface("land").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)).With("skina", new Vector4(ta, ma)).With("skinb", new Vector4(tb, mb)).With("sort", kind)
            .With("fronts", Map(a)).With("frontn", Map(a + "-n")).With("backs", Map(b)).With("backn", Map(b + "-n"));

    public ShaderMaterial Named(string surface, PbrMaterial factors, MaterialState? state = null) => state == null ? _assets.Surface(surface).CreateMaterial(factors) : _assets.Surface(surface).CreateMaterial(factors, state.Value);
}

/// <summary>The meshes of a set with their instances. A slot is one placed piece.</summary>
public sealed class Stock(Look look)
{
    sealed class Kind { public required Mesh Mesh; public RenderPass Passes = RenderPass.Both; public readonly List<Instance> First = []; public readonly List<Vector4> Data = []; public DynamicInstances? Live; public Vector4[]? Fixed; }
    readonly List<Kind> _heaps = [];
    readonly Dictionary<(object, Stuff), int> _index = [];

    public int Heap((Vertex[] V, uint[] I) form, Stuff stuff)
    {
        if (_index.TryGetValue((form.V, stuff), out int at)) return at;
        var mesh = new Mesh(form.V, form.I) { Shading = look.Of(stuff) }; if (stuff == Stuff.Clear) mesh = new(form.V, form.I) { Shading = mesh.Shading, Maps = new SurfaceMaps(Alpha: AlphaMode.Blend, DoubleSided: true), Uv1 = new Vector2[form.V.Length] };
        _heaps.Add(new() { Mesh = mesh, Passes = stuff == Stuff.Clear ? RenderPass.Transparent : RenderPass.Both });
        return _index[(form.V, stuff)] = _heaps.Count - 1;
    }

    public int Heap(Mesh mesh)
    {
        if (_index.TryGetValue((mesh, Stuff.Thing), out int at)) return at;
        _heaps.Add(new() { Mesh = mesh }); return _index[(mesh, Stuff.Thing)] = _heaps.Count - 1;
    }

    public int Put(int heap, Matrix4x4 model, Vector4 tint, Vector4 data)
    {
        var h = _heaps[heap]; h.First.Add(new(model, tint)); h.Data.Add(data); return h.First.Count - 1;
    }

    public void Freeze() { foreach (var h in _heaps) if (h.First.Count > 0) { h.Live = new(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(h.First)); h.Fixed = [.. h.Data]; } }
    /// <summary>Move a piece. A sheet of metal also has a bend, which its colour carries as a negative alpha.</summary>
    public void Set(int heap, int slot, in Matrix4x4 model, float curl = 0) { var live = _heaps[heap].Live!; var old = live[slot]; live[slot] = curl > 0 ? new(model, old.Color with { W = -curl }) : old with { Model = model }; }
    public void Draw(Scene scene) { foreach (var h in _heaps) if (h.Live != null) scene.Batches.Add(h.Live.Bind(h.Mesh, h.Passes) with { Data = h.Fixed }); }
    public int Heaps => _heaps.Count;
}
