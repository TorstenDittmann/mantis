using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

public sealed partial class SoftWorld
{
    private const float MaxSpeed = 200;

    private int[] _parent = [];

    /// <summary>Advance one fixed tick. Call it right before <see cref="RigidWorld.Step"/> with the same time.</summary>
    public void Step(float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        WakeDisturbed(seconds);
        foreach (var b in _bodies)
        {
            if (b.Out) continue;
            for (int i = 0; i < b.Count; i++) b.Before[i] = b.X[i].AsVector3();
        }
        FindContacts(seconds);

        float h = seconds / Substeps;
        for (int step = 1; step <= Substeps; step++)
        {
            foreach (var b in _bodies)
                if (!b.Out && !b.Sleeping) Move(b, h);
            foreach (ref var proxy in _proxies.AsSpan(0, _proxyCount))
            {
                if (proxy.Still) continue;
                proxy.Velocity += Scale(proxy.Pull, h);
                proxy.Spin += Scale(proxy.Twist, h);
                proxy.Center += Scale(proxy.Velocity, h);
                proxy.Rotation = Integrate(proxy.Rotation, proxy.Spin, h);
                proxy.Turn = default;
            }
            foreach (var b in _bodies)
                if (!b.Out && !b.Sleeping) Shape(b, h);
            SolveHolds(h, step / (float)Substeps);
            foreach (ref var touch in _touches.AsSpan(0, _touchCount)) Solve(ref touch, h, step);
            foreach (ref var proxy in _proxies.AsSpan(0, _proxyCount))
                if (proxy.Turn != Vector3.Zero) proxy.Rotation = Integrate(proxy.Rotation, proxy.Turn, 1);
            foreach (var b in _bodies)
                if (!b.Out && !b.Sleeping) Finish(b, h, _world.RollingResistance);
        }

        foreach (ref var proxy in _proxies.AsSpan(0, _proxyCount))
            if (!proxy.Still && proxy.InverseMass > 0) _world.PushSoftly(proxy.Id, Scale(proxy.Impulse, 1 / seconds), Scale(proxy.Angular, 1 / seconds));
        foreach (ref var hold in CollectionsMarshal.AsSpan(_holds))
            if (hold.Rigid < 0) hold.Anchor = hold.Next;
        Report();
        Rest(seconds);
        foreach (var b in _bodies) (b.Pull, b.Fits) = (default, b.Fits && b.Sleeping);
        Tick++;
    }

    private void Move(Body b, float h)
    {
        var fall = new Vector4(Scale(_world.Gravity + b.Pull, h), 0).AsVector128();
        for (int i = 0; i < b.Count; i++)
        {
            b.Start[i] = b.X[i];
            b.X[i] += (b.V[i] + fall) * h;
        }
    }

    private static void Finish(Body b, float h, float rolling)
    {
        var back = Vector128.Create(1 / h, 1 / h, 1 / h, 0);
        for (int i = 0; i < b.Count; i++) b.V[i] = (b.X[i] - b.Start[i]) * back;
        // Slow what the points do against the body as a whole.
        float slow = 1 - 1 / (1 + b.Material.Damping * h), pressed = b.Pressed;
        b.Pressed = 0;
        if (slow > 0 || pressed > 0)
        {
            var (center, velocity, spin) = b.Motion();
            // What lies on something also resists rolling, or a ball would never come to rest.
            float turns = Length(b.Momentum), hold = pressed * rolling;
            if (hold > 0)
            {
                var stop = Scale(spin, turns > hold ? hold / turns : 1);
                for (int i = 0; i < b.Count; i++) b.V[i] -= new Vector4(Cross(stop, b.X[i].AsVector3() - center), 0).AsVector128();
                spin -= stop;
            }
            for (int i = 0; i < b.Count; i++)
            {
                var v = b.V[i].AsVector3();
                v += Scale(velocity + Cross(spin, b.X[i].AsVector3() - center) - v, slow);
                b.V[i] = new Vector4(v, 0).AsVector128();
            }
        }
        for (int i = 0; i < b.Count; i++)
        {
            var v = b.V[i].AsVector3();
            float fast = Dot(v, v);
            if (fast > MaxSpeed * MaxSpeed) b.V[i] = new Vector4(Scale(v, MaxSpeed / MathF.Sqrt(fast)), 0).AsVector128();
        }
    }

