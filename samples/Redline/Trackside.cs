using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    struct Marker
    {
        public Vector3 Position, Velocity;
        public float Tilt, Direction;
        public bool Struck;
    }

    readonly Marker[] cones = new Marker[48];
    int markerStage = -1, knocked;
    readonly Mesh cone = Paint(Solid.Turned([new(0, 0), new(.24f, 0), new(.24f, .06f), new(.17f, .07f), new(.04f, .68f), new(0, .68f)], 12));
    readonly Mesh sleeve = Paint(Solid.Cone(.13f, .089f, .19f, 12));
    // Use the same mapped transparent pipeline as the dust. The former plain
    // PBR box compiled a new shader on the first lock-up of the stage.
    readonly Mesh rubberMark = Tread();
    static Mesh Tread()
    {
        var plane = Solid.Plane(.193f, .43f).With(new(new(.021f, .013f, .008f, .34f), 0, 1));
        return new(plane.Vertices, plane.Indices)
        {
            Material = plane.Material,
            Maps = new SurfaceMaps(new TextureMap(new Atlas(1, 1, [255, 255, 255, 255])), Alpha: AlphaMode.Blend),
            Uv1 = new Vector2[plane.Vertices.Length]
        };
    }

    readonly DynamicInstances?[] clouds = new DynamicInstances?[39];
    readonly DynamicInstances chips = new(8);
    readonly (float Depth, Instance Card)[] sortedCloud = new (float, Instance)[38];

    void Spray(Scene scene, float blend, Vector3 pos, Vector3 axis, Vector3 eye, Vector3 up, float slope)
    {
        // Keep roughly the same total opacity with fewer overlapping layers.
        // There are 38 unique emission phases before particles repeat.
        int samples = _detail switch { Detail.Low => 14, Detail.Medium => 18, Detail.Ultra => 38, _ => 22 };
        int count = 0;
        Vector3 right = new(-axis.Z, 0, axis.X);
        float strength = Math.Clamp(.23f + car.Skid * 1.2f + (car.Loose || car.Slide ? .42f : 0), .23f, 1);
        float density = (.12f + .35f * strength) * Math.Clamp((car.Speed - 8) * .17f, 0, 1);
        bool paved = car.Stage == 1 && !car.Loose;
        if (paved) density *= Math.Clamp((car.Skid - .17f) * 1.22f, 0, .65f);
        Vector3 tint = car.Stage switch { 1 when paved => new(.66f, .65f, .63f), 2 => new(.27f, .13f, .068f), _ => new(.76f, .563f, .392f) };
        for (int i = 0; i < samples; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float t = ((Tick + blend + i * 17) % 38) / 38;
            float trail = 1.72f + t * Min(11, car.Speed * .49f);
            float spread = .85f + t * (1.1f + .66f * Sin(7 * i));
            // Both wakes start behind the contact patches even in a bend.
            Vector3 p = pos - axis * trail + right * (side * spread + .13f * Sin(i * 13))
                + Vector3.UnitY * (.12f + .94f * t * t + (.11f + .34f * t) * Cos(11 * i) - slope * trail);
            if (i < chips.Count)
            {
                float age = t * .36f;
                float distance = 1.55f + age * car.Speed * .79f;
                var stone = pos - axis * distance + right * (side * (.87f + 1.13f * age))
                    + Vector3.UnitY * (.045f + age * (1.82f - 4.905f * age) - slope * distance);
                chips[i] = new(CreateScale(.012f + .009f * Sin(i)) * CreateTranslation(stone), new(.22f, .16f, .092f, 1));
            }
            float d2 = Vector3.DistanceSquared(eye, p);
            float radius = (.36f + 2.26f * t) * (.7f + .55f * strength);
            float opacity = density * (1 - t) * Math.Clamp((d2 - 1) * .13f, 0, 1) * (44f / samples);
            var bounds = new Vector3(radius);
            if (opacity < .003f || !Geometry.Visible(p - bounds, p + bounds, scene.ViewProjection)) continue;
            var transform = CreateScale(radius, radius * .79f, 1) * CreateRotationZ(i * 1.86f + side * t) * CreateBillboard(p, eye, up, axis);
            int j = count++;
            while (j > 0 && sortedCloud[j - 1].Depth < d2)
            {
                sortedCloud[j] = sortedCloud[j - 1];
                j--;
            }
            sortedCloud[j] = (d2, new(transform, new Vector4(tint, opacity)));
        }
        if (!paved) scene.Batches.Add(chips.Bind(dust, RenderPass.Color));
        if (count == 0) return;
        var cloud = clouds[count] ??= new DynamicInstances(count);
        for (int i = 0; i < count; i++) cloud[i] = sortedCloud[i].Card;
        scene.Batches.Add(cloud.Bind(mist, RenderPass.Transparent) with { SoftDistance = .28f });
    }
    const int TreadLimit = 240;
    readonly Matrix4x4[] tracks = new Matrix4x4[TreadLimit];
    // A bound instance buffer has a fixed draw count. Reuse the same storage for
    // each visible count, allocating only when the car first reaches that count.
    readonly DynamicInstances?[] trails = new DynamicInstances?[TreadLimit + 1];
    readonly DynamicInstances coneBases = new(12), coneBands = new(12);
    readonly (Batch Bases, Batch Bands, bool Struck)[] gates = new (Batch, Batch, bool)[4];
    int marks;
    void SetMarkers()
    {
        markerStage = car.Stage;
        knocked = marks = 0;
        for (int i = 0; i < cones.Length; i++)
        {
            float station = GateAt(car.Stage, i / 12) + (i % 6 + 1) * 2;
            float side = (i / 6 % 2 == 0 ? -1 : 1) * 4.35f;
            cones[i] = new Marker { Position = At(station, side, Rise(station, side)) };
        }
        // Intact gates can stay in the cached sun tiles. Never edit a
        // published transform array when a cone moves or the race resets.
        for (int gate = 0; gate < gates.Length; gate++)
        {
            var bases = new Instance[12];
            var bands = new Instance[12];
            for (int i = 0; i < 12; i++)
            {
                var frame = MapPose(CreateTranslation(cones[gate * 12 + i].Position));
                bases[i] = new(frame, Ember);
                bands[i] = new(CreateTranslation(0, .37f, 0) * frame, Snow);
            }
            gates[gate] = (new(cone, bases) { StaticTransforms = true }, new(sleeve, bands) { StaticTransforms = true }, false);
        }
    }

    void TracksideTick()
    {
        if (markerStage != car.Stage) SetMarkers();
        var forward = new Vector3(Sin(car.Heading), 0, -Cos(car.Heading));
        var right = new Vector3(-forward.Z, 0, forward.X);
        var position = new Vector3(car.X, car.BodyY, -car.S);
        for (int i = 0; i < cones.Length; i++)
        {
            ref var m = ref cones[i];
            var offset = m.Position - position;
            if (!m.Struck && Abs(Vector3.Dot(offset, right)) < 1.132f && Abs(Vector3.Dot(offset, forward)) < 2.14f)
            {
                m.Struck = true;
                gates[i / 12].Struck = true;
                knocked++;
                m.Direction = car.Heading + CopySign(.86f, Vector3.Dot(offset, right));
                m.Velocity = forward * car.Speed * .42f + right * CopySign(2.1f, Vector3.Dot(offset, right)) + Vector3.UnitY * Min(4, .6f + Abs(car.Speed) * .15f);
                Emit(new("cone", "marker"));
            }
            if (!m.Struck || m.Tilt >= PI / 2 && m.Velocity == Vector3.Zero) continue;
            m.Tilt = Min(PI / 2, m.Tilt + .068f);
            m.Velocity.Y -= 9.81f / 60;
            m.Position += m.Velocity / 60;
            float station = -m.Position.Z;
            float floor = Height(station) + Rise(station, m.Position.X - Road(station)) + .213f * Sin(m.Tilt);
            if (m.Position.Y <= floor)
            {
                m.Position.Y = floor;
                m.Velocity *= new Vector3(.82f, -.31f, .82f);
                if (m.Velocity.LengthSquared() < .042f) m.Velocity = default;
            }
        }
        if (!car.Tumbling && Abs(car.Speed) > 5 && (car.Slide || car.Brake || car.Skid > .22f))
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var spot = position - forward * 1.26f + right * (side * .86f);
                spot.Y = car.Hubs[side < 0 ? 2 : 3] + .012f;
                tracks[marks++ % tracks.Length] = CreateRotationX(car.Pitch) * CreateRotationY(-car.Course) * CreateTranslation(spot);
            }
        }
    }

    void DrawTrackside(Scene scene)
    {
        if (markerStage != car.Stage) return;
        // One gate at most in view. Submit its 12 cones together so that a
        // knocked-over one and its band never disappear independently.
        for (int gate = 0; gate < cones.Length; gate += 12)
        {
            float ahead = GateAt(car.Stage, gate / 12) - car.S;
            if (ahead < -95 || ahead > 215) continue;
            ref readonly var intact = ref gates[gate / 12];
            if (!intact.Struck)
            {
                scene.Batches.Add(intact.Bases);
                scene.Batches.Add(intact.Bands);
                break;
            }
            for (int i = 0; i < 12; i++)
            {
                ref var marker = ref cones[gate + i];
                var frame = MapPose(CreateRotationX(-marker.Tilt) * CreateRotationY(-marker.Direction) * CreateTranslation(marker.Position));
                coneBases[i] = new(frame, Ember);
                coneBands[i] = new(CreateTranslation(0, .37f, 0) * frame, Snow);
            }
            scene.Batches.Add(coneBases.Bind(cone));
            scene.Batches.Add(coneBands.Bind(sleeve));
            break;
        }
        if (marks == 0) return;
        Span<int> visible = stackalloc int[TreadLimit];
        int count = 0;
        for (int i = 0; i < Math.Min(marks, tracks.Length); i++)
            if (Abs(tracks[i].M43 + car.S) < 55) visible[count++] = i;
        if (count == 0) return;
        var treads = trails[count] ??= new DynamicInstances(count);
        for (int i = 0; i < count; i++) treads[i] = new(MapPose(tracks[visible[i]]), Vector4.One);
        scene.Batches.Add(treads.Bind(rubberMark, RenderPass.Transparent));
    }
}
