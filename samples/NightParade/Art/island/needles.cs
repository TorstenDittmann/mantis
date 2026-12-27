using System.Numerics;
using static System.MathF;

/// <summary>
/// The sheet of a black pine by the sea: four sprays, seen from above. A short twig forks, and every end of it carries a brush of long needles in pairs that point forward and up.
/// </summary>
static class Needles
{
    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    public static void Write(string path)
    {
        var sheet = new Sheet(2048, 2, false); for (int k = 0; k < 4; k++) Spray(sheet, new(.5f + k % 2, .965f + k / 2), 11 + k * 7); // Each square is one unit wide, and a little more than a metre in the world.
        Console.WriteLine($"{sheet.Count} strokes"); sheet.Draw(); sheet.Write(path);
    }

    private static void Spray(Sheet sheet, Vector2 root, int seed)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); Vector3 wood = Matter.Hex(0x4a3a30);
        void Twig(Vector2 at, float turn, float length, float r, float z, int depth)
        {
            int joints = 5; float bend = (R() - .5f) * .7f;
            for (int j = 0; j < joints; j++)
            {
                float t = (j + 1f) / joints; var next = at + Turned(new(0, -1), turn) * (length / joints); sheet.Add(new(new(at, z), new(next, z + .004f), r * (1 - .5f * (t - .2f)), r * (1 - .5f * t), wood, wood * 1.25f) { Rough = .85f }); at = next; z += .004f; turn += bend / joints;
                if (depth < 2 && j is 1 or 2 or 3) foreach (int side in (int[])[-1, 1]) if (R() < (depth == 0 ? .95f : depth == 1 ? .42f : 0)) Twig(at, turn + side * (.55f + .5f * R()), length * (.62f - .08f * j) * (.75f + .4f * R()), r * .62f, z + (R() - .5f) * .03f, depth + 1);
                // The needles of the last year still sit along the wood, fewer and shorter.
                if (depth > 0) Brush(at, turn, .042f, 7, z, .72f);
            }
            Brush(at, turn, .105f, 34, z + .01f, 1);
        }
        void Brush(Vector2 at, float turn, float size, int many, float z, float light)
        {
            for (int k = 0; k < many; k++)
            {
                // Two needles come out of one sheath. Most of them look ahead, and those in the middle stand up and look short from here.
                float a = (R() + R() + R() - 1.5f) * 1.7f, up = R(), l = size * (.62f + .5f * R()) * (1 - .45f * up * up), tone = light * (.52f + .55f * R()) * (.72f + .36f * up); var way = Turned(new(0, -1), turn + a); var from = at + way * size * .05f; float high = z + .05f * up; var color = Vector3.Lerp(new(.56f, .60f, .54f), new(.70f, .66f, .46f), .35f * R()) * tone;
                foreach (int side in (int[])[-1, 1]) { var mid = from + Turned(way, side * .035f) * l * .55f; var tip = from + Turned(way, side * (.05f + .05f * R())) * l; sheet.Add(new(new(from, high - .01f), new(mid, high), .00125f, .00135f, color * .82f, color) { Flat = .8f, Thin = .6f, Rough = .42f }); sheet.Add(new(new(mid, high), new(tip, high + .004f), .00135f, .0005f, color, color * 1.22f) { Flat = .8f, Thin = .75f, Rough = .42f }); }
            }
            // A pale bud stands in the middle.
            if (light >= 1) sheet.Add(new(new(at, z + .05f), new(at + Turned(new(0, -1), turn) * .016f, z + .056f), .0032f, .0012f, new(.62f, .55f, .42f), new(.74f, .68f, .56f)) { Rough = .7f });
        }
        Twig(root, (R() - .5f) * .1f, .66f, .0085f, .06f, 0);
    }
}
