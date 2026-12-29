using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static System.Numerics.Vector3;

namespace MantisProject;

public sealed partial class ProjectGame
{
    (string MeshName, Mesh Mesh)[] NewShell(int model)
    {
        // Keep the Sculta safety cell, underbody and rolling stock.
        // Each body is built in axle coordinates so the doors, fenders and all
        // accessories deform against the same cage as the running gear.
        var stock = model == 2 ? coupe : body;
        var kit = new BodyPress(model, library!.Font("race"));
        kit.Build(wheel);
        var panels = stock.Primitives.Where(p => p.MeshName is
            "HeadRestraint" or "HarnessSlot" or "Belt" or "Shoulder" or "Helmet" or "Visor" or "ChinBar" or
            "HelmetBrow" or "Microphone" or "Brace" or "CrossBrace" or "HarnessBar" or "Brow" or
            "Pan" or "Skid" or "Channels" or "Axles" or "Muffler" or "Line" or "Plugs")
            .Select(part => (part.MeshName, Panel(part, model == 2)));
        var paint = stock.Primitives.First(p => p.MeshName is "Body" or "Hull").Mesh.Maps;
        return [
            ("Body", kit.Paint.Bake(.34f, .207f, paint)),
            ("Sills", kit.Carbon.Bake(.07f, .54f)),
            ("Trim", kit.Alloy.Bake(.76f, .245f)),
            ("Canopy", kit.Glass.Bake(.34f, .093f, new SurfaceMaps(Alpha: AlphaMode.Blend))),
            ("Lamps", kit.Lamps.Bake(.16f, .19f, emissive: new(.545f, .574f, .58f))),
            ("Stop", kit.Stop.Bake(.12f, .143f, emissive: RunningLight)),
            ..panels
        ];
    }

    // One buffer per finish. Local U,V run along each panel, with a second
    // metric projection for the microflake finish. No new texture downloads.
    sealed class Sheet
    {
        readonly List<Vertex> vertices = [];
        readonly List<uint> indices = [];
        static readonly Mesh block = Solid.Box(Vector3.One).Mesh;
        static readonly Mesh soft = Solid.RoundedBox(Vector3.One, .138f, 2).Mesh;
        static readonly Mesh drum = Solid.Cylinder(1, 1, 24).Mesh;
        static readonly Mesh ring = Solid.Torus(.93f, .07f, 24, 6).Mesh;

        public Mesh Bake(float metal, float rough, SurfaceMaps? maps = null, Vector3 emissive = default)
        {
            var detail = new Vector2[vertices.Count];
            for (int i = 0; i < detail.Length; i++)
            {
                var p = vertices[i].Position;
                detail[i] = new Vector2(p.Z + .67f * p.X, p.Y - .42f * p.X) * 2.1f;
            }
            return Geometry.RemoveDegenerateTriangles(new Mesh([.. vertices], [.. indices])
            {
                Material = new PbrMaterial(Vector4.One, metal, rough, emissive, .04f),
                Maps = maps, Uv1 = detail
            });
        }

