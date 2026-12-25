using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>A paraffin lamp with a pump, 34 cm high: a nickel tank, a cage around the glass, a mantle that glows, and a cap with holes. It hangs from the top of its handle, which is the origin.</summary>
static class Lantern
{
    public static void Fire(string folder)
    {
        var kiln = new Kiln("lantern", [("lantern", -1, default)], [new("lantern", default, V(0, -.3f, 0), .02f)]); string[] on = ["lantern"];
        Vector3 Round(float a, float r, float y) => V(Cos(a) * r, y, -Sin(a) * r);
        void Turned(string part, string surface, int around, int along, float low, float high, (float, float)[] profile, Func<float, float, float>? more = null, float paint = .3f) { var body = Curve(profile); kiln.Add(part, surface, Sheet.Loft(around, along, (u, v) => { float y = Mix(low, high, v), a = u * Tau; return Round(a, MathF.Max(.0004f, body(y) + (more?.Invoke(y, a) ?? 0)), y); }, .6f, true), on, paint: (p, n) => paint); }
        // The tank with its rolled foot, and the gallery that the glass stands on.
        Turned("tank", "metal", 96, 90, -.338f, -.246f, [(-.338f, .0660f), (-.336f, .0715f), (-.332f, .0725f), (-.329f, .0700f), (-.324f, .0735f), (-.300f, .0760f), (-.284f, .0720f), (-.272f, .0560f), (-.266f, .0400f), (-.262f, .0300f), (-.258f, .0300f), (-.256f, .0520f), (-.2535f, .0545f), (-.250f, .0545f), (-.248f, .0520f), (-.246f, .0445f)]);
        // A cap in two steps with holes for the hot air, a rim like a brim, and a nut.
        Turned("cap", "metal", 144, 120, -.142f, -.066f, [(-.142f, .0440f), (-.1405f, .0600f), (-.1385f, .0615f), (-.1365f, .0600f), (-.134f, .0500f), (-.132f, .0480f), (-.108f, .0465f), (-.104f, .0480f), (-.102f, .0480f), (-.100f, .0380f), (-.098f, .0355f), (-.084f, .0330f), (-.079f, .0220f), (-.077f, .0080f), (-.074f, .0075f), (-.068f, .0070f), (-.066f, .0008f)],
            (y, a) => y is > -.128f and < -.112f ? -.0042f * Smooth(.35f, .75f, Cos(a * 14)) * Smooth(.008f, .0055f, Abs(y + .120f)) : 0);
        Turned("glass", "glass", 48, 14, -.247f, -.140f, [(-.247f, .0415f), (-.235f, .0440f), (-.195f, .0465f), (-.150f, .0440f), (-.140f, .0415f)]);
        // The mantle is a little sock of ash that glows, tied at its neck.
        Turned("mantle", "bulb", 28, 22, -.224f, -.166f, [(-.224f, .0010f), (-.221f, .0095f), (-.210f, .0165f), (-.192f, .0180f), (-.178f, .0130f), (-.170f, .0080f), (-.166f, .0085f)], (y, a) => .0005f * Cos(a * 9 + y * 90));
        Turned("stem", "metal", 20, 10, -.168f, -.138f, [(-.168f, .0070f), (-.160f, .0090f), (-.150f, .0060f), (-.138f, .0060f)]);
        // The cage: four wires, and a ring around the belly of the glass.
        Vector4[] Wire(int n, float thick, Func<float, Vector3> at) => [.. Enumerable.Range(0, n + 1).Select(i => new Vector4(at(i / (float)n), thick))];
        for (int k = 0; k < 4; k++) { float a = (k + .5f) * Tau / 4; kiln.Add($"wire{k}", "metal", Sheet.Rope(Wire(8, .0016f, t => Round(a, .0520f + .0040f * Sin(t * PI), Mix(-.251f, -.138f, t))), 8, 3), on, paint: (p, n) => .3f); }
        kiln.Add("belly", "metal", Sheet.Rope(Wire(40, .0013f, t => Round(t * Tau, .0552f, -.195f)), 8, 3), on, paint: (p, n) => .3f);
        // The handle, hooked into two ears of the cap, and flat where the hand is.
        kiln.Add("handle", "metal", Sheet.Rope(Wire(36, .0023f, t => { float a = PI * t; return V(-Cos(a) * .0600f, -.1385f + .1365f * Pow(MathF.Max(0, Sin(a)), .62f), 0); }), 10, 3), on, paint: (p, n) => .9f);
        // The pump, its knob, and the wheel of the valve.
        var pump = new Clay(); pump.Cone(V(.030f, -.300f, .062f), V(.036f, -.297f, .086f), .0085f, .0085f, .002f); pump.Cone(V(.036f, -.297f, .086f), V(.040f, -.295f, .100f), .0030f, .0030f, .001f); pump.Ball(V(.0415f, -.2945f, .106f), .0080f, .002f); kiln.Clay("pump", "metal", pump, .0010f, 1600, on, paint: (p, n) => .9f);
        var valve = new Clay(); valve.Cone(V(-.030f, -.262f, .040f), V(-.044f, -.262f, .062f), .0032f, .0032f, .001f); for (int i = 0; i < 5; i++) { float a = i * Tau / 5; valve.Ball(V(-.0455f, -.262f, .064f) + V(.0085f * Cos(a) * .85f, .0085f * Sin(a), .0085f * Cos(a) * .52f), .0050f, .003f); } kiln.Clay("valve", "metal", valve, .0009f, 1400, on, paint: (p, n) => .5f);
        kiln.Fire(folder);
    }
}
