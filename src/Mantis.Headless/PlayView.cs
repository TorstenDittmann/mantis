using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Headless;

/// <summary>What a player knows from the picture: where the camera is, where it looks and which way the stick points.</summary>
internal readonly record struct PlayView(bool Flat, Vector3 Eye, Vector3 Look, Vector3 Ahead)
{
    /// <summary>To the right on the ground.</summary>
    public Vector3 Right => new(-Ahead.Z, 0, Ahead.X);

    public static PlayView Of(Game.Game game)
    {
        game.Output = new(1280, 720);
        var scene = game.Draw(true, 16f / 9f, 0).Shown.First();
        return scene.Canvas != null ? new(true, default, default, default) : Of(scene.ViewProjection);
    }

    /// <summary>Read the camera out of the matrix that every scene has, whatever rig made it.</summary>
    internal static PlayView Of(Matrix4x4 m)
    {
        // Clip x, y and w are zero at the eye and grow to the right, up and ahead.
        Vector3 right = new(m.M11, m.M21, m.M31), up = new(m.M12, m.M22, m.M32), ahead = new(m.M14, m.M24, m.M34);
        bool lens = ahead.LengthSquared() > 1e-8f;
        // A picture without perspective has no eye. Its depth grows ahead.
        if (!lens) ahead = Vector3.Cross(up, right);
        if (ahead.LengthSquared() < 1e-12f || up.LengthSquared() < 1e-12f) return new(false, default, -Vector3.UnitZ, -Vector3.UnitZ);
        var eye = lens ? -(right * (m.M41 / right.LengthSquared()) + up * (m.M42 / up.LengthSquared()) + ahead * (m.M44 / ahead.LengthSquared())) : default;
        (ahead, up) = (Vector3.Normalize(ahead), Vector3.Normalize(up));
        // From high above, up in the picture is ahead on the ground.
        var ground = MathF.Abs(ahead.Y) < .9f ? ahead : ahead.Y < 0 ? up : -up;
        ground.Y = 0;
        return new(false, eye, ahead, ground.LengthSquared() < 1e-6f ? -Vector3.UnitZ : Vector3.Normalize(ground));
    }

    /// <summary>
    /// The stick that goes along a way through the world, in a space that the camera sees. It has steps of a twentieth, so
    /// that a walk is a few held inputs and not another one in every tick.
    /// </summary>
    public (double X, double Y) Stick(Vector3 way, float within)
    {
        if (Flat) return (Step(way.X / within), Step(-way.Y / within));
        way.Y = 0;
        if (way.LengthSquared() < 1e-10f) return default;
        way = Vector3.Normalize(way);
        return (Step(Vector3.Dot(way, Right)), Step(Vector3.Dot(way, Ahead)));
    }

    private static double Step(float value) => Math.Clamp(Math.Round(value * 20) / 20, -1, 1);

    /// <summary>How far to turn right and up, in radians, to look at a point.</summary>
    public (float Yaw, float Pitch) Turn(Vector3 target)
    {
        var way = target - Eye;
        if (way.LengthSquared() < 1e-8f) return default;
        way = Vector3.Normalize(way);
        return (MathF.Atan2(Vector3.Dot(way, Right), Vector3.Dot(way, Ahead)), MathF.Asin(Math.Clamp(way.Y, -1, 1)) - MathF.Asin(Math.Clamp(Look.Y, -1, 1)));
    }

    /// <summary>
    /// A position in State or in a step: x, y and z, the same below a name such as at, or a list. Two numbers are x and y in a
    /// flat game and x and z on the ground.
    /// </summary>
    public static Vector3? Place(JsonNode? node, bool flat, out bool height)
    {
        height = false;
        if (node is JsonArray { Count: 2 or 3 } list)
        {
            if (Number(list[0]) is not { } a || Number(list[1]) is not { } b) return null;
            height = flat || list.Count == 3;
            return list.Count == 3 ? Number(list[2]) is { } c ? new(a, b, c) : null : flat ? new(a, b, 0) : new(a, 0, b);
        }
        if (node is not JsonObject item) return null;
        if (Number(item["x"]) is { } x)
        {
            float? y = Number(item["y"]), z = Number(item["z"]);
            height = y != null && (flat || z != null);
            if (flat) return new(x, y ?? 0, 0);
            // A game on a grid may call its second direction y.
            return z != null ? new(x, y ?? 0, z.Value) : y != null ? new(x, 0, y.Value) : null;
        }
        foreach (string name in (string[])["at", "position", "pos", "feet", "location"])
            if (Place(item[name], flat, out height) is { } at) return at;
        return null;
    }

    private static float? Number(JsonNode? node) => node is JsonValue value && value.GetValueKind() == System.Text.Json.JsonValueKind.Number
        ? float.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture) : null;
}