    // One pass over the tetrahedra. The first constraint shrinks the lengths of a tetrahedron with the strength of the material, and the
    // second one returns it to its volume, so both balance in the shape at rest.
    private static void Shape(Body b, float h)
    {
        var material = b.Material;
        // Young's modulus is Firmness · density · g, and a third of it resists shear when the volume cannot change.
        float shear = material.Firmness * material.Density * (9.81f / 3);
        var soft = Vector128.Create(1 / (MathF.Max(shear, 1e-9f) * h * h));
        // Gives in by a fiftieth, which keeps a tetrahedron that was squashed flat from exploding.
        var ease = Vector128.Create(.02f / material.Density);
        var brake = Vector128.Create(.4f);
        ref var old = ref MemoryMarshal.GetArrayDataReference(b.Start);
        ref var x = ref MemoryMarshal.GetArrayDataReference(b.X);
        foreach (ref readonly var q in b.Design.Quads.AsSpan())
        {
            Load(ref x, q.A, out var ax, out var ay, out var az, out var aw);
            Load(ref x, q.B, out var bx, out var by, out var bz, out var bw);
            Load(ref x, q.C, out var cx, out var cy, out var cz, out var cw);
            Load(ref x, q.D, out var dx, out var dy, out var dz, out var dw);

            Stretch(q, bx - ax, cx - ax, dx - ax, out var fx0, out var fx1, out var fx2);
            Stretch(q, by - ay, cy - ay, dy - ay, out var fy0, out var fy1, out var fy2);
            Stretch(q, bz - az, cz - az, dz - az, out var fz0, out var fz1, out var fz2);
            var square = fx0 * fx0 + fx1 * fx1 + fx2 * fx2 + (fy0 * fy0 + fy1 * fy1 + fy2 * fy2) + (fz0 * fz0 + fz1 * fz1 + fz2 * fz2);
            // The gradients, times the root of the square. That root cancels in the end.
            Along(q, fx0, fx1, fx2, out var gx1, out var gx2, out var gx3);
            Along(q, fy0, fy1, fy2, out var gy1, out var gy2, out var gy3);
            Along(q, fz0, fz1, fz2, out var gz1, out var gz2, out var gz3);
            Vector128<float> gx0 = -(gx1 + gx2 + gx3), gy0 = -(gy1 + gy2 + gy3), gz0 = -(gz1 + gz2 + gz3);
            var give = aw * (gx0 * gx0 + gy0 * gy0 + gz0 * gz0) + bw * (gx1 * gx1 + gy1 * gy1 + gz1 * gz1)
                + (cw * (gx2 * gx2 + gy2 * gy2 + gz2 * gz2) + dw * (gx3 * gx3 + gy3 * gy3 + gz3 * gz3));
            var pull = -square / (give + soft * q.Volume * square);
            Vector128<float> pa = pull * aw, pb = pull * bw, pc = pull * cw, pd = pull * dw;
            ax += pa * gx0; ay += pa * gy0; az += pa * gz0;
            bx += pb * gx1; by += pb * gy1; bz += pb * gz1;
            cx += pc * gx2; cy += pc * gy2; cz += pc * gz2;
            dx += pd * gx3; dy += pd * gy3; dz += pd * gz3;

            Stretch(q, bx - ax, cx - ax, dx - ax, out fx0, out fx1, out fx2);
            Stretch(q, by - ay, cy - ay, dy - ay, out fy0, out fy1, out fy2);
            Stretch(q, bz - az, cz - az, dz - az, out fz0, out fz1, out fz2);
            // The cross products of the columns.
            Vector128<float> kx0 = fy1 * fz2 - fz1 * fy2, ky0 = fz1 * fx2 - fx1 * fz2, kz0 = fx1 * fy2 - fy1 * fx2;
            Vector128<float> kx1 = fy2 * fz0 - fz2 * fy0, ky1 = fz2 * fx0 - fx2 * fz0, kz1 = fx2 * fy0 - fy2 * fx0;
            Vector128<float> kx2 = fy0 * fz1 - fz0 * fy1, ky2 = fz0 * fx1 - fx0 * fz1, kz2 = fx0 * fy1 - fy0 * fx1;
            var off = fx0 * kx0 + fy0 * ky0 + fz0 * kz0 - Vector128<float>.One;
            Along(q, kx0, kx1, kx2, out gx1, out gx2, out gx3);
            Along(q, ky0, ky1, ky2, out gy1, out gy2, out gy3);
            Along(q, kz0, kz1, kz2, out gz1, out gz2, out gz3);
            (gx0, gy0, gz0) = (-(gx1 + gx2 + gx3), -(gy1 + gy2 + gy3), -(gz1 + gz2 + gz3));
            give = aw * (gx0 * gx0 + gy0 * gy0 + gz0 * gz0) + bw * (gx1 * gx1 + gy1 * gy1 + gz1 * gz1)
                + (cw * (gx2 * gx2 + gy2 * gy2 + gz2 * gz2) + dw * (gx3 * gx3 + gy3 * gy3 + gz3 * gz3));
            // Slows the change of volume too. Without it the tetrahedra around a light point can push it in a circle forever, because they are
            // solved one after the other.
            Load(ref old, q.A, out var oax, out var oay, out var oaz, out _);
            Load(ref old, q.B, out var obx, out var oby, out var obz, out _);
            Load(ref old, q.C, out var ocx, out var ocy, out var ocz, out _);
            Load(ref old, q.D, out var odx, out var ody, out var odz, out _);
            var rate = (ax - oax) * gx0 + (ay - oay) * gy0 + (az - oaz) * gz0 + (bx - obx) * gx1 + (by - oby) * gy1 + (bz - obz) * gz1
                + (cx - ocx) * gx2 + (cy - ocy) * gy2 + (cz - ocz) * gz2 + (dx - odx) * gx3 + (dy - ody) * gy3 + (dz - odz) * gz3;
            pull = -(off + rate * brake) / (give + give * brake + ease * q.Ease);
            (pa, pb, pc, pd) = (pull * aw, pull * bw, pull * cw, pull * dw);
            Store(ref x, q.A, ax + pa * gx0, ay + pa * gy0, az + pa * gz0, aw);
            Store(ref x, q.B, bx + pb * gx1, by + pb * gy1, bz + pb * gz1, bw);
            Store(ref x, q.C, cx + pc * gx2, cy + pc * gy2, cz + pc * gz2, cw);
            Store(ref x, q.D, dx + pd * gx3, dy + pd * gy3, dz + pd * gz3, dw);
        }
    }

