partial class Film
{
    // Spray sources along each jet and at every strike. R follows descending spray,
    // G the impact jets and B windborne vapour. Look.cs gathers the mist volumes from them.
    readonly List<(Vector3 center, Vector3 radius, int channel, float gain)> sources = [];
    void Cloud(Vector3 center, Vector3 radius, int channel, float gain) => sources.Add((center, radius, channel, gain));
}
