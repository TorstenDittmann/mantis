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
    readonly Mesh rubberMark = Solid.Box(new(.193f, .003f, .43f)).With(new(new(.021f, .013f, .008f, .34f), 0, 1));
    readonly Matrix4x4[] tracks = new Matrix4x4[240];
    int marks;
    void SetMarkers()
    {
        markerStage = car.Stage;
        knocked = marks = 0;
        for (int i = 0; i < cones.Length; i++)
        {
            float station = (i / 12) * 600 + (i % 6 + 1) * 2;
            float side = (i / 6 % 2 == 0 ? -1 : 1) * 4.35f;
            cones[i] = new Marker { Position = At(station, side, Rise(station, side)) };
        }
    }

    void TracksideTick()
    {
        if (markerStage != car.Stage) SetMarkers();
        var forward = new Vector3(Sin(car.Heading), 0, -Cos(car.Heading));
        var right = new Vector3(-forward.Z, 0, forward.X);
        var position = new Vector3(car.X, car.BodyY, -car.S);
        foreach (ref Marker m in cones.AsSpan())
        {
            var offset = m.Position - position;
            if (!m.Struck && Abs(Vector3.Dot(offset, right)) < 1.132f && Abs(Vector3.Dot(offset, forward)) < 2.14f)
            {
                m.Struck = true;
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
        List<Instance> baseParts = [], bands = [], treads = [];
        foreach (var marker in cones)
        {
            float ahead = -marker.Position.Z - car.S;
            if (ahead < -65 || ahead > 200) continue;
            var frame = CreateRotationX(-marker.Tilt) * CreateRotationY(-marker.Direction) * CreateTranslation(marker.Position);
            baseParts.Add(new(frame, Ember));
            bands.Add(new(CreateTranslation(0, .37f, 0) * frame, Snow));
        }
        if (baseParts.Count > 0)
        {
            scene.Batches.Add(new(cone, [.. baseParts]));
            scene.Batches.Add(new(sleeve, [.. bands]));
        }
        for (int i = 0; i < Math.Min(marks, tracks.Length); i++)
            if (Abs(tracks[i].M43 + car.S) < 55) treads.Add(new(tracks[i], Vector4.One));
        if (treads.Count > 0) scene.Batches.Add(new(rubberMark, [.. treads]) { Passes = RenderPass.Transparent });
    }
}
