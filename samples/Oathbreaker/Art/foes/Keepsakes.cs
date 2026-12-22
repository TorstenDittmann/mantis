using MantisProject;
using static System.Math;
using static Shaping;
using Vec = System.Numerics.Vector3;

/// <summary>
/// What a hundred winters hung on the brothers: arrows and the chain of the portcullis on Ilie, ice on Matei, burning candles on Toma.
/// All of it is laid on the finished plates, so this needs them first.
/// </summary>
static class Keepsakes
{
    /// <summary>Feels where the forged surface is.</summary>
    public sealed class Probe(string folder, params string[] models)
    {
        private readonly Baker.Tree _tree = Baker.Touch(folder, models);
        /// <summary>The first point that something meets on its way.</summary>
        public Vec? From(Vec at, Vec way) { way = Vec.Normalize(way); float d = _tree.Cast(at, way, 3); return d < 3 ? at + way * d : null; }
    }

    private static P Of(Vec p) => V(p.X, p.Y, p.Z);
    private static string N(double x) => Smith.N(x);
    /// <summary>Turn a thing that was made along the upright axis into a direction, and put it somewhere.</summary>
    private static string Along(Vec at, Vec way, double roll = 0)
    {
        way = Vec.Normalize(way); double tilt = Acos(Clamp(way.Y, -1, 1)) * 180 / PI, turn = Atan2(-way.Z, way.X) * 180 / PI; return $" | rot(0,0,{N(roll)}) | rot(0,{N(tilt)},{N(turn)}) | move({N(at.X)},{N(-at.Z)},{N(at.Y)})";
    }
    private static string Turned(int segments, params (double R, double Y)[] profile) => $"revolve([{string.Join(",", profile.Select(p => $"({N(p.R)},{N(p.Y)})"))}],segs={segments})";

