using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Uniform data for wind.glsl, std140: the wind and the plant contacts of this frame, then of the last submitted one
/// for motion vectors. Per frame: velocity, gust strength and size; travel, seconds and seed; the contact count, then the
/// season's part of the year, its spread and 1, which season.glsl reads; the contacts with their radii; four strengths per vector.
/// </summary>
internal sealed class WindBuffer
{
    public const int Frame = 3 + PlantContacts.Limit + PlantContacts.Limit / 4;
    private readonly Vector4[] _data = new Vector4[2 * Frame];

    public ReadOnlySpan<byte> Bytes => MemoryMarshal.AsBytes(_data.AsSpan());
    public ReadOnlySpan<Vector4> Data => _data;

    public void Update(Scene scene)
    {
        var data = _data.AsSpan(0, Frame);
        data.Clear();
        var wind = scene.Wind;
        data[0] = wind == null ? new(0, 0, 0, 1) : new(wind.Velocity, wind.Gusts, wind.GustSize);
        data[1] = new(wind?.Travel ?? default, scene.Lighting?.EyeTime.W ?? 0, (wind?.Seed ?? 0) & 0xFFFFFF);
        var contacts = scene.PlantContacts;
        data[2] = scene.Season is { } season ? new(contacts.Length, season.Year, season.Spread, 1) : new(contacts.Length, 0, 0, 0);
        var strengths = MemoryMarshal.Cast<Vector4, float>(data[(3 + PlantContacts.Limit)..]);
        for (int i = 0; i < contacts.Length; i++)
        {
            data[3 + i] = new(contacts[i].Position, contacts[i].Radius);
            strengths[i] = contacts[i].Strength;
        }
    }

    /// <summary>The frame reached the device, so the next one moves from it.</summary>
    public void Submitted() => _data.AsSpan(0, Frame).CopyTo(_data.AsSpan(Frame));

    internal static void Validate(Scene scene)
    {
        scene.Wind?.Validate();
        scene.Season?.Validate();
        ArgumentNullException.ThrowIfNull(scene.PlantContacts);
        if (scene.PlantContacts.Length > PlantContacts.Limit)
            throw new ArgumentException($"A scene accepts at most {PlantContacts.Limit} plant contacts.");
        foreach (var c in scene.PlantContacts)
            if (!float.IsFinite(c.Position.X + c.Position.Y + c.Position.Z + c.Strength) || !(c.Radius > 0) || !float.IsFinite(c.Radius))
                throw new ArgumentException("Expected finite plant contacts with a positive radius.");
    }
}
