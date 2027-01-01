using System.Runtime.InteropServices;

namespace Mantis.Core;

// Layers decide which bodies touch, without naming every pair.
public sealed partial class RigidWorld
{
    /// <summary>Layers run from 0 to 31.</summary>
    public const int LayerCount = 32;

    // Bit b of entry a: whether the layers a and b touch. Always symmetric.
    private readonly uint[] _meets = AllMeet();
    // Whether any two layers miss each other.
    private bool _layered;

    private static uint[] AllMeet()
    {
        var all = new uint[LayerCount];
        Array.Fill(all, uint.MaxValue);
        return all;
    }

    /// <summary>
    /// Move a body to another layer. Every body starts in layer 0 unless it was added to another one. What rested on the body wakes.
    /// </summary>
    public void SetLayer(int id, int layer)
    {
        ref var b = ref Get(id);
        CheckLayer(layer);
        if (b.Layer == layer) return;
        b.Layer = layer;
        if (b.IsGround) _groundSeen = -1;
        Wake(ref b);
        WakeTouching(id);
    }

    /// <summary>
    /// Choose whether bodies of two layers touch. All layers do at first. It applies to triggers as well, so a trigger sees only
    /// bodies whose layer meets its own. Bodies in either layer wake.
    /// </summary>
    public void SetLayersMeet(int a, int b, bool meet)
    {
        if (LayersMeet(a, b) == meet) return;
        if (meet) (_meets[a], _meets[b]) = (_meets[a] | 1u << b, _meets[b] | 1u << a);
        else
        {
            _meets[a] &= ~(1u << b);
            _meets[b] &= ~(1u << a);
        }
        FindLayered();
        foreach (ref var body in CollectionsMarshal.AsSpan(_bodies))
            if (body.Layer == a || body.Layer == b) Wake(ref body);
    }

    public bool LayersMeet(int a, int b)
    {
        CheckLayer(a);
        CheckLayer(b);
        return (_meets[a] & 1u << b) != 0;
    }

    private void FindLayered()
    {
        _layered = false;
        foreach (uint row in _meets) _layered |= row != uint.MaxValue;
    }

    private static void CheckLayer(int layer)
    {
        if ((uint)layer >= LayerCount) throw new ArgumentOutOfRangeException(nameof(layer), "Layers run from 0 to 31.");
    }
}
