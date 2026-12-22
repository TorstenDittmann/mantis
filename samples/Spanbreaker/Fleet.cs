namespace MantisProject;

// Cars that belong to the race instead of the film's schedule. The film's models, trims and tail lights are reused.
internal sealed partial class Traffic
{
    private Dictionary<CarKind, int[]>? garage;
    private int[] taken = [];

    /// <summary>Every car near the camera, with its tail light and the dark patch below it.</summary>
    public void DrawQueue(Scene scene, Race race, float time, double near, LocalLight[] lights, float origin)
    {
        garage ??= new()
        {
            [CarKind.Cab] = Bays("cab"), [CarKind.Saloon] = Bays("saloon"), [CarKind.Van] = Bays("van")
        };
        static int[] Bays(string model) => [.. Enumerable.Range(0, Vehicles.Length).Where(i => Vehicles[i].Model == model)];
        if (taken.Length == 0) taken = new int[Vehicles.Length];
        Array.Clear(taken);
        var off = LocalLight.Point(Vector3.Zero, Vector3.Zero, 1);
        for (int i = 0; i < Vehicles.Length; i++)
        {
            lights[14 + i] = off;
            contact.Put(CreateScale(.001f) * CreateTranslation(0, -90, 0), i);
        }
        int lap = Course.Lap(near);
        for (int i = 0; i < race.Cars.Length; i++)
        {
            var car = race.Cars[i];
            if (car.Start > near + 330 || Math.Min(car.Stop, car.Start + MantisProject.Car.Cruise * time + 1) < near - 60) continue;
            var (s, z, halt) = car.At(time);
            // The tunnel hides what drives on the next lap.
            if (s < near - 60 || s > near + 330 || Course.Lap(s) != lap) continue;
            // A car keeps its bay while it is in sight, so its paint never changes.
            var bays = garage[car.Kind];
            int bay = -1;
            for (int n = 0; n < bays.Length && bay < 0; n++)
                if (taken[bays[(i + n) % bays.Length]] == 0) bay = bays[(i + n) % bays.Length];
            if (bay < 0) continue;
            taken[bay] = 1;
            var pos = V(Course.X(s) - origin, 0, z);
            var turn = CreateRotationY(car.Turn);
            contact.Put(CreateScale(car.HalfLength * 2.42f, 1, (car.Width - .9f * Abs(car.Turn)) * 2.82f) * turn * CreateTranslation(pos + Y * .016f), new(.76f, 0, 0, 1), bay);
            // Parked cars blink. Nobody is coming back for them.
            float blink = car.Speed > 0 ? 1 + 2.4f * halt : (time * 1.4f + i * .37f) % 1 < .5f ? 2.6f : .12f;
            var tint = car.Speed > 0 ? V(2.65f, .035f, .018f) : V(3.4f, 1.1f, .05f);
            lights[14 + bay] = LocalLight.Point(pos + Vector3.Transform(V(-car.HalfLength - .12f, .52f, 0), turn), tint * blink, 3.4f);
            cars[bay].Put(turn * CreateTranslation(pos));
            var extent = V(car.HalfLength + 1, 4, car.HalfLength + 1);
            if (!Geometry.Visible(pos - extent, pos + extent, scene.ViewProjection)
                && scene.Lighting is { } sun && !Geometry.Visible(pos - extent, pos + extent, sun.LightViewProjection)) continue;
            cars[bay].Draw(scene);
        }
    }

    /// <summary>The shadows below one motorcycle: the machine and both tires.</summary>
    public static void Shade(Rig shadow, in Ride p, float opacity, int first)
    {
        var ground = (p.Rear with { Y = .016f }) - Z * (Radius * Sin(p.Bank));
        var align = CreateRotationY(p.Yaw) * CreateTranslation(ground);
        shadow.Put(CreateScale(2.74f, 1, .95f) * CreateTranslation(.72f, 0, 0) * align, new(.58f * opacity, 0, 0, 1), first);
        shadow.Put(CreateScale(.74f, 1, .39f) * align, new(.94f * opacity, 0, 0, 1), first + 1);
        shadow.Put(CreateScale(.6f, 1, .32f) * CreateTranslation(Wheelbase, 0, 0) * align, new(.91f * opacity, 0, 0, 1), first + 2);
    }

    /// <summary>The film's shadow material on as many quads as the field needs.</summary>
    public Rig Shadows(int count) => new("fieldShadow", contact.Meshes, count);

    /// <summary>Trains, shuttles and the avenues below, which run on the race's own clock.</summary>
    public void DrawCity(Scene scene, float seconds, float x, float origin)
    {
        for (int i = 0; i < contactSpare; i++) contact.Put(CreateScale(.001f) * CreateTranslation(0, -90, 0), Vehicles.Length + i);
        contact.Draw(scene, RenderPass.Transparent);
        for (int j = 0; j < 2; j++) for (int i = 0; i < 5; i++)
        {
            // Two services race the riders and two come the other way.
            float speed = j == 0 ? -31 : 49, span = 1100;
            float u = speed * seconds - i * 19.86f * Sign(speed) - x;
            float at = x + u - span * Floor(u / span + .5f);
            train.Put(CreateRotationY(j * PI) * CreateTranslation(at - origin, 6.33f + 7 * j, -22 - 5 * j), 5 * j + i);
        }
        train.Draw(scene, RenderPass.Color);
        Commuters(scene, seconds, origin);
        for (int i = 0; i < 12; i++)
        {
            int sign = i % 2 == 0 ? -1 : 1;
            float u = i * 131 + seconds * (sign * 22f + 6) - x, span = 1500;
            float at = x + u - span * Floor(u / span + .5f);
            shuttle.Put(CreateRotationY(sign < 0 ? PI : 0) * CreateTranslation(at - origin, 15 + 6 * (i % 4) + .47f * Sin(seconds + i), sign * (17 + i * 2)), i);
        }
        shuttle.Draw(scene, RenderPass.Color);
        portals.Draw(scene);
    }
    private const int contactSpare = 3;
}
