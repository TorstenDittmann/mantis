using System.Numerics;
using MantisProject;
using static System.MathF;

/// <summary>Everything the great hall is built of.</summary>
static class Hall
{
    static readonly float[] Cuts = [.20f, .57f, .97f, 1.37f, .59f];
    static readonly float[] Shaft = [5200, 1500, 420], Fine = [22000, 6000, 1500], RibLevels = [5000, 1300, 340], ShellLevels = [5200, 1200, 260];

    public static void Carve(Yard yard)
    {
        float r = 1.06f, t = HallPlan.Drum; bool Ends(Vector3 p, Vector3 n, float tall) => (p.Y < .012f || p.Y > tall - .012f) && Abs(n.Y) > .8f;
        for (int i = 0; i < 5; i++)
            yard.Cut($"course{i}", HallStone.Course(i + 1, Cuts[i]), new(-.76f, 0, -.76f), new(.76f, t, .76f), .0075f, Shaft,
                around: s => [(s, Matrix4x4.CreateTranslation(0, t, 0)), (s, Matrix4x4.CreateTranslation(0, -t, 0))], bare: (p, n) => Ends(p, n, t));
        yard.Cut("base", HallStone.Base(1), new(-r, 0, -r), new(r, HallPlan.Base, r), .0085f, Fine, bare: (p, n) => Ends(p, n, HallPlan.Base));
        yard.Cut("capital", HallStone.Capital(1), new(-r, 0, -r), new(r, HallPlan.Capital, r), .0085f, Fine, bare: (p, n) => Ends(p, n, HallPlan.Capital));
        void Ribs(string name, HallVault.Rib kind, Bow bow, int runs, int stones, int kinds)
        {
            float length = bow.Sweep * bow.Radius / runs, half = bow.Sweep / runs / 2, wide = HallVault.Wide(kind), deep = HallVault.Deep(kind);
            for (int i = 0; i < kinds; i++) yard.Cut($"{name}{i}", HallVault.Run(kind, bow.Radius, length, stones, i + 3 * runs + (int)kind * 40), new(-bow.Radius * Sin(half), (bow.Radius - deep) * Cos(half), -wide), new(bow.Radius * Sin(half), bow.Radius + .08f, wide), .010f, RibLevels, far: .6f);
        }
        Ribs("nave_rib", HallVault.Rib.Slim, HallPlan.Nave.Diagonal, 5, 5, 2); Ribs("nave_arch", HallVault.Rib.Broad, HallPlan.Nave.Across, 5, 4, 2); Ribs("arcade", HallVault.Rib.Heavy, HallPlan.Nave.Along, 3, 5, 2);
        Ribs("aisle_rib", HallVault.Rib.Slim, HallPlan.Aisle.Diagonal, 3, 5, 2); Ribs("aisle_arch", HallVault.Rib.Slim, HallPlan.Aisle.Across, 3, 4, 1);
        Ribs("choir_rib", HallVault.Rib.Slim, HallPlan.Choir.Diagonal, 5, 6, 1); Ribs("choir_aisle_rib", HallVault.Rib.Slim, HallPlan.ChoirAisle.Diagonal, 3, 6, 1); Ribs("choir_arcade", HallVault.Rib.Heavy, HallPlan.Choir.Along, 3, 6, 1);
        yard.Cut("stilt_slim", HallVault.Run(HallVault.Rib.Slim, 0, 1.9f, 4, 90), new(-.44f, 0, -.19f), new(.07f, 1.9f, .19f), .010f, RibLevels); yard.Cut("stilt_heavy", HallVault.Run(HallVault.Rib.Heavy, 0, .5f, 1, 91), new(-.70f, 0, -.47f), new(.07f, .5f, .47f), .010f, RibLevels);
        yard.Cut("boss", HallVault.Boss(1), new(-.5f, -.75f, -.5f), new(.5f, .12f, .5f), .0085f, Fine);
        void Shells(string name, Vault vault, Vector2[] seeds, int seed)
        {
            for (int i = 0; i < seeds.Length; i++)
            {
                // A box around the part of the quarter that lies nearest to this seed.
                Vector3 low = new(99), high = new(-99); for (float x = 0; x <= vault.X; x += .1f) for (float z = 0; z <= vault.Z; z += .1f)
                {
                    float own = Vector2.Distance(new(x, z), seeds[i]); if (seeds.Any(o => Vector2.Distance(new(x, z), o) < own - .45f)) continue; float h = vault.Height(x, z); low = Vector3.Min(low, new(x, h, z)); high = Vector3.Max(high, new(x, h, z));
                }
                yard.Cut($"{name}{i}", HallVault.Shell(vault, seeds, i, seed + i), low - new Vector3(.05f, .1f, .05f), high + new Vector3(.05f, 1.1f, .05f), .0165f, ShellLevels, far: .5f, edge: .03f);
            }
        }
        Shells("nave_shell", HallPlan.Nave, HallPlan.Seeds["nave"], 20);
        Shells("aisle_shell", HallPlan.Aisle, HallPlan.Seeds["aisle"], 40);
        Shells("choir_shell", HallPlan.Choir, HallPlan.Seeds["choir"], 60);
        Shells("choir_aisle_shell", HallPlan.ChoirAisle, HallPlan.Seeds["choir_aisle"], 80);
        Wall(yard);
        yard.Pack("hall");
        if (yard.Looking && yard.Done.ContainsKey("wall_head") && yard.Done.ContainsKey("tracery"))
        {
            var bay = new List<(Solid, Matrix4x4)>(); foreach (string n in (string[])["wall_foot", "wall_sill", "wall_jamb", "wall_head"]) bay.Add((yard.Done[n][0], Matrix4x4.Identity)); bay.Add((yard.Done["tracery"][0], Matrix4x4.CreateTranslation(0, 0, -.6f)));
            Preview.Draw($"{yard.Shots}/bay.png", bay, new(3.5f, 5, 13), new(0, 8.4f, 0), 66, 800, 1200); Preview.Draw($"{yard.Shots}/dado.png", bay, new(1.6f, 1.9f, 3.0f), new(.2f, 2.1f, 0), 62); Preview.Draw($"{yard.Shots}/head.png", bay, new(1.6f, 11.0f, 4.2f), new(0, 13.0f, -.4f), 60);
        }
        else if (yard.Looking) { foreach (var (name, levels) in yard.Done) { var s = levels[0]; Vector3 low = s.At.Aggregate(Vector3.Min), high = s.At.Aggregate(Vector3.Max), c = (low + high) / 2; float size = Vector3.Distance(low, high); for (int k = 0; k < Math.Min(2, levels.Length); k++) Preview.Draw($"{yard.Shots}/{name}_{k}.png", [(levels[k], Matrix4x4.Identity)], c + Vector3.Normalize(new(.6f, .35f, .9f)) * size * 1.15f, c, 46); } }
    }

