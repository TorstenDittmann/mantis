using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Presentation-only pose of one animator. Advance the animator every simulation tick, then
/// sample here. Use the animator itself for gameplay. Reset the visual history after a seek.
/// </summary>
public sealed class VisualPose
{
    private readonly Animator _animator;
    private readonly Bone[] _local;
    private readonly float[] _morphs;
    private readonly string[] _states;
    private readonly float[] _seconds;
    private readonly Offset[] _offsets;
    private readonly float _longest;
    private double _transition;
    private bool _ready;
    private int _tick;

    private readonly record struct Offset(Vector3 Translation, Quaternion Rotation, Vector3 Scale);

    /// <param name="animator">The animator that owns the simulation clock.</param>
    /// <param name="seconds">Optional decay time per bone in rig order. Zero follows the new state immediately.</param>
    public VisualPose(Animator animator, ReadOnlySpan<float> seconds = default)
    {
        ArgumentNullException.ThrowIfNull(animator);
        _animator = animator;
        var graph = animator.Graph;
        _local = new Bone[graph.Model.Bones.Count];
        _morphs = new float[graph.Model.Morphs.Count];
        if (!seconds.IsEmpty && seconds.Length != _local.Length)
            throw new ArgumentException("Expected one decay duration per bone.", nameof(seconds));
        foreach (float duration in seconds)
        {
            if (duration < 0 || !float.IsFinite(duration)) throw new ArgumentOutOfRangeException(nameof(seconds));
            _longest = Math.Max(_longest, duration);
        }
        _seconds = seconds.ToArray();
        _offsets = _longest > 0 ? new Offset[_local.Length] : [];
        _states = new string[graph.Layers.Length];
    }

    public ReadOnlySpan<Bone> Bones => _ready ? _local : [];
    public void Reset() => _ready = false;

    /// <summary>
    /// Evaluate on the first tick, state changes and ticks where tick % interval equals phase.
    /// Returns true when a new pose is available to deform or upload.
    /// </summary>
    public bool Sample(int tick, int interval = 1, int phase = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(interval);
        if ((uint)phase >= (uint)interval) throw new ArgumentOutOfRangeException(nameof(phase));
        if (_ready && tick == _tick) return false;
        if (_ready && tick < _tick) Reset();
        bool changed = false;
        for (int i = 0; i < _states.Length; i++)
        {
            string state = _animator.State(i);
            changed |= _states[i] != state;
            _states[i] = state;
        }
        if (_ready && !changed && tick % interval != phase) return false;
        bool capture = _ready && changed && _longest > 0;
        if (!_ready) _transition = double.NegativeInfinity;
        if (capture)
        {
            _transition = _animator.Time;
            for (int i = 0; i < _local.Length; i++)
                _offsets[i] = new(_local[i].Translation, _local[i].Rotation, _local[i].Scale);
        }
        _animator.Evaluate(_local, _morphs);
        float elapsed = (float)(_animator.Time - _transition);
        if (elapsed < _longest)
        {
            for (int i = 0; i < _local.Length; i++)
            {
                if (elapsed >= _seconds[i]) continue;
                ref var bone = ref _local[i];
                ref var offset = ref _offsets[i];
                if (capture)
                    offset = new(offset.Translation - bone.Translation, offset.Rotation * Quaternion.Inverse(bone.Rotation),
                        offset.Scale - bone.Scale);
                float t = 1 - elapsed / _seconds[i];
                float weight = t * t * (3 - 2 * t);
                bone = bone with
                {
                    Translation = bone.Translation + offset.Translation * weight,
                    Rotation = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, offset.Rotation, weight) * bone.Rotation),
                    Scale = bone.Scale + offset.Scale * weight
                };
            }
        }
        _ready = true;
        _tick = tick;
        return true;
    }

    /// <summary>Deform the retained visual sample, including any animated morph weights.</summary>
    public void Apply(SkinPose pose)
    {
        ArgumentNullException.ThrowIfNull(pose);
        if (!_ready) throw new InvalidOperationException("Sample a pose first.");
        if (pose.Model != _animator.Graph.Model) throw new ArgumentException("The pose belongs to another rig.", nameof(pose));
        if (_animator.Graph.AnimatesMorphs) pose.SetLocal(_local, _morphs);
        else pose.SetLocal(_local);
    }
}
