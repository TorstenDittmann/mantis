namespace Mantis.Tools;

/// <summary>
/// Python's <c>random.Random</c> for an integer seed: the same Mersenne Twister state and the same
/// <c>random()</c> and <c>uniform()</c> values, so generators ported from Python reproduce their output.
/// </summary>
public sealed class PyRandom
{
    private readonly uint[] _state = new uint[624];
    private int _index;

    public PyRandom(ulong seed)
    {
        // random.seed(n) feeds the 32-bit words of n, least significant first, to init_by_array.
        var key = new List<uint>();
        do
        {
            key.Add((uint)seed);
            seed >>= 32;
        } while (seed != 0);
        Init(19650218u);
        int i = 1, j = 0;
        for (var k = Math.Max(624, key.Count); k > 0; k--)
        {
            _state[i] = (_state[i] ^ ((_state[i - 1] ^ (_state[i - 1] >> 30)) * 1664525u)) + key[j] + (uint)j;
            i++;
            j++;
            if (i >= 624)
            {
                _state[0] = _state[623];
                i = 1;
            }
            if (j >= key.Count)
                j = 0;
        }
        for (var k = 623; k > 0; k--)
        {
            _state[i] = (_state[i] ^ ((_state[i - 1] ^ (_state[i - 1] >> 30)) * 1566083941u)) - (uint)i;
            i++;
            if (i >= 624)
            {
                _state[0] = _state[623];
                i = 1;
            }
        }
        _state[0] = 0x80000000u;
        _index = 624;
    }

    private void Init(uint seed)
    {
        _state[0] = seed;
        for (var i = 1; i < 624; i++)
            _state[i] = 1812433253u * (_state[i - 1] ^ (_state[i - 1] >> 30)) + (uint)i;
    }

    private uint Next()
    {
        if (_index >= 624)
        {
            for (var k = 0; k < 624; k++)
            {
                var y = (_state[k] & 0x80000000u) | (_state[(k + 1) % 624] & 0x7fffffffu);
                _state[k] = _state[(k + 397) % 624] ^ (y >> 1) ^ ((y & 1) != 0 ? 0x9908b0dfu : 0);
            }
            _index = 0;
        }
        var x = _state[_index++];
        x ^= x >> 11;
        x ^= (x << 7) & 0x9d2c5680u;
        x ^= (x << 15) & 0xefc60000u;
        return x ^ (x >> 18);
    }

    /// <summary>A float in [0, 1) with 53 random bits, as random.random() returns.</summary>
    public double Random()
    {
        uint a = Next() >> 5, b = Next() >> 6;
        return (a * 67108864.0 + b) * (1.0 / 9007199254740992.0);
    }

    public double Uniform(double a, double b) => a + (b - a) * Random();
}