    static readonly float[] WallLevels = [26000, 6500, 1300], PlainLevels = [9000, 2400, 500];
    static void Wall(Yard yard)
    {
        bool Back(Vector3 p, Vector3 n) => p.Z < -.5f && n.Z < -.5f || Abs(p.X) > 3.99f && Abs(n.X) > .8f;
        yard.Cut("wall_foot", HallWall.Foot(1, 4, 5), new(-4, 0, -.56f), new(4, 4.2f, .45f), .0135f, WallLevels, hidden: Back);
        yard.Cut("wall_sill", HallWall.Face(2, 4, 4.2f, 7.98f, true), new(-4, 4.2f, -.9f), new(4, 7.98f, .12f), .0135f, PlainLevels, hidden: (p, n) => Back(p, n) && Abs(p.X) > 1.5f);
        yard.Cut("wall_jamb", HallWall.Face(3, 4, 7.98f, 11.76f, true), new(-4, 7.98f, -.9f), new(4, 11.76f, .12f), .0135f, PlainLevels, hidden: (p, n) => Back(p, n) && Abs(p.X) > 1.5f);
        yard.Cut("wall_head", HallWall.Face(4, 4, 11.76f, 17.64f, true), new(-4, 11.76f, -.9f), new(4, 17.64f, .12f), .0135f, [16000, 4200, 900], hidden: (p, n) => Back(p, n) && Abs(p.X) > 1.5f);
        yard.Cut("tracery", HallWall.Net(Tracery.Lancet, p => Tracery.Pointed(p, Tracery.Half + .04f, Tracery.Spring, Tracery.Bend), .105f, 1, 4.9f), new(-1.5f, 4.9f, -.12f), new(1.5f, 15.05f, .12f), .0095f, [20000, 5200, 1200], far: .4f);
        yard.Cut("wall_low", HallWall.Face(5, 4, 4.2f, 6.72f, false), new(-4, 4.2f, -.56f), new(4, 6.72f, .02f), .0135f, [4200, 1200, 300], hidden: Back);
        yard.Cut("wall_plain", HallWall.Face(6, 4, 8.4f, 12.18f, false), new(-4, 8.4f, -.56f), new(4, 12.18f, .02f), .0135f, [6000, 1700, 400], hidden: Back);
        yard.Cut("wall_door", HallWall.Door(7), new(0, 0, -1.1f), new(8, 8.4f, .16f), .0150f, WallLevels, hidden: (p, n) => p.Z < -.5f && n.Z < -.5f && p.X > 3.6f || p.X > 7.99f);
        yard.Cut("wall_eye", HallWall.Eye(8, 6.72f, 17.22f), new(0, 6.72f, -.9f), new(8, 17.22f, .09f), .0150f, WallLevels, hidden: (p, n) => p.Z < -.5f && n.Z < -.5f || p.X > 7.99f);
        yard.Cut("rose", HallWall.Net(Tracery.Wheel, p => p.Length() - Tracery.Rose - .04f, .15f, 2), new(-4.56f, -4.56f, -.17f), new(4.56f, 4.56f, .17f), .0125f, [42000, 11000, 2400], far: .5f);
        for (int i = 0; i < 4; i++) yard.Cut($"floor{i}", HallWall.Slabs(i + 1, i == 1), new(-2.01f, -.13f, -2.01f), new(2.01f, .02f, 2.01f), .0125f, [6500, 1600, 300], hidden: (p, n) => p.Y < -.05f);
        yard.Cut("dais", HallWall.Dais(1), new(0, 0, 0), new(6.05f, 1.22f, 8.05f), .0150f, [22000, 5600, 1200], hidden: (p, n) => p.Y < .01f || p.X < .01f && n.X < -.8f || p.Z < .01f && n.Z < -.8f);
    }