    // ------------------------------------------------------------------ Ilie
    public static void Gate(Smith smith, Probe body)
    {
        // Arrows from the last siege. The first two broke when he fell on them.
        (Vec Aim, Vec Way, double Out, string Bone, string? Second)[] shots =
        [
            (new(.062f, 1.150f, .02f), new(.30f, .16f, 1), .44, "belly", "spine"), (new(-.070f, 1.330f, 0), new(-.22f, .28f, -1), .47, "chest", null), (new(.055f, 1.405f, -.02f), new(.30f, .42f, -1), .50, "chest", null),
            (new(-.040f, 1.235f, 0), new(.12f, .10f, -1), .13, "chest", "belly"), (new(.155f, 1.500f, -.01f), new(.55f, .62f, .55f), .43, "clavicle.L", null), (new(.100f, .800f, .01f), new(.42f, .22f, 1), .15, "thigh.L", null),
        ];
        int k = 0; foreach (var (aim, way, out_, bone, second) in shots)
        {
            var d = Vec.Normalize(way); var at = body.From(aim + d * .8f, -d) ?? aim + d * .15f; bool broken = out_ < .3; var root = at - d * .018f; double r = .0044, end = out_;
            smith.Add($"body_wood_arrow{k}", (broken ? Turned(9, (0, 0), (r, 0), (r, end - .012), (r * .8, end - .004), (r * .35, end + .010), (0, end + .012)) : Turned(9, (0, 0), (r, 0), (r, end - .006), (r * 1.25, end - .004), (r * 1.2, end + .006), (0, end + .006))) + Along(root, d), 40); smith.Bind($"body_wood_arrow{k}", bone, second, .5);
            if (!broken) for (int f = 0; f < 3; f++)
            {
                // Three vanes, and time has plucked them.
                double turn = f * 120 + k * 31; var side = Vec.Normalize(Vec.Cross(d, Vec.UnitY)); var up = Vec.Cross(side, d); var o = side * (float)Cos(turn * PI / 180) + up * (float)Sin(turn * PI / 180); int seed = k * 3 + f;
                smith.Plate($"body_feather_{k}{f}", 15, Rows.Even(4), (u, v) =>
                {
                    double t = u, high = .0115 * Smooth(0, .30, t) * (1 - .35 * Smooth(.8, 1, t)) * (.60 + .55 * Baker.Noise(new Vec((float)t * 9, seed, 3))); var p = root + d * (float)(end - .100 + .085 * t - .010 * v) + o * (float)(r * .7 + high * v + .0005); return Of(p);
                }, .0006); smith.Bind($"body_feather_{k}{f}", bone, second, .5);
            }
            k++;
        }
        // The chain of the portcullis goes over his right shoulder and around his left hip.
        var middle = new Vec(0, 1.285f, 0); var slant = Vec.Normalize(new Vec(-.46f, 1, 0)); var path = new List<(Vec At, Vec Out)>();
        for (int i = 0; i <= 720; i++) { float a = i * MathF.Tau / 720; var d = Vec.UnitZ * MathF.Cos(a) + slant * MathF.Sin(a); if (body.From(middle + d * .9f, -d) is { } p) path.Add((p, d)); }
        // It hangs taut between the high spots.
        for (int pass = 0; pass < 60; pass++) for (int i = 0; i < path.Count; i++) { var a = path[(i + path.Count - 6) % path.Count].At; var b = path[(i + 6) % path.Count].At; var m = (a + b) / 2; var (p, d) = path[i]; float more = Vec.Dot(m - p, d); if (more > 0) path[i] = (p + d * more * .5f, d); }
        double walked = 0, pitch = .0325, next = 0; int link = 0;
        for (int i = 0; i < path.Count; i++)
        {
            var (p, d) = path[i]; var q = path[(i + 1) % path.Count].At; double step = Vec.Distance(p, q);
            if (walked + step >= next)
            {
                var along = Vec.Normalize(path[(i + 4) % path.Count].At - path[(i + path.Count - 4) % path.Count].At); var flat = Vec.Normalize(d - along * Vec.Dot(d, along)); float lean = link % 2 == 0 ? .52f : -.75f; var face = flat * MathF.Cos(lean) + Vec.Cross(along, flat) * MathF.Sin(lean); Link(smith, link++, p + d * .0062f, along, face); next += pitch;
            }
            walked += step;
        }
        // The keys of the gate.
        var hip = body.From(new Vec(.60f, .945f, .06f), new Vec(-1, 0, -.02f)) ?? new Vec(.2f, .945f, .06f); hip += new Vec(.006f, 0, 0);
        smith.Add("steel_keyring", $"torus(0.036,0.0028,segs=26,rings=7)" + Along(hip + new Vec(.002f, -.020f, 0), new Vec(1, .15f, .1f)), 60); smith.Bind("steel_keyring", "hips");
        for (int i = 0; i < 3; i++)
        {
            float z = .018f * (i - 1), y = -.055f - .004f * Abs(i - 1), length = .085f + .014f * i; var top = hip + new Vec(.005f + .003f * i, y + .008f, z); var tip = top + new Vec(.004f, -length, z * .55f);
            smith.Add($"steel_key{i}", $"union([torus(0.0105,0.0026,segs=16,rings=6){Along(top, new Vec(1, .1f, .3f * (i - 1)))}, tube([({N(top.X)},{N(-top.Z)},{N(top.Y - .010)}),({N(tip.X)},{N(-tip.Z)},{N(tip.Y)})],r=0.0032), box(0.0036,0.0175,0.0140) | move({N(tip.X)},{N(-tip.Z - .009)},{N(tip.Y + .011)})])", 40); smith.Bind($"steel_key{i}", "hips");
        }
    }
    private static void Link(Smith smith, int k, Vec at, Vec along, Vec face)
    {
        // A ring that was pulled long. Its flat side looks along the face and its long axis lies along the chain.
        static (double X, double Y, double Z) Up(Vec v) => (v.X, -v.Z, v.Y); var f = Up(face); var l = Up(along); double tilt = Acos(Clamp(f.Z, -1, 1)), turn = Atan2(f.Y, f.X), roll = Atan2(-Sin(turn) * l.X + Cos(turn) * l.Y, Cos(turn) * Cos(tilt) * l.X + Sin(turn) * Cos(tilt) * l.Y - Sin(tilt) * l.Z);
        smith.Add($"steel_chain{k}", $"torus(0.0105,0.0034,segs=14,rings=6) | scale(1.62,1,1){Along(at, face, roll * 180 / PI)}", 60);
        string[] spine = ["hips", "spine", "belly", "chest"]; float[] high = [.95f, 1.08f, 1.20f, 1.34f]; int j = 0; while (j < 2 && at.Y > high[j + 1]) j++; smith.Bind($"steel_chain{k}", spine[j], spine[j + 1], Clamp((at.Y - high[j]) / (high[j + 1] - high[j]), 0, 1));
    }

