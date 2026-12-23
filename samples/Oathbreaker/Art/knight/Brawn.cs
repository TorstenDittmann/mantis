using MantisProject;
using Vec = System.Numerics.Vector3;
using static System.MathF;

/// <summary>
/// The knight's own build. His armour is forged over the shared anatomy, and then steel and flesh grow together: a deep chest and a broad back over
/// a waist that stays narrow, a thick neck, heavy arms and thighs. Everything around one limb grows by the same share at the same height, so plates
/// that lie on each other still do. No bone moves. <see cref="Kind.Broad"/> sets his shoulders wider, so that the arms hang free of the chest.
/// </summary>
static class Brawn
{
    /// <summary>A share that runs smoothly through its marks from low to high.</summary>
    static float Run(float y, params ReadOnlySpan<(float Y, float Share)> marks)
    {
        if (y <= marks[0].Y) return marks[0].Share;
        for (int i = 1; i < marks.Length; i++) if (y < marks[i].Y) return float.Lerp(marks[i - 1].Share, marks[i].Share, Turn.Smooth(marks[i - 1].Y, marks[i].Y, y));
        return marks[^1].Share;
    }

    static Vec Trunk(Vec p)
    {
        float wide = Run(p.Y, (.90f, 1.13f), (1.09f, 1.09f), (1.34f, 1.28f), (1.47f, 1.27f), (1.56f, 1.15f), (1.64f, 1.06f), (1.71f, 1));
        float deep = p.Z > -.008f ? Run(p.Y, (.90f, 1.12f), (1.09f, 1.09f), (1.36f, 1.25f), (1.48f, 1.17f), (1.56f, 1.12f), (1.64f, 1.05f), (1.71f, 1)) : Run(p.Y, (.90f, 1.12f), (1.09f, 1.09f), (1.38f, 1.22f), (1.50f, 1.20f), (1.56f, 1.14f), (1.64f, 1.06f), (1.71f, 1));
        return new(p.X * wide, p.Y, -.008f + (p.Z + .008f) * deep);
    }
    // The left side of the body. Points on the right are mirrored before they get here.
    static Vec Shoulder(Vec p) { var joint = Rig.At(Rig.ArmL); return joint + (p - joint) * new Vec(1.34f, 1.15f, 1.34f); }
    static Vec Arm(Vec p)
    {
        float share = Run(p.Y, (.89f, 1.09f), (.96f, 1.18f), (1.10f, 1.33f), (1.195f, 1.25f), (1.30f, 1.36f), (1.42f, 1.34f)); return new(.195f + (p.X - .195f) * share, p.Y, -.01f + (p.Z + .01f) * share);
    }
    static Vec Leg(Vec p)
    {
        float share = Run(p.Y, (.05f, 1.09f), (.14f, 1.12f), (.33f, 1.32f), (.50f, 1.22f), (.72f, 1.30f), (.95f, 1.24f));
        // Between the thighs there is no room.
        float x = p.X - .100f; return new(.100f + x * (x > 0 ? share : 1 + (share - 1) * .35f), p.Y, p.Z * share);
    }
    static Vec Board(Vec p, bool strap)
    {
        // The board stands farther off the thicker arm, and its straps are longer.
        var at = Rig.At(Rig.Shield); p -= at; return at + new Vec(p.X, strap ? p.Y * 1.30f : p.Y, p.Z < 0 ? p.Z * 1.32f : p.Z + .020f * Math.Clamp(p.Z / .05f, 0, 1));
    }

    static Func<Vec, Vec> Way(string part, string bone)
    {
        if (part.StartsWith("body_")) return part.Contains("_arm") ? Arm : part.Contains("_leg") ? Leg : Trunk;
        return bone switch
        {
            "sword" => p => p, "shield" => p => Board(p, part.Contains("strap")), "clavicle.L" or "cop.L" or "lame.L" => Shoulder, "arm.L" or "couter.L" or "forearm.L" or "cubit.L" or "hand.L" => Arm,
            "tasset.L" or "thigh.L" or "knee.L" or "shin.L" or "foot.L" or "toe.L" => Leg, _ => Trunk,
        };
    }

    /// <summary>All parts of the suit and the body in it, grown.</summary>
    public static List<Baker.Part> Grow(List<Baker.Part> parts, Smith smith) => [.. parts.Select(part =>
    {
        bool right = part.Name.EndsWith(".R"); string left = right ? part.Name[..^1] + "L" : part.Name; var way = Way(left, smith.Bones.TryGetValue(left, out var bones) ? bones.First : ""); var mirror = new Vec(right ? -1 : 1, 1, 1);
        Vec At(Vec p) => way(p * mirror) * mirror;
        var position = new Vec[part.Position.Length]; var normal = new Vec[position.Length];
        Parallel.For(0, position.Length, i =>
        {
            // A normal turns with the two directions that lie in the surface.
            var p = part.Position[i]; var n = part.Normal[i]; var a = Vec.Normalize(Vec.Cross(n, Abs(n.Y) < .8f ? Vec.UnitY : Vec.UnitX)); var b = Vec.Cross(n, a); const float e = .0005f;
            position[i] = At(p); normal[i] = Vec.Normalize(Vec.Cross(At(p + a * e) - At(p - a * e), At(p + b * e) - At(p - b * e)));
        });
        return part with { Position = position, Normal = normal };
    })];

    /// <summary>Lettering is measured along its strips, so the strips grow with the plates that they lie on.</summary>
    public static void Bands(Smith smith)
    {
        foreach (string name in smith.Bands.Keys.ToArray())
        {
            var shape = smith.Bands[name]; var way = Way(name, smith.Bones[name].First);
            smith.Bands[name] = (u, v) => { var p = shape(u, v); var q = way(new((float)p.X, (float)p.Z, (float)-p.Y)); return Shaping.V(q.X, q.Y, q.Z); };
        }
    }
}
