using System.Numerics;

namespace Mantis.Core;

public static partial class Physics3D
{
    /// <summary>
    /// The terrain part of one character sweep. Terrain supports the center of the feet. While following, the feet
    /// stay on walkable triangles uphill and downhill. Steep triangles push the body off instead.
    /// </summary>
    private struct Footing
    {
        // Feet this close to the surface at the start of a tick have been walking on it.
        private const float Reach = .002f;
        private readonly Terrain _terrain;
        private readonly float _half;
        private TerrainWalk _walk;
        private double _clock;

        /// <summary>The feet move along the surface of the current triangle.</summary>
        public bool Following;
        /// <summary>The horizontal velocity or the position changed outside this type.</summary>
        public bool Stale;

        public readonly Vector3 Normal => _walk.Face.Normal;

        public Footing(Terrain terrain, ref Vector3 center, ref Vector3 velocity, float half, bool walking)
        {
            (_terrain, _half) = (terrain, half);
            Restart(center, velocity);
            if (!_walk.Found) return;
            float height = (float)(_walk.HeightAt(0) + half), gap = center.Y - height;
            // The ground can rise under the feet when it is edited. There is no space below it.
            if (gap < 0) center.Y = height;
            Following = walking && gap <= Reach && terrain.Walkable(_walk.Face);
            if (!Following) return;
            center.Y = height;
            velocity.Y = (float)_walk.Face.Rise(velocity);
        }

        private void Restart(Vector3 center, Vector3 velocity)
        {
            _walk = new(_terrain, (double)center.X / _terrain.CellSize, (double)center.Z / _terrain.CellSize,
                (double)velocity.X / _terrain.CellSize, (double)velocity.Z / _terrain.CellSize);
            _clock = 0;
            Stale = false;
        }

        public void Refresh(ref Vector3 center, ref Vector3 velocity)
        {
            if (!Stale) return;
            Restart(center, velocity);
            if (Following) Keep(ref velocity);
        }

        public readonly float ExitTime(float remaining) => (float)Math.Min(2, (_walk.Next - _clock) / remaining);
        public readonly float Height(float elapsed) => (float)(_walk.HeightAt(_clock + elapsed) + _half);

        /// <summary>Move from the edge of the current triangle onto the next one.</summary>
        public void Cross(ref Vector3 center, ref Vector3 velocity)
        {
            _clock = _walk.Next;
            center.Y = Height(0);
            _walk.Advance();
            Keep(ref velocity);
        }

        private void Keep(ref Vector3 velocity)
        {
            Following = _walk.Found && _terrain.Walkable(_walk.Face);
            velocity.Y = Following ? (float)_walk.Face.Rise(velocity) : 0;
        }

        /// <summary>Find where falling or flying feet meet the ground, as a fraction of the remaining time.</summary>
        public bool Land(Vector3 center, Vector3 velocity, float remaining, out float time, out float height, out Vector3 normal)
        {
            var walk = _walk;
            bool hit = walk.Sweep((double)center.Y - _half, velocity.Y, _clock, _clock + remaining, out double at, out var face, out _);
            normal = hit ? face.Normal : default;
            time = hit ? (float)Math.Clamp((at - _clock) / remaining, 0, 1) : 2;
            height = hit ? (float)(walk.HeightAt(at) + _half) : 0;
            if (hit) _landing = (walk, at);
            return hit;
        }
        private (TerrainWalk Walk, double Clock) _landing;

        /// <summary>Accept the contact that <see cref="Land"/> found. Returns whether it supports the feet.</summary>
        public bool Touch(Vector3 center, ref Vector3 velocity)
        {
            (_walk, _clock) = _landing;
            var face = _walk.Face;
            if (_terrain.Walkable(face))
            {
                // Walk at the requested horizontal speed and follow the surface.
                Following = true;
                velocity.Y = (float)face.Rise(velocity);
                return true;
            }
            // Nobody walks up a slope this steep. Drop the uphill part, then slide off the plane.
            double rise = face.Rise(velocity), slope = face.Gx * face.Gx + face.Gz * face.Gz;
            if (rise > 0) velocity -= new Vector3((float)(face.Gx * (rise / slope)), 0, (float)(face.Gz * (rise / slope)));
            var normal = face.Normal;
            velocity -= normal * MathF.Min(0, Vector3.Dot(normal, velocity));
            Stale = true;
            return Beside(center);
        }

        // On the edge between steep and walkable ground, rounding must not decide whether the feet are supported.
        private readonly bool Beside(Vector3 center)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = center.X + (i % 2 == 0 ? -Reach : Reach), z = center.Z + (i < 2 ? -Reach : Reach);
                var (u, v) = _terrain.Lattice(x, z);
                int iu = (int)Math.Floor(u), iv = (int)Math.Floor(v);
                if (_terrain.Face(iu, iv, u - iu >= v - iv, out var face) && _terrain.Walkable(face)) return true;
            }
            return false;
        }

        /// <summary>Keep to the surface after a wall or a ceiling changed the velocity.</summary>
        public void Slide(Vector3 normal, ref Vector3 velocity)
        {
            if (normal.Y > 0) Following = false;
            else if (normal.Y < 0 && _walk.Face.Rise(velocity) is > 0 and var rise)
            {
                double slope = _walk.Face.Gx * _walk.Face.Gx + _walk.Face.Gz * _walk.Face.Gz;
                velocity -= new Vector3((float)(_walk.Face.Gx * (rise / slope)), 0, (float)(_walk.Face.Gz * (rise / slope)));
            }
        }
    }
}