    // One row of the deformation: the edges from A times their inverse at rest.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Stretch(in SoftDesign.Quad q, Vector128<float> u, Vector128<float> v, Vector128<float> w, out Vector128<float> f0, out Vector128<float> f1, out Vector128<float> f2)
    {
        f0 = u * q.E00 + v * q.E10 + w * q.E20;
        f1 = u * q.E01 + v * q.E11 + w * q.E21;
        f2 = u * q.E02 + v * q.E12 + w * q.E22;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Along(in SoftDesign.Quad q, Vector128<float> f0, Vector128<float> f1, Vector128<float> f2, out Vector128<float> g1, out Vector128<float> g2, out Vector128<float> g3)
    {
        g1 = f0 * q.E00 + f1 * q.E01 + f2 * q.E02;
        g2 = f0 * q.E10 + f1 * q.E11 + f2 * q.E12;
        g3 = f0 * q.E20 + f1 * q.E21 + f2 * q.E22;
    }

    // Four points as four lanes of X, Y, Z and W.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Load(ref Vector128<float> points, in SoftDesign.Lanes at, out Vector128<float> x, out Vector128<float> y, out Vector128<float> z, out Vector128<float> w)
    {
        Vector128<float> a = Unsafe.Add(ref points, at[0]), b = Unsafe.Add(ref points, at[1]), c = Unsafe.Add(ref points, at[2]), d = Unsafe.Add(ref points, at[3]);
        Turn(a, b, c, d, out x, out y, out z, out w);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Store(ref Vector128<float> points, in SoftDesign.Lanes at, Vector128<float> x, Vector128<float> y, Vector128<float> z, Vector128<float> w)
    {
        Turn(x, y, z, w, out var a, out var b, out var c, out var d);
        Unsafe.Add(ref points, at[0]) = a;
        Unsafe.Add(ref points, at[1]) = b;
        Unsafe.Add(ref points, at[2]) = c;
        Unsafe.Add(ref points, at[3]) = d;
    }

    // Rows to columns, without any arithmetic on the values.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Turn(Vector128<float> a, Vector128<float> b, Vector128<float> c, Vector128<float> d,
        out Vector128<float> x, out Vector128<float> y, out Vector128<float> z, out Vector128<float> w)
    {
        // Interleave the halves of two rows, then join pairs of 64 bits.
        Vector128<double> ab = Low(a, b).AsDouble(), cd = Low(c, d).AsDouble(), ef = High(a, b).AsDouble(), gh = High(c, d).AsDouble();
        x = Vector128.Create(ab.GetLower(), cd.GetLower()).AsSingle();
        y = Vector128.Create(ab.GetUpper(), cd.GetUpper()).AsSingle();
        z = Vector128.Create(ef.GetLower(), gh.GetLower()).AsSingle();
        w = Vector128.Create(ef.GetUpper(), gh.GetUpper()).AsSingle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Low(Vector128<float> a, Vector128<float> b)
    {
        if (System.Runtime.Intrinsics.X86.Sse.IsSupported) return System.Runtime.Intrinsics.X86.Sse.UnpackLow(a, b);
        if (System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.IsSupported) return System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.ZipLow(a, b);
        return Vector128.Create(a.GetElement(0), b.GetElement(0), a.GetElement(1), b.GetElement(1));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> High(Vector128<float> a, Vector128<float> b)
    {
        if (System.Runtime.Intrinsics.X86.Sse.IsSupported) return System.Runtime.Intrinsics.X86.Sse.UnpackHigh(a, b);
        if (System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.IsSupported) return System.Runtime.Intrinsics.Arm.AdvSimd.Arm64.ZipHigh(a, b);
        return Vector128.Create(a.GetElement(2), b.GetElement(2), a.GetElement(3), b.GetElement(3));
    }

    private void SolveHolds(float h, float share)
    {
        for (int i = 0; i < _holds.Count; i++)
        {
            var hold = _holds[i];
            if (hold.Removed || _bodies[hold.Body] is not { Out: false, Sleeping: false } b) continue;
            ref var x = ref b.X[hold.Point];
            float give = x.GetElement(3);
            Vector3 to;
            int proxy = hold.Rigid >= 0 ? _proxyOf[hold.Rigid] : -1;
            if (hold.Rigid < 0) to = hold.Anchor + Scale(hold.Next - hold.Anchor, share);
            else if (proxy < 0) continue;
            else to = _proxies[proxy].Center + Rotate(_proxies[proxy].Rotation, hold.Anchor);
            if (proxy >= 0)
            {
                ref var rigid = ref _proxies[proxy];
                var arm = to - rigid.Center;
                to += Cross(rigid.Turn, arm);
                var off = to - x.AsVector3();
                float distance = Length(off);
                if (!(distance > 1e-9f)) continue;
                var n = Scale(off, 1 / distance);
                var turn = Cross(arm, n);
                float all = give + (rigid.Still ? 0 : rigid.InverseMass + Dot(turn, rigid.InverseInertia.Transform(turn)));
                var push = Scale(n, distance / all);
                x += new Vector4(Scale(push, give), 0).AsVector128();
                if (!rigid.Still) Push(ref rigid, arm, -push, h);
            }
            else x += new Vector4(to - x.AsVector3(), 0).AsVector128();
        }
    }

    // Move a rigid proxy by an impulse that acted over a sub-step.
    private static void Push(ref RigidWorld.SoftProxy rigid, Vector3 arm, Vector3 push, float h)
    {
        if (rigid.InverseMass == 0) return;
        var move = Scale(push, rigid.InverseMass);
        rigid.Center += move;
        rigid.Velocity += Scale(move, 1 / h);
        var twist = Cross(arm, push);
        var turn = rigid.InverseInertia.Transform(twist);
        rigid.Turn += turn;
        rigid.Spin += Scale(turn, 1 / h);
        rigid.Impulse += Scale(push, 1 / h);
        rigid.Angular += Scale(twist, 1 / h);
    }

    // Bodies that touch fall asleep together, once all of them and the rigid ones around them were slow for long enough.
    private void Rest(float seconds)
    {
        int count = _bodies.Count;
        if (_parent.Length < count) _parent = new int[Math.Max(count, 2 * _parent.Length)];
        float limit = _world.SleepVelocity * seconds;
        for (int id = 0; id < count; id++)
        {
            _parent[id] = id;
            var b = _bodies[id];
            if (b.Out || b.Sleeping) continue;
            // The mean over the mass, because a single point of a firm body can tremble for long.
            float sum = 0;
            for (int i = 0; i < b.Count; i++)
            {
                var d = b.X[i].AsVector3() - b.Before[i];
                sum += Dot(d, d) * b.Mass[i];
            }
            b.Rested = sum > limit * limit * b.TotalMass ? 0 : b.Rested + seconds;
        }
        int Find(int i)
        {
            while (_parent[i] != i) i = _parent[i] = _parent[_parent[i]];
            return i;
        }
        foreach (var c in _contacts)
            if (c.Soft && !_bodies[c.Body].Sleeping && !_bodies[c.Other].Sleeping && Find(c.Body) is var a && Find(c.Other) is var o && a != o) _parent[Math.Max(a, o)] = Math.Min(a, o);
        Span<bool> stays = count <= 256 ? stackalloc bool[count] : new bool[count];
        stays.Clear();
        for (int id = 0; id < count; id++)
            if (_bodies[id] is { Out: false, Sleeping: false } b && b.Rested < _world.SleepSeconds) stays[Find(id)] = true;
        bool Restless(int rigid) => _world.SoftView(rigid) is { Motion: not RigidMotion.Static, Sleeping: false };
        foreach (var c in _contacts)
            if (!c.Soft && !_bodies[c.Body].Sleeping && Restless(c.Other)) stays[Find(c.Body)] = true;
        foreach (var hold in _holds)
            if (!hold.Removed && hold.Rigid >= 0 && _world.Contains(hold.Rigid) && Restless(hold.Rigid)) stays[Find(hold.Body)] = true;

        int awake = 0, sleeping = 0;
        for (int id = 0; id < count; id++)
        {
            var b = _bodies[id];
            if (b.Out) continue;
            if (!b.Sleeping && !stays[Find(id)])
            {
                b.Sleeping = true;
                Array.Clear(b.V);
                b.Touching.Clear();
                foreach (var c in _contacts)
                    if (c.Body == id && !c.Soft) Keep(b, c.Other);
                foreach (var hold in _holds)
                    if (!hold.Removed && hold.Body == id && hold.Rigid >= 0 && _world.Contains(hold.Rigid)) Keep(b, hold.Rigid);
                b.Bound();
                b.Ground = _world.GroundUnder(b.Min, b.Max, b.Layer);
            }
            if (b.Sleeping) sleeping++;
            else awake++;
        }
        Stats = Stats with { Awake = awake, Sleeping = sleeping };

        void Keep(Body b, int rigid)
        {
            var (center, rotation, _, _, _) = _world.SoftView(rigid);
            b.Touching.Add((rigid, center, rotation));
        }
    }
}
