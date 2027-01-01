// The hair as the film first drew it, one vertex at a time, against the ribbons it draws now.
partial class Film
{
    internal void CheckHair()
    {
        float place = 0, turn = 0;
        int frames = 0;
        long posed = 0, built = 0;
        void Compare()
        {
            var drawn = hair.Mesh.Skin!.Deformed();
            var (low, high) = (hair.Mesh.Skin.Min, hair.Mesh.Skin.Max);
            for (int i = 0; i < Strands * Steps; i++)
            {
                int strand = i / Steps, j = i % Steps, guide = strand / Fibres, knot = W * N + guide * Steps + j;
                float v = j / (Steps - 1f), w = .0023f * (1 - .89f * v);
                var tangent = Vector3.Normalize(cloth[knot + (j < Steps - 1 ? 1 : 0)] - cloth[knot - (j > 0 ? 1 : 0)] + Y * .00001f);
                var axis = radial(strand * 2.4f + v * .61f);
                var center = cloth[knot] + axis * (.0053f + .007f * v + .004f * Sin(strand * 2.2f + v * 14 - time * 3.41f))
                    + X * (.009f * v * Sin(12 * v + guide * .34f - time * 3.8f));
                var normal = Vector3.TransformNormal(Vector3.Normalize(Vector3.Cross(axis, tangent) + Y * 1e-7f), chest);
                var along = Vector3.TransformNormal(tangent, chest);
                for (int edge = 0; edge < 2; edge++)
                {
                    var made = drawn[i * 2 + edge];
                    place = Max(place, Vector3.Distance(made.Position, Vector3.Transform(center + axis * (edge == 0 ? -w : w), chest)));
                    turn = Max(turn, Max(Vector3.Distance(made.Normal, normal), Vector3.Distance(new(made.Color.X, made.Color.Y, made.Color.Z), along)));
                    if (made.Color.W != 1 || made.UV != new Vector2(strand, v)) throw new Exception("Hair inputs changed");
                    if (Vector3.Min(made.Position, low) != low || Vector3.Max(made.Position, high) != high) throw new Exception("Hair outside its bounds");
                }
            }
            frames++;
        }
        foreach (int tick in new[] { 0, 300, 806, 1500, 1860 })
        {
            Jump(tick);
            for (int i = 0; i < 20; i++)
            {
                Step();
                Draw(true, 16f / 9, 0, 1);
                Compare();
            }
        }
        // The interpolated pose: a draw between two ticks leaves the ribbons at its own points.
        var still = hair.Mesh.Skin!.Deformed().Select(v => v.Position).ToArray();
        ulong revision = hair.Mesh.Skin.Revision;
        Draw(true, 16f / 9, 0, .5f);
        if (hair.Mesh.Skin.Revision == revision || hair.Mesh.Skin.Deformed().Select(v => v.Position).SequenceEqual(still)) throw new Exception("Hair ignores the blend");
        for (int i = 0; i < 400; i++)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            hair.Pose(cloth.AsSpan(W * N), chest, i, i);
            long middle = System.Diagnostics.Stopwatch.GetTimestamp();
            hair.Expand();
            if (i >= 100) (posed, built) = (posed + middle - start, built + System.Diagnostics.Stopwatch.GetTimestamp() - middle);
        }
        double Micros(long ticks) => ticks * 1e6 / System.Diagnostics.Stopwatch.Frequency / 300;
        Console.WriteLine($"{frames} frames of hair within {place * 1e6:F2} micrometres and {turn:E1} of a unit direction");
        Console.WriteLine($"A draw takes {Micros(posed):F0} microseconds on the CPU. Building every vertex there takes {Micros(built):F0} more.");
        if (place > 5e-6f || turn > 1e-3f) throw new Exception("The ribbons moved");
    }
}
