// Motion the original Metal vertex shader added on the GPU. Grass and sorrel sway in the vertex
// function in Art/wind.glsl, and the falls' water parcels fly in Art/parcels.glsl. The falling
// leaves, pollen and rooks still run on the CPU at presentation time and update instance
// transforms or small dynamic meshes. Nothing here touches the simulation.
partial class Film
{
    DynamicInstances? leafFall;
    Batch leaves;
    Instance[] leafRest = [], parcels = [];
    const int PollenBlock = 256, WingSpans = 72;
    readonly record struct Mote(Vector3 Center, float Size, Vector2 Phase);
    Mote[] pollen = [];
    DynamicInstances[] motes = [];
    Mesh? flock, flockRest;
    Instance[] flockAt = [];
    readonly Instance[] flockOrigin = [one];

    void PrepareMotion()
    {
        foreach (var b in place)
        {
            int kind = kinds[b.Mesh];
            if (kind == 20) { leafRest = b.Instances; leafFall = new(b.Instances); leaves = leafFall.Bind(Dress(b.Mesh), RenderPass.Color); }
            else if (kind == 7)
            {
                pollen = b.Instances.Select((m, j) => new Mote(m.Model.Translation, m.Model.M11, new(Cos(j), Sin(j)))).ToArray();
                motes = new DynamicInstances[(pollen.Length + PollenBlock - 1) / PollenBlock];
                for (int i = 0; i < motes.Length; i++) motes[i] = new(PollenBlock);
            }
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
        if (!Forest) return;
        // Copper beech leaves tumble down through the light.
        if (leafFall != null)
        {
            for (int i = 0; i < leafRest.Length; i++)
            {
                var (m, c) = (leafRest[i].Model, leafRest[i].Color);
                var o = m.Translation;
                float a = Frac(o.Y + t * (.055f + .046f * c.X));
                float gust = 2.86f * t + o.Z + c.Z * 18;
                float twist = 3.4f * Sin(gust * .61f) + 2.3f * t;
                var spin = CreateRotationZ(-twist) * CreateRotationX(gust);
                var linear = m; linear.Translation = Vector3.Zero;
                var at = V(o.X, 8.3f - 9.2f * a + .15f * Cos(gust), o.Z) + V(2.8f * a + .54f * Sin(gust * .49f), 0, .41f * Cos(twist * .58f));
                var model = linear * spin; model.Translation = at;
                leafFall[i] = leafRest[i] with { Model = model };
            }
            scene.Batches.Add(leaves);
        }
        Drift(from);
        if (flock != null && t >= 27) Fly(t);
    }

    static float Frac(float x) => x - Floor(x);

    // A shared oscillation for each axis, offset by a phase baked into every mote.
    // The camera has no roll. Its projection columns give the billboard axes directly.
    void Drift(Vector3 from)
    {
        var vp = scene.ViewProjection;
        var right = Vector3.Normalize(V(vp.M11, vp.M21, vp.M31));
        var up = Vector3.Normalize(V(vp.M12, vp.M22, vp.M32));
        var forward = V(vp.M14, vp.M24, vp.M34);
        static Vector2 Wave(float a) => new(Sin(a), Cos(a));
        var sway = .55f * Wave(time * .53f);
        var lift = .38f * new Vector2(Cos(time * .69f), -Sin(time * .69f));
        var drift = Wave(time * .43f);
        var glint = .4f * Wave(time * 2);
        int count = 0;
        foreach (var mote in pollen)
        {
            var p = mote.Phase;
            var q = mote.Center + V(Vector2.Dot(sway, p), Vector2.Dot(lift, p), Vector2.Dot(drift, p));
            if (!InView(q, .06f)) continue;
            float depth = Vector3.Dot(q - from, forward);
            if (depth <= .12f) continue;
            // Soften only the glints outside the shot's focus band. A wider
            // disc spreads the same light across more pixels near the lens.
            float blur = 1 + aperture * (1 - S(.12f, focus, depth));
            float size = Min(mote.Size, .0035f * depth) * 1.98f * blur;
            float alpha = S(.12f, .85f, depth) / (blur * blur);
            var model = new Matrix4x4(
                right.X * size, right.Y * size, right.Z * size, 0,
                up.X * size, up.Y * size, up.Z * size, 0,
                -forward.X, -forward.Y, -forward.Z, 0, q.X, q.Y, q.Z, 1);
            var block = motes[count / PollenBlock];
            block[count++ % PollenBlock] = new(model, new(alpha, 0, .6f + Vector2.Dot(glint, p), 0));
        }
        // Fill the last block behind the camera so a turn cannot leave old glints on screen.
        var hidden = new Instance(CreateTranslation(from - forward), Vector4.Zero);
        while (count % PollenBlock != 0) motes[count / PollenBlock][count++ % PollenBlock] = hidden;
        for (int i = 0; i < count / PollenBlock; i++)
            scene.Batches.Add(motes[i].Bind(moteMesh!, RenderPass.Transparent) with { SoftDistance = .2f });
    }

    // Rooks glide out over the gorge in the last shot, flexing and banking their wings.
    void Fly(float t)
    {
        var src = flockRest!.Vertices;
        var dst = flock!.Vertices;
        float flight = t - 29;
        // The camera holds indefinitely after sunrise. Stop updating the flock
        // once even the last bird is beyond the frame, including on an orbit.
        bool visible = false;
        foreach (var bird in flockAt)
        {
            var at = bird.Model.Translation + V(flight * (5.8f + bird.Color.Y * .63f), .61f * flight, 0);
            if (InView(at, 5.5f)) { visible = true; break; }
        }
        if (!visible) return;
        for (int k = 0; k < flockAt.Length; k++)
        {
            var (m, c) = (flockAt[k].Model, flockAt[k].Color);
            var o = m.Translation;
            float scale = m.M11;
            float phase = t * (13.6f + c.X * 3) + c.Z * 31;
            float glide = S(-.46f, .49f, Sin(t * 1.73f + c.Y * 18));
            float rest = .14f + .076f * Sin(phase * .21f);
            float turn = flight * .53f + o.X * .07f, climb = o.Z + flight * .72f;
            float speed = 5.8f + c.Y * .63f;
            var center = o + V(flight * speed, .61f * flight + .61f * Cos(climb) + .061f * glide * Sin(phase), 3.7f * Sin(turn));
            // Face the tangent of the flight path and lean into the turn.
            float yaw = -Atan2(3.7f * .53f * Cos(turn), speed);
            float pitch = Atan2(.61f - .61f * .72f * Sin(climb), speed);
            float bank = -.29f * Sin(turn) + .11f * Sin(phase * .21f);
            var pose = CreateRotationX(bank) * CreateRotationZ(pitch) * CreateRotationY(yaw) * CreateTranslation(center);
            // All six vertices along one wing chord share the same bend.
            for (int column = 0; column <= WingSpans; column++)
            {
                float z = src[column].Position.Z;
                float flex = rest + glide * .97f * Sin(phase - 1.72f * Abs(z));
                var (sin, cos) = SinCos(flex);
                for (int j = column; j < src.Length; j += WingSpans + 1)
                {
                    var v = src[j];
                    var b = V(v.Position.X, v.Position.Y + Abs(z) * sin, z * cos);
                    dst[k * src.Length + j] = new(Vector3.Transform(b * scale, pose), Y, Vector4.One, v.UV);
                }
            }
        }
        flock.MarkVerticesChanged();
        scene.Batches.Add(new(flock, flockOrigin) { Passes = RenderPass.Color });
    }

    // Water seconds per scene second: the clock of the parcels and of the falls resolve function.
    const float WaterRate = .435f;

}
