// Motion the original Metal vertex shader added on the GPU. Grass and sorrel sway in the vertex
// function in Art/wind.glsl, and the falls' water parcels fly in Art/parcels.glsl. The falling
// leaves, pollen and rooks still run on the CPU at presentation time and update instance
// transforms or small dynamic meshes. Nothing here touches the simulation.
partial class Film
{
    DynamicInstances? leafFall, motes;
    Instance[] leafRest = [], moteRest = [], parcels = [];
    Mesh? flock, flockRest;
    Instance[] flockAt = [];

    void PrepareMotion(List<Batch> fixedOut)
    {
        foreach (var b in place)
        {
            int kind = kinds[b.Mesh];
            if (kind is 2 or 3 or 4 or 15 or 16 or 17 or 18 or 22 && b.Instances.Length > 1) BuildCells(b, kind);
            else if (kind == 20) { leafRest = b.Instances; leafFall = new(b.Instances); fixedOut.Add(leafFall.Bind(Dress(b.Mesh), RenderPass.Color)); }
            else if (kind == 7) { moteRest = b.Instances; motes = new(b.Instances); }
            else if (kind == 21) { flockRest = b.Mesh; flockAt = b.Instances; }
            else if (kind == 8) parcels = b.Instances;
        }
        var quad = place.First(b => kinds[b.Mesh] == 7).Mesh;
        var glow = assets.Surface("spray").CreateMaterial(Pbr(0, 0, 0, 0, 1))
            .With("shine", 0).With("tint", new Vector4(2.3f, 1.11f, .32f, 0));
        moteMesh = new(quad.Vertices, quad.Indices) { Shading = glow };
        // Parcels splat into the accumulation layer. Their vertex function moves them at the water
        // clock, and the falls resolve function turns them into water.
        sprayMesh = new(quad.Vertices, quad.Indices)
        {
            Shading = assets.Surface("parcels").CreateMaterial(Pbr(0, 0, 0, 0, 1)).With("rate", new Vector4(WaterRate, 0, 0, 0))
        };
        if (flockRest != null)
        {
            var src = flockRest;
            var vs = new Vertex[src.Vertices.Length * flockAt.Length];
            var ids = new uint[src.Indices.Length * flockAt.Length];
            for (int k = 0; k < flockAt.Length; k++)
            for (int j = 0; j < src.Indices.Length; j++) ids[k * src.Indices.Length + j] = src.Indices[j] + (uint)(k * src.Vertices.Length);
            flock = new(vs, ids) { Material = MaterialOf(21) };
        }
    }
    Mesh? moteMesh, sprayMesh;

    void Animate(Vector3 from)
    {
        float t = time;
        bool forest = Forest;
        // Copper beech leaves tumble down through the light.
        if (leafFall != null && forest)
            for (int i = 0; i < leafRest.Length; i++)
            {
                var (m, c) = (leafRest[i].Model, leafRest[i].Color);
                var o = m.Translation;
                float a = Frac(o.Y + t * (.055f + .046f * c.X));
                float gust = 2.86f * t + o.Z + c.Z * 18;
                float twist = 3.4f * Sin(gust * .61f) + 2.3f * t;
                var spin = new Matrix4x4(Cos(twist), -Sin(twist), 0, 0, Sin(twist), Cos(twist), 0, 0, 0, 0, 1, 0, 0, 0, 0, 1)
                    * new Matrix4x4(1, 0, 0, 0, 0, Cos(gust), Sin(gust), 0, 0, -Sin(gust), Cos(gust), 0, 0, 0, 0, 1);
                var linear = m; linear.Translation = Vector3.Zero;
                var at = V(o.X, 8.3f - 9.2f * a + .15f * Cos(gust), o.Z) + V(2.8f * a + .54f * Sin(gust * .49f), 0, .41f * Cos(twist * .58f));
                var model = linear * spin; model.Translation = at;
                leafFall[i] = leafRest[i] with { Model = model };
            }
        BillboardAxes(out var right, out var up, out var forward);
        if (motes != null && forest)
            for (int j = 0; j < moteRest.Length; j++)
            {
                var m = moteRest[j].Model;
                var q = m.Translation + V(.55f * Sin(t * .53f + j), .38f * Cos(t * .69f + j), Sin(t * .43f + j));
                float size = Min(m.M11, .0035f * Max(.1f, Vector3.Distance(q, from))) * 1.8f;
                var model = new Matrix4x4(
                    right.X * size * 1.1f, right.Y * size * 1.1f, right.Z * size * 1.1f, 0,
                    up.X * size * 1.1f, up.Y * size * 1.1f, up.Z * size * 1.1f, 0,
                    forward.X, forward.Y, forward.Z, 0, q.X, q.Y, q.Z, 1);
                motes[j] = new(model, new(1, 0, Sin(t * 2 + j) * .4f + .6f, 0));
            }
        if (flock != null && t > 27) Fly(t);
    }

    static float Frac(float x) => x - Floor(x);

    void BillboardAxes(out Vector3 right, out Vector3 up, out Vector3 forward)
    {
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        Vector3 At(float x, float y, float z) { var p = Vector4.Transform(new Vector4(x, y, z, 1), inverse); return V(p.X, p.Y, p.Z) / p.W; }
        var center = At(0, 0, .5f);
        right = Vector3.Normalize(At(.01f, 0, .5f) - center);
        up = Vector3.Normalize(At(0, .01f, .5f) - center);
        forward = Vector3.Normalize(Vector3.Cross(right, up));
    }

    // Rooks glide out over the gorge in the last shot, flexing and banking their wings.
    void Fly(float t)
    {
        var src = flockRest!.Vertices;
        var dst = flock!.Vertices;
        for (int k = 0; k < flockAt.Length; k++)
        {
            var (m, c) = (flockAt[k].Model, flockAt[k].Color);
            var o = m.Translation;
            float scale = m.M11;
            for (int j = 0; j < src.Length; j++)
            {
                var v = src[j];
                var b = v.Position * scale;
                float a = Abs(v.Position.Z), phase = t * (13.6f + c.X * 3) + c.Z * 31;
                float glide = S(-.46f, .49f, Sin(t * 1.73f + c.Y * 18));
                float flex = .14f + .076f * Sin(phase * .21f) + glide * .97f * Sin(phase - 1.72f * a);
                float bank = .44f * Sin(t * .81f + o.X * .07f) + .35f * glide;
                b.Y += Abs(b.Z) * Sin(flex); b.Z *= Cos(flex);
                b = V(b.X, b.Y * Cos(bank) + b.Z * Sin(bank), b.Z * Cos(bank) - b.Y * Sin(bank));
                float flight = t - 29;
                b.X += flight * (5.8f + c.Y * .63f);
                b.Y += .61f * flight + .61f * Cos(o.Z + flight * .72f) + .061f * glide * Sin(phase);
                b.Z += 3.7f * Sin(flight * .53f + o.X * .07f);
                dst[k * src.Length + j] = new(o + b, Y, Vector4.One, v.UV);
            }
        }
        flock.MarkVerticesChanged();
    }

    // Water seconds per scene second: the clock of the parcels and of the falls resolve function.
    const float WaterRate = .435f;

}
