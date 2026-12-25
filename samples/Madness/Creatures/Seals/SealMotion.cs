using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What the body of a seal does between the rules: it breathes, sleeps, looks who comes, scratches itself, rolls over, and heaves itself along.</summary>
internal sealed class SealMotion
{
    private readonly float _own; private float _time, _phase, _heave, _up, _turn, _roll, _rollTo, _scratch, _shut, _limp;
    public readonly Bone[] Bones = [.. SealBody.Rest], Before = [.. SealBody.Rest];
    /// <summary>How far it lies on its side, and how far its lids are closed.</summary>
    public float Roll => _roll; public float RollBefore { get; private set; } public float Shut => _shut;
    public SealMotion(float own) { _own = own; _time = own * 40; _roll = _rollTo = Lie(0); }
    private float Lie(int turn) { float dice = (_own * 7.3f + turn * .618f) % 1; return dice < .45f ? 0 : dice < .7f ? 1.05f : -1.05f; }

    /// <param name="look">Radians to whom it looks at, from its nose to the right, or null when it sees nobody.</param>
    public void Tick(float speed, float? look, bool dead)
    {
        Bones.CopyTo(Before, 0); RollBefore = _roll; const float dt = 1 / 60f; _time += dt; float Ease(float from, float to, float quick) => from + (to - from) * Min(1, quick * dt);
        _limp = Ease(_limp, dead ? 1 : 0, 1.6f); _heave = Ease(_heave, Min(1, speed / .8f), 5); _phase += dt * (speed > .05f ? .55f + speed * .75f : .2f) * Min(1, _heave * 2);
        bool awake = look != null || _heave > .1f; float long_ = _time / 26 + _own * 9, part = long_ % 1; int turn = (int)long_; float mood = (_own * 3.1f + turn * .381f) % 1;
        // Alone it changes its side now and then, scratches its belly, and lifts the head for a moment to see that all is well.
        _rollTo = dead ? _own > .5f ? .55f : -.55f : awake ? 0 : Lie(turn); _roll = Ease(_roll, _rollTo, awake ? 2.2f : .9f); bool peep = !awake && mood > .62f && part is > .4f and < .58f; _up = Ease(_up, dead ? 0 : look != null ? 1 : peep ? .8f : _heave * .75f, 3.2f); _turn = Ease(_turn, dead ? 0 : Math.Clamp(look ?? (peep ? 1.3f * Sin(part * 40) : 0), -1.25f, 1.25f), 2.6f); _scratch = Ease(_scratch, !awake && !dead && mood < .4f && part is > .55f and < .75f ? 1 : 0, 3);
        float blink = Abs(Sin(_time * .37f + _own * 5)) > .992f ? 1 : 0; _shut = Ease(_shut, dead ? .55f : awake || peep ? blink : 1, blink > 0 ? 18 : 6);
        float a = _phase * Tau, h = _heave * (1 - _limp), breath = dead ? -.4f * _limp : Pow(Max(0, Sin(_time * 1.15f + _own * 6)), 2) * (1 + h); Span<Quaternion> q = stackalloc Quaternion[SealBody.Bones]; q.Fill(Quaternion.Identity);
        Quaternion X(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, r); Quaternion Y(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, r); Quaternion Z(float r) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, r);
        // Heaving itself along: the chest is thrown forward, then the belly is pulled after it, and a wave runs down the fat.
        q[SealBody.Chest] = X(h * (.08f + .13f * Sin(a))); q[SealBody.Waist] = X(-h * (.10f + .22f * Sin(a - .9f))); q[SealBody.Hind] = X(h * (.05f + .26f * Sin(a - 1.7f))); q[SealBody.Neck] = Y(-_turn * .42f) * X(_up * .34f - h * .08f * Sin(a) - _limp * .05f); q[SealBody.Head] = Y(-_turn * .45f) * X(-_up * .10f - h * .05f * Sin(a) - _limp * .06f) * Z(_up * .10f * Sin(_time * .5f + _own * 8));
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1, own = s == 0 ? _scratch : 0; q[SealBody.Fore + s] = Y(side * (h * .45f * Sin(a + .6f) - own * .9f)) * Z(side * (-.10f * _up + own * (.55f + .22f * Sin(_time * 15))) - _roll * .25f); q[SealBody.Fan + s] = Y(side * (.06f + .10f * Max(0, Sin(_time * .43f + _own * 4)) + h * .16f * Sin(a - 2.2f))) * X(h * .30f * Sin(a - 2.4f)); }
        for (int i = 0; i < SealBody.Bones; i++)
        {
            int from = SealBody.Parent[i]; var joint = SealBody.Joint; var turned = from < 0 ? q[i] : Bones[from].Rotation * q[i]; var at = from < 0 ? joint[i] + new Vector3(0, h * (.055f + .055f * Sin(a)), 0) : Bones[from].Translation + Vector3.Transform(joint[i] - joint[from], Bones[from].Rotation); float fat = i is SealBody.Chest or SealBody.Waist ? .020f * breath + .02f * h * Sin(a - .4f * i) : 0;
            Bones[i] = new(Bones[i].Name, -1, at, Quaternion.Normalize(turned), new(1 + fat, 1 + fat * 1.6f, 1));
        }
    }
    /// <summary>Lying on the side it still touches the snow: it turns about the line where its belly rests.</summary>
    public static Matrix4x4 Lay(float roll) => Matrix4x4.CreateTranslation(0, -.29f, 0) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateTranslation(0, .29f + .10f * Abs(Sin(roll)), 0);

    [ModuleInitializer]
    internal static void Set()
    {
        foreach (var (name, speed, look, dead) in ((string, float, float?, bool)[])[("seal", 0, .5f, false), ("seal-asleep", 0, null, false), ("seal-flee", 1.5f, null, false), ("seal-dead", 0, null, true)])
        {
            SealMotion? motion = null; SkinPose? pose = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                if (motion == null || tick < done) (motion, done) = (new(name == "seal-asleep" ? .7f : .3f), 0); for (; done < tick; done++) motion.Tick(speed, look, dead); pose ??= SealBody.Near.CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); pose.AddTo(scene, Lay(motion.Roll), new(dead ? .8f : 0, motion.Shut, .2f, .3f));
            }, 2.4f);
        }
    }
}
