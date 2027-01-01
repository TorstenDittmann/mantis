using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Workshop
{
    // Approximate a thin oxide layer with three representative wavelengths in nm.
    // This modulates the enamel tint with angle. The highlights come from the HDR map.
    private static Vector4 Film(float incidence)
    {
        const float index = 1.48f;
        float opticalPath = 2 * index * 379 * Sqrt(1 - (1 - incidence * incidence) / (index * index));
        float Reflection(float wavelength) => .79f + .21f * Cos(Tau * opticalPath / wavelength);
        return new(Reflection(635), Reflection(525), Reflection(450), 1);
    }

    private static (Mesh[], Matrix4x4) Wing(bool fore)
    {
        var work = new Lathe();
        const int stations = 12, ribs = 6;
        var cool = Dye(fore ? 0x013153 : 0x1b1c63);
        var pale = Dye(fore ? 0x55ffe0 : 0x70c6ff);
        var edge = Dye(fore ? 0x1344b7 : 0xa22c87);

        // The transverse veins alternate in inclination. Their shared parametric
        // paths also define the edges of the slightly convex cloisonné panels.
        Vector3 Skin(float i, float j)
        {
            float u = i / stations, v = j / ribs;
            float across = 2 * v - 1;
            float t = u + .022f * Sin(PI * u) * (Cos(PI * j) + across * (fore ? .84f : -.82f));
            float sweep = Sin(t * PI);
            float width = .029f + Sqrt(Max(0, sweep)) * (fore ? .24f + .29f * t : .57f - .24f * t);
            float center = fore ? .83f * t + .21f * sweep : -1.086f * t - .27f * sweep;
            float chord = across + .12f * (1 - across * across) * Sin(5 * t);
            return new((fore ? 3.19f : 2.91f) * t, center + width * chord,
                .108f * sweep + width * (.19f * (1 - chord * chord) + .25f * chord * Cos(5.4f * t)));
        }

        for (int i = 0; i < stations; i++)
        for (int j = 0; j < ribs; j++)
        {
            bool frosted = (i + j * 2) % 5 == 0 || j == (fore ? 5 : 0);
            bool amber = i == 9 && j == (fore ? 5 : 0);
            Vector3 Panel(float u, float v) =>
                Skin(i + u, j + v) + Z * (.009f * Sin(PI * u) * Sin(PI * v));
            work.Grid(frosted ? Satin : Glaze, 6, 4, (u, v) =>
            {
                var du = Panel(u + .001f, v) - Panel(u - .001f, v);
                var dv = Panel(u, v + .001f) - Panel(u, v - .001f);
                float distance = Abs((j + v) / 3 - 1);
                float gleam = .418f + .40f * Cos((i + u) * .68f - j * .9f) + (frosted ? .18f : 0);
                var dye = Vector4.Lerp(Vector4.Lerp(cool, pale, gleam), edge, distance * distance);
                // Enamel pools darker beside the metal partitions. Restrict
                // the depth effect to the edges so the centre still catches light.
                float edgeDepth = Min(Min(u, 1 - u), Min(v, 1 - v));
                var pigment = amber ? Dye(0xff9445) : dye;
                float light = .53f + .47f * Min(1, edgeDepth * 4);
                return new(Panel(u, v), Vector3.Normalize(Vector3.Cross(du, dv)),
                    pigment * new Vector4(light, light, light, 1), default);
            });
        }

        for (int j = 0; j <= ribs; j++)
        {
            bool outer = j == 0 || j == ribs;
            float r = outer ? .023f : j == 3 ? .016f : .008f;
            for (int i = 0; i < stations * 2; i++)
                work.Tube(Brass, Skin(i * .5f, j), Skin((i + 1) * .5f, j), r, outer ? Gold : Honey, 7);
        }
        for (int i = 1; i < stations; i++)
        for (int j = 0; j < ribs; j++)
        {
            var a = Skin(i, j);
            var b = Skin(i, j + 1);
            work.Tube(Brass, a, b, .009f, Gold, 6);
            if (j == 3 && i % 2 == 0) work.Orb(Chrome, a, new(.029f), Silver, 8);
        }
        work.Orb(Brass, Skin(stations, 3), new(.058f, .049f, .038f), Gold);
        work.Tube(Steel, Vector3.Zero, Skin(2, 3), .046f, Blue);
        work.Orb(Brass, Drive.Radius * X, new(.076f), Gold);
        // Seat the jewel on the midrib, tangent to the local curve of the enamel.
        const float station = 9.2f;
        var span = Skin(station + .5f, 3) - Skin(station - .5f, 3);
        var chord = Skin(station, 4) - Skin(station, 2);
        var normal = Vector3.Normalize(Vector3.Cross(span, chord));
        var setting = Matrix4x4.CreateWorld(Skin(station, 3) + .026f * normal, -normal, chord);
        return (work.Finish(), setting);
    }
}
