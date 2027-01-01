#!/usr/bin/env dotnet
// What draws the triangles of a view: every mesh with its name, how many of it are drawn at their distance, and what they cost in the picture and in the shadows. Works without a graphics card, in about a minute.
// "covered" is how many pictures full of pixels the triangles of a kind would fill, one over the other, with their backs and with the air between the leaves on a card: what the brush has to cover. What a smaller mesh or a hidden tile saves shows there too.
// Usage: dotnet run -c Release --file samples/NightParade/Art/weigh.cs -- STAGE [STAGE ...]     for example place:momiji@20.5 faces:oyuki@14
// "picture" counts what stands inside the view, also behind walls. "shadow" counts a mesh once for each map of the sun that its box touches, as the engine does before it draws one. What stands still is drawn only when a map moves, and the engine keeps it until then: "anew" is what every picture draws again. That is where triangles in shadows cost.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using System.Reflection;
using Mantis.Rendering;
using MantisProject;

const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic; const int W = 1920, H = 1080;
var resident = typeof(Batch).GetProperty("Resident", Any)!; var blocksOf = resident.PropertyType.GetField("Blocks", Any)!; var countOf = resident.PropertyType.GetField("BlockCount", Any)!; var reachesOf = resident.PropertyType.GetField("Reaches", Any)!; var block = blocksOf.FieldType.GetElementType()!;
PropertyInfo first = block.GetProperty("First", Any)!, size = block.GetProperty("Count", Any)!, parent = block.GetProperty("Parent", Any)!; var inRange = block.GetMethod("InRange", Any)!;
var box = typeof(Batch).Assembly.GetType("Mantis.Rendering.InstanceBlocks")!.GetMethod("LocalBox", Any)!;
{ var g = new ProjectGame(); g.Reset(); g.Rehearse(); }
foreach (string stage in args)
{
    var game = new ProjectGame { Staged = stage, Output = new(W, H) }; game.Reset(); Scene scene = null!; for (int i = 0; i < 240; i++) { game.StepCommand(i == 29 ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default); if (i % 4 == 0 || i > 230) { scene = game.DrawFrame(true, 16f / 9, 0); Thread.Sleep(15); } }
    var view = scene.ViewProjection; var eye = scene.Lighting!.Value.EyeTime.AsVector3(); object lod = LodProjection.Create(view, W, H, scene.LodPixelError); var sun = new CascadeBuffer(); sun.Update(scene); var each = new long[4]; long anew = 0; var sums = new Dictionary<string, (long Picture, long Shadow, int Seen, int Mesh, int Draws, double Covers)>();
    foreach (var b in scene.Batches)
    {
        int tris = b.Mesh.IndexCount / 3; if (tris == 0 && b.Mesh.Stored == null) tris = b.Mesh.VertexCount / 3; var page = resident.GetValue(b); long color = 0, shadow = 0; double covers = 0; var middle = Vector3.Zero; float round = 0; { var (lo, hi) = ((Vector3, Vector3))box.Invoke(null, [b.Mesh])!; middle = (lo + hi) / 2; round = (hi - lo).Length() / 2; }
        bool lit = (b.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0, casts = (b.Passes & RenderPass.Shadow) != 0; int maps = b.ShadowCascades & 15;
        void One(int i, float until)
        {
            var m = b.Instances[i].Model; var at = Vector3.Transform(middle, m with { M44 = 1 }); float r = round * MathF.Max(new Vector3(m.M11, m.M12, m.M13).Length(), new Vector3(m.M21, m.M22, m.M23).Length()), far = Vector3.Distance(at, eye); if (far > until + r) return;
            var clip = Vector4.Transform(new Vector4(at, 1), view); if (lit && clip.W > -r && MathF.Abs(clip.X) < clip.W + 2 * r && MathF.Abs(clip.Y) < clip.W + 2.5f * r) { color++; covers += Covers(b.Mesh, m, view); } if (casts) for (int c = 0; c < sun.Count; c++) if ((maps & 1 << c) != 0 && Touches(at, r, sun.Matrix(c))) { shadow++; each[c] += tris; if (!b.StaticShadow) anew += tris; }
        }
        if (page == null) for (int i = 0; i < b.Instances.Length; i++) One(i, float.MaxValue);
        else
        {
            var blocks = (Array)blocksOf.GetValue(page)!; int n = (int)countOf.GetValue(page)!; var reaches = (Vector4[]?)reachesOf.GetValue(page);
            for (int k = 0; k < n; k++)
            {
                object o = blocks.GetValue(k)!;
                // The card chooses the level for each plant by itself.
                for (int i = (int)first.GetValue(o)!, e = i + (int)size.GetValue(o)!; i < e; i++) { bool here = true; for (object? up = o; up != null && here;) { here = (bool)inRange.Invoke(up, [eye, lod, b.Instances[i].Model, false])!; int next = (int)parent.GetValue(up)!; up = next == 0 ? null : blocks.GetValue(next); } if (here) One(i, reaches == null ? float.MaxValue : reaches[i / 4][i % 4]); }
            }
        }
        if (color + shadow == 0) continue; var s = b.Mesh.Source; string name = s != null ? s.Asset + (s.Part != null ? "/" + s.Part : "") : b.Id ?? "made here"; if (b.Mesh.Shading is { } q) name += "  [" + Named(q) + "]"; if (!lit) name += "  (only shadow)"; if (casts && !b.StaticShadow) name += "  (anew)";
        var t = sums.GetValueOrDefault(name); sums[name] = (t.Picture + color * tris, t.Shadow + shadow * tris, t.Seen + (int)Math.Max(color, shadow), Math.Max(t.Mesh, tris), t.Draws + 1, t.Covers + covers);
    }
    Console.WriteLine($"\n{stage}: {sums.Values.Sum(s => s.Picture) / 1000}k in the picture, {sums.Values.Sum(s => s.Shadow) / 1000}k in shadows ({anew / 1000}k anew), {sums.Count} kinds, covers {sums.Values.Sum(s => s.Covers):0.0} pictures, {sums.Values.Sum(s => s.Draws)} batches, maps from near to far {string.Join(" ", each.Select(e => $"{e / 1000}k"))}\n picture   shadow   number  each   draws covered");
    foreach (var (name, s) in sums.OrderByDescending(s => s.Value.Picture + s.Value.Shadow).Take(45)) Console.WriteLine($"{s.Picture / 1000,7}k {s.Shadow / 1000,7}k {s.Seen,8} {s.Mesh,6} {s.Draws,5} {s.Covers,8:0.00}  {name}");
}
static double Covers(Mesh mesh, Matrix4x4 model, Matrix4x4 view)
{
    // Each triangle is cut at the five planes of the view, and its surface is what remains of it on the screen.
    // Smoke and particles stand where their own programs put them, so they are not counted.
    if (mesh.CpuCopyDropped || mesh.Stored != null || mesh.Shading is { } q && Named(q) is "puff" or "particles") return 0; var (points, corners) = (mesh.Vertices, mesh.Indices); if (points.Length == 0 || corners.Length == 0) return 0; var m = model with { M44 = 1 } * view; var at = new Vector4[points.Length]; for (int i = 0; i < at.Length; i++) at[i] = Vector4.Transform(new Vector4(points[i].Position, 1), m);
    double sum = 0; Span<Vector4> a = stackalloc Vector4[12], b = stackalloc Vector4[12]; Span<Vector4> planes = [new(0, 0, 0, 1), new(1, 0, 0, 1), new(-1, 0, 0, 1), new(0, 1, 0, 1), new(0, -1, 0, 1)];
    for (int t = 0; t + 2 < corners.Length; t += 3)
    {
        int n = 3; (a[0], a[1], a[2]) = (at[corners[t]], at[corners[t + 1]], at[corners[t + 2]]);
        for (int p = 0; p < 5 && n > 0; p++) { int k = 0; for (int i = 0; i < n; i++) { var (u, v) = (a[i], a[(i + 1) % n]); float du = Vector4.Dot(planes[p], u) - (p == 0 ? .05f : 0), dv = Vector4.Dot(planes[p], v) - (p == 0 ? .05f : 0); if (du >= 0) b[k++] = u; if (du >= 0 != dv >= 0) b[k++] = Vector4.Lerp(u, v, du / (du - dv)); } n = k; b[..n].CopyTo(a); }
        double area = 0; for (int i = 0; i < n; i++) { var (u, v) = (a[i] / a[i].W, a[(i + 1) % n] / a[(i + 1) % n].W); area += u.X * v.Y - v.X * u.Y; } sum += Math.Abs(area) / 8;
    }
    return sum;
}
static bool Touches(Vector3 at, float r, Matrix4x4 m) { var p = Vector4.Transform(new Vector4(at, 1), m); float x = new Vector3(m.M11, m.M21, m.M31).Length() * r, y = new Vector3(m.M12, m.M22, m.M32).Length() * r, z = new Vector3(m.M13, m.M23, m.M33).Length() * r; return MathF.Abs(p.X) < p.W + x && MathF.Abs(p.Y) < p.W + y && p.Z > -z && p.Z < p.W + z; }
static string Named(ShaderMaterial m) { var s = m.Shader; foreach (string f in (string[])["Name", "Id", "Label", "Asset"]) if (s.GetType().GetProperty(f, Any)?.GetValue(s) is string n) return n; return s.GetType().Name; }