    // ------------------------------------------------------------------ Matei
    private static void Icicle(Smith smith, string name, Vec at, Vec way, double length, double radius, string bone, int seed, string? second = null)
    {
        var random = new Random(seed); double a = random.NextDouble() * 9, b = .10 + .10 * random.NextDouble(); (double, double) Row(double t) => (Max(.0004, radius * Pow(1 - t, .72) * (1 + b * Sin(t * length * 620 + a)) + .0004), t * length);
        int rows = Max(5, (int)(length / .006)); smith.Add(name, Turned(length > .05 ? 9 : 7, [(0, -.004), (radius * .8, -.004), .. Enumerable.Range(0, rows).Select(i => Row((double)i / rows)), (0, length)]) + Along(at, way), 70); smith.Bind(name, bone, second ?? bone, second == null ? 0 : .5);
    }
    public static void Tower(Smith smith, Probe body, Func<double, Vec> brim)
    {
        var random = new Random(1476); int k = 0;
        // Around the brim, thick at the back and short over the eyes.
        for (double phi = 0; phi < Tau; phi += .045 + .15 * random.NextDouble() * random.NextDouble() + .030)
        {
            double back = .5 - .5 * Cos(phi), side = Abs(Sin(phi)); if (random.NextDouble() < .30 - .2 * back) continue; double length = (.012 + .030 * side + .062 * back) * (.35 + 1.0 * random.NextDouble());
            var at = brim(phi); Icicle(smith, $"body_ice_hat{k}", at, new((float)(random.NextDouble() - .5) * .09f, -1, (float)(random.NextDouble() - .5) * .09f), length, .0026 + .034 * length * (.7 + .6 * random.NextDouble()), "head", k); k++;
        }
        // His breath froze to the mail.
        for (int i = 0; i < 26; i++)
        {
            double x = (random.NextDouble() + random.NextDouble() - 1) * .066; if (body.From(new Vec((float)x, 1.668f - .040f * (float)random.NextDouble() - .9f * (float)(x * x) * 6, .6f), -Vec.UnitZ) is not { } at) continue; if (body.From(at + new Vec(0, -.03f, .5f), -Vec.UnitZ) is not { } low) continue;
            var way = Vec.Normalize(low - at); double length = (.022 + .062 * Max(0, 1 - Abs(x) / .05)) * (.45 + .9 * random.NextDouble()); Icicle(smith, $"body_ice_beard{i}", at + new Vec(0, 0, .0022f), way + new Vec(0, 0, .05f), length, .0030 + .0028 * random.NextDouble(), "head", 100 + i);
        }
        // Under the elbows, along the skirt of plates and from the cops of the knees.
        foreach (int s in (int[])[-1, 1])
        {
            string x = s > 0 ? "L" : "R";
            for (int i = 0; i < 4; i++) { var from = new Vec(s * (.195f + .016f * (i - 1.5f)), 1.05f, -.075f + .006f * i); if (body.From(from, Vec.UnitY) is { } at && at.Y < 1.23f) Icicle(smith, $"body_ice_arm{x}{i}", at, -Vec.UnitY, .018 + .040 * random.NextDouble(), .0036, $"couter.{x}", 200 + i + (s > 0 ? 10 : 0)); }
            for (int i = 0; i < 6; i++) { float a = -.9f + .36f * i; var from = new Vec(s * (.195f + .075f * MathF.Cos(a)), 1.30f, -.01f + .075f * MathF.Sin(a)); if (body.From(from, Vec.UnitY) is { } at && at.Y < 1.50f) Icicle(smith, $"body_ice_cop{x}{i}", at, -Vec.UnitY, .014 + .034 * random.NextDouble(), .0032, $"lame.{x}", 230 + i + (s > 0 ? 10 : 0)); }
        }
    }
    /// <summary>The halberd has stood in the wind with him.</summary>
    public static void Pole(Smith smith)
    {
        var random = new Random(7); for (int i = 0; i < 13; i++) { double z = i < 8 ? 1.03 + .055 * i : .55 + .09 * (i - 8), y = i < 8 ? -.10 : -.016; var p = new Vec(-.195f, (float)(.838 + y), (float)(-.01 + z)); Icicle(smith, $"body_ice_pole{i}", p, new Vec(0, -1, 0), .014 + .040 * random.NextDouble(), .0032, "sword", 300 + i); }
    }

