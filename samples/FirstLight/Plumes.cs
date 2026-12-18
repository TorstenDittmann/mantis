sealed partial class Film
{
    // Each voxel covers 25 cm. R follows descending spray, G the impact jets
    // and B windborne vapour. Alpha contains the optical depth toward the sun.
    public const int VX = 224, VY = 152, VZ = 144;
    readonly List<(Vector3 center, Vector3 radius, int channel, float gain)> sources = [];
    void Cloud(Vector3 center, Vector3 radius, int channel, float gain) => sources.Add((center, radius, channel, gain));
    public byte[] BakeSpray()
    {
        byte[] pixels = new byte[4 * VX * VY * VZ];
        Parallel.For(0, VZ, z =>
        {
            foreach (var (point, size, channel, gain) in sources)
            {
                var c = (point + V(22, 36, 54)) * 4 - new Vector3(.5f);
                var radius = size * 4;
                float dz = (z - c.Z) / radius.Z;
                if (Abs(dz) >= 1) continue;
                for (int y = Math.Max(0, (int)(c.Y - radius.Y)); y <= Min(VY - 1, (int)(c.Y + radius.Y)); y++)
                {
                    float dy = (y - c.Y) / radius.Y;
                    float s = 1 - dz * dz - dy * dy;
                    if (s <= 0) continue;
                    for (int x = Math.Max(0, (int)(c.X - radius.X)); x <= Min(VX - 1, (int)(c.X + radius.X)); x++)
                    {
                        float dx = (x - c.X) / radius.X;
                        float u = Max(0, s - dx * dx);
                        int i = 4 * ((z * VY + y) * VX + x) + channel;
                        pixels[i] = (byte)Min(255, pixels[i] + Round(gain * 255 * u * u));
                    }
                }
            }
        });
        // Back-to-front integration through the volume from the upstream side.
        for (int z = 1; z < VZ; z++) for (int y = 0; y < VY - 1; y++) for (int x = 1; x < VX; x++)
        {
            int i = 4 * ((z * VY + y) * VX + x), j = i - 4 * VX * VY;
            float a = .8f * pixels[j + 3] + .12f * pixels[j + 4 * VX + 3] + .08f * pixels[j - 1];
            pixels[i + 3] = (byte)Min(255, Round(.991f * a + .037f * pixels[i] + .073f * pixels[i + 1] + .019f * pixels[i + 2]));
        }
        return pixels;
    }
}
