using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // The front lip, barrel and spokes share a finish. Bake the shadow
    // inside the rim into the colour, leaving the polished faces exposed.
    static readonly Vector4 ForgedGold = new(.76f, .49f, .176f, 1);
    static Mesh WheelFinish(ModelPrimitive part)
    {
        var mesh = part.Mesh;
        var mat = mesh.Material!.Value;
        mat = part.MaterialName switch
        {
            "Forged" => mat with { BaseColor = ForgedGold, Metallic = .72f, Roughness = .285f, NormalScale = .14f },
            "Rubber" => mat with { BaseColor = new(.026f, .025f, .024f, 1), Roughness = .69f, NormalScale = .48f },
            "Steel" => mat with { Roughness = .285f, NormalScale = .15f },
            _ => mat
        };
        var vertices = mesh.Vertices;
        if (part.MeshName is "Rim" or "Spokes" or "Tyre" or "Disc")
        {
            vertices = [.. vertices];
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                float depth = Math.Clamp((v.Position.Y - .042f) / .092f, 0, 1);
                float shade = part.MeshName switch
                {
                    "Tyre" => .61f + .39f * Abs(v.Normal.Y),
                    "Disc" => .58f,
                    _ => .27f + .73f * depth
                };
                vertices[i] = v with { Color = v.Color * new Vector4(shade, shade, shade, 1) };
            }
        }
        return new(vertices, mesh.Indices) { Surface = mesh.Surface, Material = mat, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
    }

    static void FinishPanel(ModelPrimitive part, bool gt, List<Vertex> vertices, List<uint> indices, List<Vector2> uv)
    {
        if (part.MaterialName == "Smoke")
        {
            // The upper tinted band and the laminated edge are darker than
            // the central pane. Leave the cage and helmet silhouettes visible.
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                float t = (v.Position.Y - (gt ? .93f : .98f)) / (gt ? .42f : .48f);
                float edge = Math.Clamp(Max(.09f - t, t - .78f) * 6, 0, 1);
                float tint = 1 - edge * .62f;
                vertices[i] = v with { Color = new(tint, tint, tint, .92f + .52f * edge) };
            }
        }
        if (part.MeshName is "Body" or "Hull" or "Flares" or "Fenders")
        {
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                float rocker = Math.Clamp((.63f - v.Position.Y) * 2.5f, 0, 1);
                float shade = (1 - .42f * rocker) * (1 - .35f * Max(0, -v.Normal.Y));
                vertices[i] = v with { Color = new(shade, shade, shade, 1) };
            }
        }
        if (part.MeshName is not ("PlateFix" or "GlassRail" or "Plate" or "Tow")) return;

        // Append thin features to the matching Sculta finish before the body
        // is grouped. They share the body's deformation and draw calls.
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector4 tint)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outward) < 0) { (a, b, c, d) = (d, c, b, a); n = -n; }
            n = Vector3.Normalize(n);
            uint first = (uint)vertices.Count;
            vertices.Add(new(a, n, tint, default));
            vertices.Add(new(b, n, tint, Vector2.UnitX));
            vertices.Add(new(c, n, tint, Vector2.One));
            vertices.Add(new(d, n, tint, Vector2.UnitY));
            uv.AddRange([default, Vector2.UnitX, Vector2.One, Vector2.UnitY]);
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        void Rear(float x, float y, float z, float width, float height, Vector4 tint)
        {
            float a = x - width * .5f, b = x + width * .5f, bottom = y - height * .5f, top = y + height * .5f;
            Face(new(a, bottom, z), new(b, bottom, z), new(b, top, z), new(a, top, z), Vector3.UnitZ, tint);
        }
        void Ring(float x, float y, float z, float inner, float outer, float lip, int facets, Vector4 tint)
        {
            float facing = Sign(z);
            Vector3 P(float a, float r, float offset) => new(x + Cos(a) * r, y + Sin(a) * r, z + facing * offset);
            for (int i = 0; i < facets; i++)
            {
                float a = Tau * i / facets, b = Tau * (i + 1) / facets;
                Face(P(a, inner, 0), P(a, outer, lip), P(b, outer, lip), P(b, inner, 0), Vector3.UnitZ * facing, tint);
            }
        }

        Vector4 graphite = new(.18f, .19f, .21f, 1), nickel = new(1.7f, 1.8f, 1.9f, 1);
        for (int side = -1; side <= 1; side += 2)
        {
            // Flat side of the laminated door screen, sampled from the two
            // different lofts. A sliding vent runs between the guide rails.
            Vector3 Pane(float y, float z, float offset = 0)
            {
                float h = y - (gt ? 1 : 1.04f);
                float x = gt ? .787f - .20f * h - .4f * h * h : .828f - .191f * h - .126f * h * h;
                return new(side * (x + .005f + offset), y, z);
            }
            void Side(float y, float z, float w, float h, Vector4 tone, float offset = 0) =>
                Face(Pane(y, z, offset), Pane(y, z + w, offset), Pane(y + h, z + w, offset),
                    Pane(y + h, z, offset), side * Vector3.UnitX, tone);
            float bottom = gt ? 1.028f : 1.07f;
            float top = bottom + (gt ? .143f : .174f);
            float start = gt ? .063f : -.234f;
            if (part.MeshName == "GlassRail")
            {
                Side(bottom, start, .46f, .013f, graphite);
                Side(top, start, .46f, .013f, graphite);
                Side(bottom, start, .01f, top - bottom, graphite);
                Side(bottom, start + .278f, .009f, top - bottom, graphite);
                Side(bottom + .044f, start + .228f, .034f, .065f, Vector4.One, .006f);
                // Thin outer aperture seal and trim above the side window.
                float cap = gt ? 1.328f : 1.419f;
                Side(cap, gt ? .245f : -.036f, gt ? .48f : 1.08f, .024f, graphite);
                // Dividers separate the individual light cells in the stop
                // ribbon. The unmasked red surface still uses the brake input.
                if (!gt)
                {
                    for (int i = 0; i < 10; i++)
                        Rear(side * (.332f + .034f * i), .806f, 2.020f, .004f, .031f, graphite);
                    for (int i = 0; i < 7; i++)
                        Rear(side * (.424f + .034f * i), .699f, 2.017f, .004f, .016f, graphite);
                }
                else
                    Ring(side * .455f, .687f, 2.225f, .047f, .053f, .003f, 24, graphite);
                // The dark inner wall meets the rolled exhaust lip.
                float tip = gt ? .614f : .56f;
                Ring(side * tip, gt ? .252f : .261f, gt ? 2.19f : 2.085f,
                    gt ? .037f : .047f, gt ? .055f : .067f, .018f, 24, graphite);
            }
            if (part.MeshName == "PlateFix")
            {
                for (int j = 0; j < 2; j++)
                {
                    float y = (j == 0 ? bottom : top) + .004f;
                    Side(y, start, .46f, .0045f, nickel, .003f);
                    for (int i = 0; i < 4; i++)
                        Side(y - .002f, start + .013f + .142f * i, .009f, .009f, nickel, .005f);
                }
                float tip = gt ? .614f : .56f;
                Ring(side * tip, gt ? .252f : .261f, gt ? 2.209f : 2.104f,
                    gt ? .053f : .065f, gt ? .063f : .076f, -.005f, 32, nickel);
                if (gt)
                {
                    Ring(side * .592f, .625f, -2.253f, .056f, .068f, -.008f, 24, nickel);
                    Ring(side * .256f, .633f, -2.31f, .091f, .1f, -.009f, 32, nickel);
                }
                else
                {
                    Ring(side * .446f, .667f, -2.11f, .032f, .042f, -.003f, 24, nickel);
                    Ring(side * .558f, .667f, -2.11f, .03f, .039f, -.003f, 24, nickel);
                    for (int i = 0; i < 3; i++)
                        Ring(side * (.61f + .129f * i), 1.573f, 1.806f, .002f, .007f, .002f, 8, nickel);
                }
            }
            if (part.MeshName == "Plate")
            {
                // Match the competition number on the wrap. The stencil
                // reads forwards on either side of the rear quarter glass.
                Vector3 Stencil(float u, float v)
                {
                    float scale = gt ? .138f : .177f;
                    float y = (gt ? 1.178f : 1.337f) - v * scale;
                    return Pane(y, (gt ? .827f : .759f) - side * (u - .59f - .15f * v) * scale, .004f);
                }
                void Stroke(float x0, float x1, float x2, float x3, float y0, float y1) =>
                    Face(Stencil(x0, y0), Stencil(x1, y0), Stencil(x2, y1), Stencil(x3, y1),
                        side * Vector3.UnitX, new(1, .52f, .009f, 1));
                Stroke(0, .52f, .52f, 0, 0, .17f);
                Stroke(0, .155f, .155f, 0, .17f, .83f);
                Stroke(.365f, .52f, .52f, .365f, .17f, .83f);
                Stroke(0, .52f, .52f, 0, .83f, 1);
                Stroke(.62f, 1.17f, 1.17f, .62f, 0, .17f);
                Stroke(.985f, 1.17f, .852f, .666f, .17f, 1);
                // Registration edge strip and the two colour bands of the
                // scrutineering sticker, outside the stamped plate text.
                float level = gt ? .68f : .75f, rear = gt ? 2.197f : 2.012f;
                Rear(side * .241f, level, rear, .024f, .111f, new(.02f, .065f, .27f, 1));
                Rear(side * .241f, level + .034f, rear + .001f, .015f, .008f, Vector4.One);
                Rear(side * .241f, level + .024f, rear + .001f, .015f, .008f, new(1, .61f, .017f, 1));
            }
            if (part.MeshName == "Tow" && !gt)
                Rear(side * .589f, .426f, 2.033f, .162f, .018f, new(.68f, .23f, .11f, 1));
        }
        if (part.MeshName != "PlateFix") return;
        // Fine copper heating traces sit just inside the convex backlight.
        // Rows use the rear edge and straight half-width of each glass loft.
        ReadOnlySpan<Vector3> rows = gt ?
            [new(.527f, 1.001f, 1.81155f), new(.524f, 1.037f, 1.73518f), new(.521f, 1.073f, 1.655f),
             new(.516f, 1.1225f, 1.53596f), new(.511f, 1.172f, 1.41024f), new(.502f, 1.2215f, 1.28314f),
             new(.486f, 1.271f, 1.16f), new(.473f, 1.296f, 1.1006f)] :
            [new(.631f, 1.0475f, 1.74996f), new(.624f, 1.115f, 1.69573f), new(.614f, 1.1825f, 1.63989f),
             new(.6f, 1.25f, 1.58f), new(.589f, 1.29525f, 1.53812f), new(.577f, 1.3405f, 1.49453f),
             new(.563f, 1.38575f, 1.44617f)];
        foreach (var row in rows)
        {
            Vector3 Point(float x) => new(x * row.X, row.Y, row.Z + .012f * (1 - x * x) - .002f);
            for (int i = -4; i < 4; i++)
            {
                var a = Point(i * .25f);
                var b = Point((i + 1) * .25f);
                var offset = new Vector3(0, .0028f, gt ? -.006f : -.0023f);
                Face(a, b, b + offset, a + offset, Vector3.UnitZ, new(.63f, .36f, .19f, 1));
            }
        }
    }
}