    // ------------------------------------------------------------------ Toma
    private static void Candle(Smith smith, string name, Vec foot, double height, double radius, string bone, int seed, Vec lean = default)
    {
        // A pool at the foot, tongues of wax down the side, and a hollow where the flame has eaten itself in.
        var random = new Random(seed); double[] where = [.. Enumerable.Range(0, 5).Select(_ => random.NextDouble() * Tau)], deep = [.. Enumerable.Range(0, 5).Select(_ => .2 + .8 * random.NextDouble())]; double slope = (random.NextDouble() - .5) * .0045, turn = random.NextDouble() * Tau;
        var shape = new Curve((0, radius * 2.0), (.12, radius * 1.62), (.24, radius * 1.18), (.36, radius * 1.03), (.80, radius * .97), (.86, radius * .86), (.93, radius * .55), (1, .0026)); var rise = new Curve((0, -.013), (.12, -.001), (.24, .007), (.36, .015), (.80, height), (.86, height + .0004), (.93, height - .0034), (1, height - .0042));
        smith.Plate($"body_wax_{name}", 34, Rows.Even(30), (u, v) =>
        {
            double a = u * Tau * 33 / 34, r = shape.At(v), y = rise.At(v), run = 0; for (int i = 0; i < 5; i++) { double d = IEEERemainder(a - where[i], Tau) * radius, end = height * (1 - deep[i]); run = Max(run, Bell(d, .0042 + .0012 * Smooth(end + .01, end, y)) * Smooth(end - .004, end + .002, y) * (1 + .5 * Bell(y - end - .002, .004))); }
            r += (.0024 * run + .0016 * (Baker.Noise(new Vec((float)Cos(a) * 1.7f + seed, (float)Sin(a) * 1.7f, (float)y * 90)) - .5) * 2) * Smooth(.95, .82, v) + (v < .22 ? .006 * (Baker.Noise(new Vec((float)Cos(a) * 2 + seed, (float)Sin(a) * 2, 5)) - .3) * Smooth(.22, 0, v) : 0); y += slope * Cos(a - turn) * Smooth(.4, .8, v) * Smooth(1, .85, v);
            return V(foot.X + r * Sin(a) + lean.X * y, foot.Y + y, foot.Z + r * Cos(a) + lean.Z * y);
        }, .0005, closed: true);
        var top = foot + new Vec(lean.X * (float)height, (float)height - .005f, lean.Z * (float)height); smith.Add($"body_wick_{name}", $"tube([({N(top.X)},{N(-top.Z)},{N(top.Y)}),({N(top.X + .0006)},{N(-top.Z)},{N(top.Y + .008)}),({N(top.X + .0022)},{N(-top.Z + .0008)},{N(top.Y + .0135)})],r=0.0011)", 60);
        foreach (string part in (string[])[$"body_wax_{name}", $"body_wick_{name}"]) smith.Bind(part, bone);
    }
    public static void Office(Smith smith, Probe body)
    {
        // A crown of candles on the helmet, as if he were an altar himself.
        (double Turn, double R, double Height)[] crown = [(.42, .070, .046), (-.36, .072, .030), (1.02, .066, .072), (-1.00, .068, .058), (1.62, .062, .034), (-1.66, .064, .080), (2.30, .066, .060), (-2.36, .064, .040), (2.95, .078, .052), (0.02, .040, .066)];
        int k = 0; foreach (var (turn, r, height) in crown) { var from = new Vec((float)(r * Sin(turn)), 2.3f, (float)(.004 + r * 1.15 * Cos(turn))); if (body.From(from, -Vec.UnitY) is { } at) Candle(smith, $"crown{k}", at, height, .0098 + .0022 * (k * 7 % 5) / 4, "head", 40 + k, new((float)(.05 * Sin(turn)), 0, (float)(.05 * Cos(turn)))); k++; }
        (float X, float Z, double Height)[] shoulder = [(.185f, .030f, .040), (.215f, -.022f, .062), (.176f, -.050f, .028), (.240f, .018f, .022)];
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < shoulder.Length; i++) { if (s < 0 && i == 1) continue; var (x, z, height) = shoulder[i]; if (body.From(new Vec(s * x, 1.9f, z), -Vec.UnitY) is { } at) Candle(smith, $"{(s > 0 ? 'l' : 'r')}{i}", at, height * (s < 0 ? 1.25 : 1), .0100 + .0008 * i, s > 0 ? "cop.L" : "cop.R", 60 + i + (s > 0 ? 10 : 0)); }
    }
}