        public void Patch(int across, int up, Vector3 outwards, Vector4 tint, Func<float, float, Vector3> point)
        {
            int first = vertices.Count, width = across + 1;
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, v = j / (float)up;
                    vertices.Add(new(point(u, v), default, tint, new(u, v)));
                }
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    int k = first + j * width + i;
                    var du = vertices[i == across ? k : k + 1].Position - vertices[i == 0 ? k : k - 1].Position;
                    var dv = vertices[j == up ? k : k + width].Position - vertices[j == 0 ? k : k - width].Position;
                    var n = Cross(du, dv);
                    bool reversed = Dot(n, outwards) < 0;
                    n = Normalize(n.LengthSquared() < 1e-16f ? outwards : reversed ? -n : n);
                    vertices[k] = vertices[k] with { Normal = n };
                    if (i == across || j == up) continue;
                    uint a = (uint)k, b = (uint)(k + width);
                    if (reversed) indices.AddRange([a, b, b + 1, a, b + 1, a + 1]);
                    else indices.AddRange([a, a + 1, b + 1, a, b + 1, b]);
                }
        }

        public void Stamp(Mesh mesh, Matrix4x4 transform, Vector4 tint)
        {
            uint first = (uint)vertices.Count;
            Invert(transform, out var inv);
            var n = Transpose(inv);
            foreach (var v in mesh.Vertices)
                vertices.Add(new(Transform(v.Position, transform), Normalize(TransformNormal(v.Normal, n)), tint, v.UV));
            foreach (uint i in mesh.Indices) indices.Add(first + i);
        }

        public void Block(Vector3 at, Vector3 size, Vector4 tint, float tilt = 0, bool round = false) =>
            Stamp(round ? soft : block, CreateScale(size) * CreateRotationX(tilt) * CreateTranslation(at), tint);

        public void Barrel(Vector3 at, float r, float depth, Vector4 tint, bool trim = false) =>
            Stamp(trim ? ring : drum, CreateScale(r, depth, r) * CreateRotationX(PI * .5f) * CreateTranslation(at), tint);

        public void Rod(Vector3 a, Vector3 b, float r, Vector4 tint)
        {
            var d = b - a;
            float t = Atan2(d.X, d.Z);
            Stamp(drum, CreateScale(r, d.Length(), r) * CreateRotationX(Acos(Math.Clamp(d.Y / d.Length(), -1, 1)))
                * CreateRotationY(t) * CreateTranslation((a + b) * .5f), tint);
        }

        // Flatten only the face of the lettering onto the actual compound curve.
        public void Transfer(Mesh stamp, Vector4 color, Func<float, float, Vector3> position, Vector3 outward)
        {
            for (int i = 0; i < stamp.IndexCount; i += 3)
            {
                var a = stamp.Vertices[stamp.Indices[i]];
                if (a.Normal.Z < .99f) continue;
                for (int j = 0; j < 3; j++)
                {
                    var p = stamp.Vertices[stamp.Indices[i + j]].Position;
                    indices.Add((uint)vertices.Count);
                    vertices.Add(new(position(p.X, p.Y), outward, color, default));
                }
            }
        }

        // Fold the end panels back around the corners as a unit. Apply the
        // inverse transpose of this warp to the normals, retaining the sharp
        // edges of light buckets, louvers and trim. Leave the arches untouched.
        public void Roll(float nose, float tail, float radius)
        {
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                var p = v.Position;
                float d = Abs(p.Z) - 1.742f;
                if (d <= 0) continue;
                float span = (p.Z > 0 ? tail : -nose) - 1.742f;
                float t = Min(1, d / span);
                float w = t * t * (3 - 2 * t), delta = 6 * t * (1 - t) / span;
                float xx = p.X * p.X, h = Min(p.Y, 1) - .532f;
                float bend = radius * xx * xx + h * h * .128f;
                float z = v.Normal.Z / (1 - delta * bend), s = Sign(p.Z) * w;
                var n = new Vector3(v.Normal.X + z * s * 4 * radius * xx * p.X,
                    v.Normal.Y + (p.Y < 1 ? z * s * .256f * h : 0), z);
                vertices[i] = v with { Position = p with { Z = p.Z - s * bend }, Normal = Normalize(n) };
            }
        }
    }

    sealed class BodyPress(int model, Font type)
    {
        public readonly Sheet Paint = new(), Carbon = new(), Glass = new(), Alloy = new(), Lamps = new(), Stop = new();
        static readonly Vector4 Black = new(.012f, .016f, .02f, 1), Rubber = new(.023f, .021f, .021f, 1),
            Grille = new(.003f, .004f, .005f, 1),
            Ivory = new(.962f, .893f, .735f, 1), Steel = new(.54f, .59f, .62f, 1), Claret = new(.19f, .002f, .002f, 1),
            Chrome = new(.86f, .916f, .92f, 1), Orange = new(1, .168f, .013f, 1), Green = new(.006f, .193f, .084f, 1),
            Lime = new(.628f, .954f, .016f, 1), Slate = new(.046f, .066f, .089f, 1), Ruby = new(.85f, .011f, .005f, 1),
            Pane = new(.011f, .022f, .036f, .765f);
        bool Classic => model == 2;
        bool Raid => model == 4;
        bool Cross => model == 3;
        Vector4 Enamel => Classic ? Ivory : Raid ? Orange : Slate;
        Vector4 Accent => Classic ? Green : Raid ? Orange : Lime;
        float Nose => Classic ? -2.102f : Raid ? -2.11f : -1.988f;
        float Tail => Classic ? 2.153f : Raid ? 2.203f : 1.939f;
        float Belt => Classic ? .902f : Raid ? .969f : .99f;
        float Sill => Raid ? .266f : Classic ? .218f : .175f;
        float Radius => Raid ? .45f : .422f;
        float Top => Classic ? 1.392f : Raid ? 1.557f : 1.43f;
        float RoofFront => Classic ? -.31f : Raid ? -.337f : -.202f;
        float RoofRear => Classic ? .866f : Raid ? 1.68f : 1.254f;
        float BaseFront => Classic ? -.832f : -.991f;
        float BaseRear => Classic ? 1.32f : Raid ? 1.96f : 1.711f;
        float RoofWidth => Classic ? .693f : Raid ? .727f : .698f;
        float BaseWidth => Classic ? .798f : Raid ? .825f : .811f;
        string Number => Classic ? "40" : Raid ? "52" : "38";
        string Team => Classic ? "STRADA" : Raid ? "ATLAS" : "VORTEX";
        readonly Dictionary<(string, float), Mesh> prints = [];
        Mesh Print(string name, float height)
        {
            var key = (name, height);
            if (!prints.TryGetValue(key, out var mesh))
                prints[key] = mesh = Solid.Text(name, type, height, .001f, true, 2).Mesh;
            return mesh;
        }

        public void Build(ModelScene wheel)
        {
            Body();
            Canopy();
            Lighting();
            if (Classic) Historic();
            else if (Raid) Expedition(wheel);
            else Rallycross();
            foreach (var sheet in new[] { Paint, Carbon, Glass, Alloy, Lamps, Stop })
                sheet.Roll(Nose, Tail, Classic ? .06f : Raid ? .094f : .084f);
        }

        float Shoulder(float z)
        {
            float h = Math.Clamp((BaseFront - z) / (BaseFront - Nose), 0, 1);
            float r = Math.Clamp((z - BaseRear) / (Tail - BaseRear), 0, 1);
            return Belt - h * h * (Classic ? .074f : Raid ? .099f : .174f) - .037f * r * r;
        }

        // Inset rocker, shallow waist, then a radiused roll into the shoulder.
        // Widen the arch as a function of distance to the wheel, even where
        // it transitions into the almost vertical return at the bottom.
        float Half(float z, float y)
        {
            float h = Math.Clamp((y - Sill) / (Shoulder(z) - Sill), 0, 1);
            float edge = Math.Clamp(1 - Min(z - Nose, Tail - z) / (Classic ? .131f : .191f), 0, 1);
            float reach = Abs(z) - 1.26f;
            float rise = Max(y - .36f, 0);
            float flare = Math.Clamp(1 - (Sqrt(reach * reach + rise * rise) - Radius) / (Classic ? .085f : .142f), 0, 1);
            float lip = flare * flare * (3 - 2 * flare);
            float line = .894f + .009f * z - .033f * (1 - h) * (1 - h);
            return line + (Cross ? .138f : .109f) * lip
                - .05f * h * h * h * h * h - .105f * edge * edge * edge;
        }

        float Crown(float z, float u)
        {
            float t = u * u;
            return Shoulder(z) + (1 - t * t * t) * (Classic ? .019f : .035f);
        }

        Vector3 Wing(int side, float z, float y, float extra = 0) => new(side * (Half(z, y) + extra), y, z);

        void Body()
        {
            // Sample the wheel cutouts at constant angles to keep the tangents
            // clean where a circular wheel well meets the straight sills.
            List<float> stations = [];
            void Straight(float a, float b, int n)
            {
                for (int i = 0; i < n; i++) stations.Add(float.Lerp(a, b, i / (float)n));
            }
            const int endSteps = 9, wellSteps = 26, doorSteps = 32;
            Straight(Nose, -1.26f - Radius, endSteps);
            foreach (int axle in new[] { -1, 1 })
            {
                for (int i = 0; i < wellSteps; i++) stations.Add(axle * 1.26f - Radius * Cos(PI * i / wellSteps));
                if (axle < 0) Straight(-1.26f + Radius, 1.26f - Radius, doorSteps);
            }
            Straight(1.26f + Radius, Tail, endSteps);
            stations.Add(Tail);
            int count = stations.Count - 1;
            float Z(float t) => stations[(int)Round(t * count)];
            Paint.Patch(18, count, UnitY, Enamel, (u, v) =>
            {
                float z = Z(v), w = 2 * u - 1;
                return new(w * Half(z, Shoulder(z)), Crown(z, w), z);
            });
            for (int side = -1; side <= 1; side += 2)
            {
                // Break the side strips at either side of each open arch.
                int start = 0;
                void Flank(int length, bool opening)
                {
                    Paint.Patch(length, 12, side * UnitX, Enamel, (u, v) =>
                    {
                        int i = (int)Round(u * length);
                        float z = stations[start + i];
                        float y = opening ? .36f + Radius * Sin(PI * i / length) : Sill;
                        return Wing(side, z, float.Lerp(y, Shoulder(z), v));
                    });
                    start += length;
                }
                Flank(endSteps, false);
                Flank(wellSteps, true);
                Flank(doorSteps, false);
                Flank(wellSteps, true);
                Flank(endSteps, false);
                foreach (int axle in new[] { -1, 1 })
                {
                    Vector3 Arch(float u, float r, float extra)
                    {
                        var (s, c) = SinCos(u * PI);
                        return Wing(side, 1.26f * axle + c * r, .36f + s * r, extra);
                    }
                    Carbon.Patch(wellSteps, 2, side * UnitX, Black, (u, v) =>
                        Arch(u, Radius + v * (Raid ? .062f : .027f), .008f));
                    Carbon.Patch(wellSteps, 1, -UnitY, Grille, (u, v) =>
                    {
                        var p = Arch(u, Radius, .007f);
                        return p with { X = float.Lerp(p.X, side * .68f, v) };
                    });
                    Carbon.Patch(wellSteps, 3, side * UnitX, Grille, (u, v) =>
                    {
                        var top = Arch(u, Radius, 0);
                        return new(side * .68f, float.Lerp(.16f, top.Y, v), top.Z);
                    });
                    for (int bolt = 0; bolt < 9; bolt++)
                    {
                        var p = Arch((bolt + .5f) / 9, Radius + (Raid ? .031f : .013f), .013f);
                        Alloy.Block(p, new(.005f, .011f, .011f), Steel);
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float z = axle * 1.26f + sign * Radius;
                        Carbon.Patch(1, 3, -sign * UnitZ, Black, (u, v) =>
                            Wing(side, z, float.Lerp(Sill, .36f, v), -.357f * u));
                    }
                    Carbon.Block(new(.861f * side, .243f, 1.26f * axle + Radius + .017f),
                        new(.278f, .338f, .023f), Classic ? Ruby : Black, -.084f);
                }
                Carbon.Block(new(.907f * side, Sill + .015f, 0), new(.118f, .112f, 1.605f), Black, round: true);
                Paint.Block(new(.961f * side, Sill + .025f, 0), new(.016f, .024f, 1.537f), Accent);
                Graphics(side);
            }
            foreach (int sign in new[] { -1, 1 })
            {
                float z = sign < 0 ? Nose : Tail;
                Paint.Patch(18, 10, sign * UnitZ, Enamel, (u, v) =>
                {
                    float w = 2 * u - 1;
                    float y = float.Lerp(Sill, Shoulder(z), v);
                    return new(w * Half(z, y), float.Lerp(Sill, Crown(z, w), v), z);
                });
            }
        }

        void Graphics(int side)
        {
            // Tampo passes hug the compound door surfaces. The horizontal
            // axis of the artwork reverses on the opposite side of the car.
            void Band(float start, float end, float y, float h, float offset, float rake, Vector4 color)
            {
                Paint.Patch(28, 6, side * UnitX, color, (u, v) =>
                    Wing(side, float.Lerp(start, end, u) + v * offset, y + v * h + rake * u, .004f));
            }
            if (Classic)
            {
                Band(-.708f, .68f, .318f, .057f, .01f, .014f, Orange);
                Band(-.734f, .702f, .412f, .093f, .01f, .014f, Green);
                Band(-.719f, .68f, .529f, .013f, .01f, .014f, Green);
            }
            else if (Raid)
            {
                Band(-.69f, .666f, .329f, .104f, .013f, .045f, Slate);
                Band(.137f, .347f, .424f, .504f, .348f, .008f, Slate);
                Band(.078f, .114f, .424f, .501f, .347f, .008f, Ivory);
            }
            else
            {
                Band(-.689f, .039f, .236f, .689f, .52f, .016f, Lime);
                Band(.07f, .123f, .254f, .683f, .526f, 0, Lime);
                Band(-.68f, -.495f, .46f, .492f, .351f, 0, Slate);
            }
            void Decal(float z, float y, float w, float h, Vector4 color, float lift)
            {
                Paint.Patch(10, 6, side * UnitX, color, (u, v) => Wing(side, z + (u - .5f) * w, y + v * h, lift));
            }
            float center = Classic ? -.067f : -.142f;
            Decal(center, .359f, .546f, .489f, Black, .009f);
            Decal(center, .372f, .52f, .386f, Ivory, .011f);
            Paint.Transfer(Print(Number, .393f), Black,
                (x, y) => Wing(side, center - side * x, .434f + y, .017f), side * UnitX);
            Paint.Transfer(Print("REDLINE", .074f), Ivory,
                (x, y) => Wing(side, center - side * x, .774f + y, .018f), side * UnitX);
            Carbon.Block(new(side * .886f, Belt - .125f, .358f), new(.039f, .032f, .171f), Black, round: true);
            if (Raid)
            {
                Carbon.Patch(1, 9, side * UnitX, Black, (u, v) =>
                    Wing(side, .746f + v * .73f + u * .009f, .33f + v * .639f + .138f * Sin(PI * v), .011f));
                Carbon.Block(Wing(side, 1.168f, .879f), new(.039f, .032f, .171f), Black, round: true);
            }
            // Side repeaters, fuel cap surround and scrutineering stickers.
            var repeater = Wing(side, -.738f, .793f, .01f);
            Paint.Block(repeater, new(.028f, .024f, .076f), Classic ? Orange : Ivory, round: true);
            for (int j = 0; j < 3; j++)
            {
                float bottom = .491f + j * .066f;
                float start = Classic ? -.568f : -.641f;
                Paint.Patch(4, 1, side * UnitX, j == 1 ? Accent : Ivory, (u, v) =>
                    Wing(side, start + .155f * u, bottom + .044f * v, .012f));
                Carbon.Patch(4, 1, side * UnitX, Black, (u, v) =>
                    Wing(side, start + .036f + .103f * u, bottom + .012f + .017f * v, .018f));
            }
            if (side == 1)
            {
                Vector3 Cap(float u, float v)
                {
                    var (s, c) = SinCos(u * MathF.Tau);
                    float r = .061f + v * .009f;
                    return Wing(side, .755f + r * c, .794f + r * s, .014f);
                }
                Alloy.Patch(20, 1, side * UnitX, Steel, Cap);
            }
            for (int i = 0; i < 2; i++)
            {
                float line = i == 0 ? -.591f : .528f;
                Carbon.Patch(1, 12, side * UnitX, Black, (u, v) =>
                    Wing(side, line + u * .009f + .049f * Sin(PI * v), float.Lerp(Sill + .063f, Belt, v), .008f));
            }
            for (int i = 0; i < 3; i++)
                Paint.Block(new(side * .97f, Sill + .028f, .592f - i * .074f), new(.006f, .029f, .044f), Ivory);
        }

        void Canopy()
        {
            float Width(float t) => float.Lerp(BaseWidth, RoofWidth, t) + .019f * t * (1 - t);
            float Front(float t) => float.Lerp(BaseFront, RoofFront, t) - .076f * t * (1 - t);
            float Rear(float t) => float.Lerp(BaseRear, RoofRear, t) + .076f * t * (1 - t);
            float Height(float t) => float.Lerp(Belt, Top, t);
            // A continuous dark waist seal bridges the crown and side panes.
            Carbon.Block(new(0, Belt + .019f, (BaseFront + BaseRear) * .5f),
                new(BaseWidth * 2 + .02f, .061f, BaseRear - BaseFront + .032f), Black, round: true);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Side(float u, float t, float lift = 0)
                {
                    float a = Front(t) + .082f, b = Rear(t) - .093f;
                    return new(side * (Width(t) + lift), Height(t), float.Lerp(a, b, u));
                }
                Glass.Patch(20, 6, UnitX * side, Pane, (u, t) => Side(u, t));
                void Pillar(float start, float width, float shift, Vector4 c)
                {
                    Paint.Patch(3, 6, side * UnitX, c, (u, v) => Side(start + width * u + shift * v, v, .007f));
                }
                Pillar(0, .048f, 0, Enamel);
                Pillar(.511f, .053f, -.04f, Black);
                if (Raid) Pillar(.746f, .029f, .022f, Black);
                Pillar(Cross ? .822f : .913f, Cross ? .18f : .09f, 0, Cross ? Lime : Enamel);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    Paint.Patch(5, 6, new(side, 0, edge), Enamel, (u, v) =>
                    {
                        float a = u * .5f * PI;
                        float b = edge > 0 ? Rear(v) - .093f : Front(v) + .082f;
                        return new(side * (Width(v) - .089f + .095f * Cos(a)),
                            Height(v), b + edge * .097f * Sin(a));
                    });
                }
                foreach (float row in new[] { .067f, .918f })
                    Carbon.Patch(12, 1, side * UnitX, Black, (u, v) => Side(u, row + .045f * v, .011f));
                Paint.Transfer(Print(Number, .159f), Classic ? Ivory : Accent,
                    (x, y) => new Vector3(side * (Width(.4f + y / (Top - Belt)) + .013f),
                        Height(.4f) + y, (Classic ? .606f : .713f) - side * x), side * UnitX);
                var mount = Side(.138f, .181f);
                Carbon.Rod(mount, mount + new Vector3(.145f * side, .061f, .01f), .026f, Black);
                var mirror = mount + new Vector3(.161f * side, .079f, 0);
                Paint.Block(mirror, new(.257f, .109f, .121f), Accent, round: true);
                Alloy.Block(mirror + new Vector3(0, 0, .063f), new(.213f, .089f, .009f), Steel, round: true);
            }

            foreach (int end in new[] { -1, 1 })
            {
                Vector3 Screen(float u, float v, float lift = 0) =>
                    new((Width(v) - .086f) * u, Height(v),
                        (end == 1 ? Rear(v) : Front(v)) + end * (.037f * (1 - u * u) + lift));
                Glass.Patch(16, 8, end * UnitZ, Pane, (u, v) => Screen(2 * u - 1, v));
                for (int side = -1; side <= 1; side += 2)
                    Carbon.Patch(1, 7, end * UnitZ, Black, (u, v) => Screen(side * (.95f + u * .057f), v, .004f));
                Carbon.Patch(12, 1, end * UnitZ, Black, (u, v) => Screen(2 * u - 1, .031f + .087f * v, .004f));
                float band = end < 0 ? .719f : .884f;
                Paint.Patch(16, 3, end * UnitZ, end < 0 ? Accent : Black, (u, v) =>
                    Screen(2 * u - 1, float.Lerp(band, 1, v), .005f));
                if (end < 0)
                    Paint.Transfer(Print("REDLINE", .125f), Cross ? Black : Ivory,
                        (x, y) => Screen(-x / .61f, band + .039f + y / (Top - Belt), .011f), -UnitZ);
                else
                {
                    for (int i = 0; i < 6; i++)
                        Alloy.Patch(12, 1, UnitZ, new(.24f, .088f, .034f, 1),
                            (u, v) => Screen((u - .5f) * 1.76f, .194f + i * .112f + v * .003f, -.002f));
                    Stop.Patch(8, 2, UnitZ, Ruby, (u, v) => Screen((u - .5f) * .844f, .9f + v * .047f, .01f));
                }
            }

            // Softly rolled edges and a slightly domed centre press.
            Paint.Patch(22, 20, UnitY, Raid ? Slate : Enamel, (u, v) =>
            {
                float x = 2 * u - 1, z = 2 * v - 1;
                float h = .074f * (1 - x * x * x * x) * (1 - z * z * z * z);
                return new(x * (RoofWidth + .008f), Top + h, float.Lerp(RoofFront - .043f, RoofRear + .043f, v));
            });
            if (!Raid)
                Carbon.Rod(new(0, Top + .02f, RoofRear - .29f), new(0, Top + .321f, RoofRear - .134f), .005f, Black);
        }

        void Lighting()
        {
            // The exhaust pipes are open with dark inserts beneath rolled rims.
            for (int side = -1; side <= 1; side += 2)
            {
                if (Classic && side == 1) continue;
                float x = side * (Cross ? .155f : .56f);
                float level = Cross ? .285f : .229f;
                float r = Raid ? .063f : .071f;
                Alloy.Barrel(new(x, level, Tail + .04f), r, .201f, Steel);
                Carbon.Barrel(new(x, level, Tail + .143f), r * .886f, .008f, Black);
                Alloy.Barrel(new(x, level, Tail + .147f), r * 1.02f, r, Chrome, true);
            }
            float y = Classic ? .636f : Raid ? .662f : .61f;
            Paint.Block(new(0, y, Tail + .051f), new(.486f, .143f, .024f), Ivory);
            Carbon.Transfer(Print(Team + " " + Number, .069f), Black,
                (x, h) => new(x, y + h - .023f, Tail + .065f), UnitZ);
            for (int i = -1; i <= 1; i += 2)
                Alloy.Barrel(new(i * .222f, y + .037f, Tail + .064f), .009f, .005f, Steel);
            Carbon.Block(new(.369f, Sill + .087f, Tail + .043f), new(.034f, .107f, .118f), Black);
            Paint.Barrel(new(.369f, Sill + .024f, Tail + .105f), .062f, .142f, Ruby, true);
        }

        void Spot(float x, float y, float z, float r)
        {
            Carbon.Barrel(new(x, y, z), r, .093f, Black);
            Alloy.Barrel(new(x, y, z - .046f), .889f * r, r, Chrome, true);
            Alloy.Barrel(new(x, y, z - .046f), r * .762f, .013f, Steel);
            Lamps.Barrel(new(x, y, z - .052f), r * .543f, .008f, Ivory);
            for (int i = -2; i <= 2; i++)
                Alloy.Block(new(x + i * r * .239f, y, z - .058f), new(.004f, r, .003f), Steel);
        }

        // Press a trapezoidal return into the grille surround, leaving an
        // inset radiator, horizontal louvers and a sharp outer lip.
        void Intake(float x, float y, float z, float width, float height, float taper, int slats)
        {
            void Skin(Sheet sheet, float a, float b, float apron, float inset, Vector4 tint)
            {
                float HalfWidth(float t) => width * .5f - t * taper;
                sheet.Patch(6, 1, -UnitZ, tint, (u, v) =>
                {
                    float t = float.Lerp(a, b, v);
                    return new(x + (2 * u - 1) * (HalfWidth(t) + apron), y + t * height, z + inset);
                });
            }
            Skin(Carbon, 0, 1, .017f, .002f, Grille);
            for (int i = 1; i <= slats; i++)
            {
                float t = i / (slats + 1f);
                Skin(Alloy, t, t + .009f / height, -.003f, -.005f, Slate);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Carbon.Patch(2, 4, -UnitZ, Black, (u, v) =>
                    new(x + sign * (width * .5f - taper * v + .019f * u), y + height * v, z - .051f * u));
                Paint.Patch(2, 4, -UnitZ, Enamel, (u, v) =>
                    new(x + sign * (width * .5f - taper * v + .019f + .036f * u),
                        y + height * v, float.Lerp(z - .051f, Nose + .002f, u)));
            }
            for (int edge = 0; edge <= 1; edge++)
            {
                Carbon.Patch(8, 1, -UnitZ, Black, (u, v) =>
                    new(x + (u * 2 - 1) * (width * .5f - taper * edge + .019f),
                        y + height * edge + (2 * edge - 1) * .008f * v, z - .051f * v));
            }
        }

        void Historic()
        {
            Carbon.Block(new(0, .651f, Nose), new(1.61f, .262f, .091f), Black, round: true);
            Carbon.Block(new(0, .457f, Nose), new(1.862f, .094f, .146f), Black, round: true);
            Alloy.Block(new(0, .465f, Nose - .072f), new(1.752f, .019f, .014f), Chrome);
            Carbon.Block(new(0, .639f, Tail), new(1.535f, .234f, .079f), Black, round: true);
            Carbon.Block(new(0, .451f, Tail), new(1.865f, .11f, .178f), Black, round: true);
            Alloy.Block(new(0, .47f, Tail + .089f), new(1.78f, .021f, .014f), Chrome);
            Paint.Block(new(0, .893f, Tail - .078f), new(1.538f, .07f, .223f), Green, -.169f, true);
            Carbon.Block(new(0, .936f, Tail + .016f), new(1.526f, .019f, .04f), Black);
            Intake(0, .269f, Nose - .008f, 1.23f, .111f, -.03f, 4);
            for (int j = 0; j < 6; j++)
                Alloy.Block(new(0, .544f + .038f * j, Nose - .047f), new(.853f, .007f, .011f), Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Spot(.67f * side, .661f, Nose - .058f, .105f);
                Spot(.461f * side, .661f, Nose - .058f, .093f);
                Spot(.149f * side, .692f, Nose - .156f, .14f);
                Spot(.393f * side, .903f, Nose - .062f, .117f);
                Paint.Block(new(.396f * side, .825f, Nose + .012f), new(.249f, .076f, .257f), Ivory, round: true);
                Carbon.Block(new(.152f * side, .508f, Nose - .121f), new(.084f, .17f, .046f), Black);
                Paint.Block(new(.768f * side, .357f, Nose - .004f), new(.112f, .048f, .018f), Orange);
                Alloy.Block(new(.519f * side, .647f, Tail + .043f), new(.467f, .174f, .019f), Chrome);
                Paint.Block(new(.519f * side, .647f, Tail + .055f), new(.449f, .156f, .019f), Claret);
                Stop.Block(new(.493f * side, .673f, Tail + .072f), new(.21f, .065f, .02f), Ruby);
                Paint.Block(new(.664f * side, .67f, Tail + .072f), new(.123f, .074f, .02f), Orange);
                Alloy.Block(new(.346f * side, .604f, Tail + .072f), new(.077f, .051f, .02f), Ivory);
                for (int i = 0; i < 8; i++)
                    Carbon.Block(new((.41f + i * .041f) * side, .67f, Tail + .086f), new(.004f, .092f, .004f), Black);
                Paint.Patch(2, 16, UnitY, side < 0 ? Orange : Green, (u, v) =>
                {
                    float z = float.Lerp(Nose, BaseFront, v);
                    float x = side * (.028f + .161f * u);
                    return new(x, Crown(z, x / Half(z, Shoulder(z))) + .005f, z);
                });
            }
        }

        void Rallycross()
        {
            // Twin elements intersect the endplates, with two swan-neck mounts.
            Carbon.Block(new(0, 1.556f, 1.707f), new(1.929f, .047f, .391f), Black, -.127f, true);
            Paint.Block(new(0, 1.637f, 1.948f), new(1.925f, .028f, .166f), Lime, -.349f, true);
            Carbon.Block(new(0, 1.675f, 2.023f), new(1.949f, .021f, .017f), Black);
            Paint.Block(new(0, Top + .066f, .113f), new(.54f, .129f, .441f), Lime, .142f, true);
            Carbon.Block(new(0, Top + .106f, -.106f), new(.438f, .061f, .018f), Black);
            Carbon.Block(new(0, .728f, Tail), new(1.592f, .268f, .079f), Black, round: true);
            Paint.Block(new(0, .887f, Tail - .012f), new(1.544f, .042f, .149f), Slate, round: true);
            Carbon.Block(new(0, .882f, Tail + .054f), new(1.54f, .017f, .026f), Black);
            Paint.Transfer(Print("VORTEX", .079f), Lime, (x, y) => new(x, .751f + y, Tail + .049f), UnitZ);
            Carbon.Block(new(0, .258f, Tail - .07f), new(1.655f, .215f, .294f), Black, round: true);
            Paint.Block(new(0, .419f, Tail + .024f), new(1.743f, .041f, .11f), Lime, round: true);
            Intake(0, .253f, Nose - .017f, 1.083f, .385f, .127f, 9);
            Paint.Block(new(0, .662f, Nose - .039f), new(.925f, .026f, .067f), Lime, round: true);
            Carbon.Block(new(0, .719f, Nose), new(.861f, .091f, .057f), Black, round: true);
            Alloy.Transfer(Print("VORTEX", .072f), Chrome, (x, y) => new(-x, .696f + y, Nose - .032f), -UnitZ);
            Carbon.Block(new(0, .218f, Nose + .062f), new(1.929f, .079f, .348f), Black, round: true);
            Paint.Block(new(0, .211f, Nose - .107f), new(1.836f, .017f, .021f), Lime);
            for (int i = 0; i < 13; i++)
                Alloy.Block(new((i - 6) * .064f, .439f, Nose - .022f), new(.005f, .352f, .009f), Slate);
            for (int side = -1; side <= 1; side += 2)
            {
                Carbon.Block(new(.544f * side, 1.218f, 1.762f), new(.042f, .74f, .119f), Black);
                Carbon.Block(new(.544f * side, .99f, 1.775f), new(.119f, .075f, .199f), Black, round: true);
                Paint.Block(new(.964f * side, 1.551f, 1.752f), new(.037f, .257f, .575f), Lime, -.12f, true);
                // Louvered exit duct immediately ahead of the rear wheel.
                Carbon.Patch(2, 4, side * UnitX, Grille, (u, v) =>
                    Wing(side, .486f + u * .192f + v * .014f, .29f + .192f * v, .016f));
                for (int j = 0; j < 4; j++)
                    Carbon.Patch(3, 1, side * UnitX, Slate, (u, v) =>
                        Wing(side, .495f + u * .183f, .304f + .048f * j + .021f * v, .044f - .021f * v));
                for (int i = 0; i < 3; i++)
                {
                    Carbon.Block(new(side * (.366f + .168f * i), .232f, Tail),
                        new(.019f, .214f, .314f), Black, -.152f);
                    Stop.Patch(3, 2, UnitZ, Ruby, (u, v) =>
                        new(side * (.304f + .141f * i + .071f * u + .071f * v), .679f + .116f * v, Tail + .063f));
                    Paint.Patch(3, 2, UnitZ, Claret, (u, v) =>
                        new(side * (.278f + .141f * i + .129f * u + .071f * v), .669f + .139f * v, Tail + .054f));
                }
                Stop.Block(new(.528f * side, .812f, Tail + .061f), new(.459f, .019f, .009f), Ruby);
                Alloy.Block(new(.495f * side, .618f, Tail + .04f), new(.183f, .018f, .015f), Chrome);
                Carbon.Block(new(.64f * side, .677f, Nose), new(.506f, .147f, .109f), Black, round: true);
                Intake(.692f * side, .333f, Nose - .016f, .176f, .214f, -.021f, 4);
                Lamps.Block(new(.64f * side, .719f, Nose - .056f), new(.429f, .021f, .018f), Ivory);
                for (int i = 0; i < 5; i++)
                {
                    float z = -1.115f - .075f * i;
                    Carbon.Block(new(.448f * side, Crown(z, .525f), z), new(.233f, .022f, .049f), Black, -.128f);
                    Lamps.Block(new((.494f + i * .067f) * side, .659f, Nose - .056f),
                        new(.043f, .04f, .015f), Chrome);
                }
                Paint.Block(new(.759f * side, .31f, Nose - .051f), new(.254f, .024f, .025f), Lime);
            }
        }

        void Expedition(ModelScene wheel)
        {
            // Mount a complete spare on two rails. Its rolling axis points up.
            var carrier = CreateTranslation(0, 1.875f, .87f);
            foreach (var part in wheel.Primitives)
            {
                if (part.MeshName is "Tyre" or "Blocks" or "Shoulder")
                    Carbon.Stamp(part.Mesh, carrier, Rubber);
                if (part.MeshName is "Rim" or "Spokes" or "Boss")
                    Alloy.Stamp(part.Mesh, carrier, Steel);
            }
            Carbon.Block(new(0, 1.721f, .683f), new(1.346f, .054f, 1.662f), Black, round: true);
            Carbon.Block(new(0, 1.8f, -.187f), new(1.316f, .118f, .138f), Black, round: true);
            for (int j = 0; j < 16; j++)
                Lamps.Block(new((j - 7.5f) * .076f, 1.8f, -.258f), new(.054f, .052f, .021f), Ivory);
            for (int j = 0; j < 3; j++)
            {
                float z = j * .622f;
                Alloy.Rod(new(-.621f, 1.69f, z), new(.621f, 1.69f, z), .022f, Steel);
                for (int side = -1; side <= 1; side += 2)
                    Carbon.Block(new(side * .574f, 1.643f, z), new(.062f, .159f, .087f), Black);
            }
            Carbon.Block(new(0, .675f, Nose), new(1.681f, .287f, .083f), Black, round: true);
            Carbon.Block(new(0, .418f, Nose), new(1.933f, .198f, .228f), Black, round: true);
            for (int row = 0; row < 6; row++)
                Alloy.Block(new(0, .569f + row * .041f, Nose - .044f), new(1.217f, .011f, .015f), Slate);
            Carbon.Block(new(0, .416f, Nose - .116f), new(.411f, .089f, .038f), Grille);
            Alloy.Block(new(0, .416f, Nose - .134f), new(.299f, .026f, .024f), Steel);
            Paint.Barrel(new(-.139f, .406f, Nose - .155f), .047f, .083f, Ruby, true);
            Alloy.Block(new(0, .313f, Nose + .035f), new(1.06f, .081f, .231f), Steel, -.319f, true);
            Carbon.Block(new(0, .426f, Tail - .009f), new(1.856f, .205f, .236f), Black, round: true);
            Alloy.Block(new(0, .345f, Tail + .107f), new(.899f, .137f, .044f), Steel, -.136f, true);
            Carbon.Block(new(0, .882f, Tail), new(1.18f, .123f, .078f), Black);
            Carbon.Block(new(0, .683f, Tail + .019f), new(.604f, .233f, .045f), Slate, round: true);
            Carbon.Block(new(.281f, 1.058f, 1.976f), new(.548f, .027f, .023f), Black, -.408f);
            Carbon.Barrel(new(0, 1.071f, 1.961f), .041f, .074f, Black);
            Paint.Transfer(Print("ATLAS", .122f), Ivory, (x, y) => new(x, .84f + y, Tail + .043f), UnitZ);
            Alloy.Rod(new(-.609f, .887f, Nose - .144f), new(.609f, .887f, Nose - .144f), .033f, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Alloy.Rod(new(side * .654f, 1.824f, -.14f), new(side * .654f, 1.824f, 1.515f), .017f, Steel);
                for (int i = 0; i < 4; i++)
                    Carbon.Block(new(side * .654f, 1.781f, i * .51f - .035f), new(.026f, .12f, .031f), Black);
                Paint.Block(new(.155f * side, 2.031f, .867f), new(.043f, .012f, .679f), Orange);
                Paint.Block(new(.155f * side, 1.892f, .867f + .34f * side), new(.043f, .285f, .014f), Orange);
                Carbon.Block(new(.467f * side, 1.826f, .803f), new(.201f, .164f, 1.062f), Rubber, round: true);
                for (int j = 0; j < 2; j++)
                    Paint.Block(new(.467f * side, 1.834f, .521f + j * .591f), new(.209f, .171f, .033f), Orange);
                Carbon.Block(new(.711f * side, .782f, Tail), new(.198f, .412f, .132f), Black, round: true);
                Paint.Block(new(.711f * side, .917f, Tail + .064f), new(.154f, .06f, .018f), Orange);
                Stop.Block(new(.711f * side, .775f, Tail + .064f), new(.154f, .198f, .018f), Ruby);
                Alloy.Block(new(.711f * side, .634f, Tail + .064f), new(.154f, .051f, .018f), Chrome);
                for (int j = 0; j < 6; j++)
                    Carbon.Block(new(.711f * side, .608f + .066f * j, Tail + .077f), new(.192f, .012f, .014f), Black);
                Alloy.Rod(new(.61f * side, .396f, Nose - .091f), new(.607f * side, .887f, Nose - .144f), .036f, Steel);
                Spot(.173f * side, .723f, Nose - .135f, .131f);
                Spot(.732f * side, .684f, Nose - .023f, .098f);
                Alloy.Rod(new(.939f * side, .234f, -.714f), new(.939f * side, .234f, .714f), .044f, Steel);
            }
        }
    }
}