    /// <summary>What a pillar and a vault break into.</summary>
    public static void Rubble(Yard yard)
    {
        for (int i = 0; i < 2; i++) yard.Cut($"quarter{i}", HallStone.Quarter(i + 1), new(-.1f, 0, -.1f), new(.76f, HallPlan.Drum, .76f), .0115f, [2600, 800, 220]);
        for (int i = 0; i < 6; i++) yard.Cut($"shard{i}", HallStone.Shard(i + 1), new(-.42f), new(.42f), .0125f, [1500, 460, 120]);
        foreach (var (name, kind) in ((string, HallVault.Rib)[])[("bit_slim", HallVault.Rib.Slim), ("bit_broad", HallVault.Rib.Broad), ("bit_heavy", HallVault.Rib.Heavy)])
            yard.Cut(name, HallVault.Bit(kind, 7), new(-HallVault.Deep(kind), 0, -HallVault.Wide(kind)), new(.07f, .56f, HallVault.Wide(kind)), .0115f, [2000, 620, 170]);
        for (int i = 0; i < 3; i++) yard.Cut($"crumbs{i}_floor", HallStone.Crumbs(i + 1), new(-.80f, 0, -.80f), new(.80f, .11f, .80f), .0062f, [2800, 800], far: .12f, edge: .006f, hidden: (p, n) => p.Y < .001f);
        yard.Pack("rubble"); yard.Show();
    }
}
