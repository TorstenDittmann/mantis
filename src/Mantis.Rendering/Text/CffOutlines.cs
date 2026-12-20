namespace Mantis.Rendering;

/// <summary>
/// Reads cubic outlines from a CFF table: Type 2 charstrings with global and local subroutines,
/// including CID-keyed fonts with a font dictionary per glyph range, as large CJK faces use.
/// </summary>
internal sealed class CffOutlines
{
    private readonly FontBytes _cff;
    private readonly List<FontBytes> _charStrings;
    private readonly List<FontBytes> _globalSubrs;
    private readonly List<FontBytes>[] _localSubrs;
    private readonly byte[]? _fdSelect;
    private readonly int _glyphs;

    public CffOutlines(FontBytes cff)
    {
        _cff = cff;
        int headerSize = cff.U8(2);
        int at = headerSize;
        _ = Index(ref at); // Names.
        var topDicts = Index(ref at);
        _ = Index(ref at); // Strings.
        _globalSubrs = Index(ref at);
        if (topDicts.Count == 0) throw new InvalidDataException("The CFF table has no font.");
        var top = Dict(topDicts[0]);
        if (top.TryGetValue(12 << 8 | 6, out var type) && type[0] != 2)
            throw new InvalidDataException("Only Type 2 charstrings are supported.");
        if (!top.TryGetValue(17, out var charStrings)) throw new InvalidDataException("The CFF font has no charstrings.");
        int charAt = (int)charStrings[0];
        _charStrings = Index(ref charAt);
        _glyphs = _charStrings.Count;

        if (top.TryGetValue(12 << 8 | 36, out var fdArray) && top.TryGetValue(12 << 8 | 37, out var fdSelect))
        {
            int arrayAt = (int)fdArray[0];
            var dicts = Index(ref arrayAt);
            _localSubrs = new List<FontBytes>[dicts.Count];
            for (int i = 0; i < dicts.Count; i++) _localSubrs[i] = PrivateSubrs(Dict(dicts[i]));
            _fdSelect = ReadSelect((int)fdSelect[0]);
        }
        else _localSubrs = [PrivateSubrs(top)];
    }

    private byte[] ReadSelect(int at)
    {
        var select = new byte[_glyphs];
        int format = _cff.U8(at);
        if (format == 0)
        {
            for (int i = 0; i < _glyphs; i++) select[i] = _cff.U8(at + 1 + i);
        }
        else if (format == 3)
        {
            int ranges = _cff.U16(at + 1);
            for (int r = 0; r < ranges; r++)
            {
                int first = _cff.U16(at + 3 + 3 * r);
                int fd = _cff.U8(at + 5 + 3 * r);
                int next = _cff.U16(at + 6 + 3 * r);
                for (int g = first; g < next && g < _glyphs; g++) select[g] = (byte)fd;
            }
        }
        else throw new InvalidDataException($"Unsupported CFF FDSelect format {format}.");
        return select;
    }

    private List<FontBytes> PrivateSubrs(Dictionary<int, double[]> dict)
    {
        if (!dict.TryGetValue(18, out var info) || info.Length < 2) return [];
        int size = (int)info[0], offset = (int)info[1];
        var priv = Dict(_cff.Slice(offset, size));
        if (!priv.TryGetValue(19, out var subrs)) return [];
        int at = offset + (int)subrs[0];
        return Index(ref at);
    }

    private List<FontBytes> Index(ref int at)
    {
        int count = _cff.U16(at);
        var items = new List<FontBytes>(count);
        if (count == 0)
        {
            at += 2;
            return items;
        }
        int size = _cff.U8(at + 2);
        if (size is < 1 or > 4) throw new InvalidDataException("Invalid CFF index.");
        int offsets = at + 3, data = offsets + (count + 1) * size - 1;
        int Offset(int i)
        {
            int value = 0;
            for (int b = 0; b < size; b++) value = value << 8 | _cff.U8(offsets + i * size + b);
            return value;
        }
        int previous = Offset(0);
        for (int i = 1; i <= count; i++)
        {
            int next = Offset(i);
            if (next < previous) throw new InvalidDataException("Invalid CFF index.");
            items.Add(_cff.Slice(data + previous, next - previous));
            previous = next;
        }
        at = data + previous;
        return items;
    }

    private static Dictionary<int, double[]> Dict(FontBytes data)
    {
        var dict = new Dictionary<int, double[]>();
        var operands = new List<double>();
        for (int at = 0; at < data.Length;)
        {
            int b = data.U8(at++);
            if (b <= 21)
            {
                int op = b == 12 ? 12 << 8 | data.U8(at++) : b;
                dict[op] = [.. operands];
                operands.Clear();
            }
            else if (b == 28) { operands.Add(data.I16(at)); at += 2; }
            else if (b == 29) { operands.Add(data.I32(at)); at += 4; }
            else if (b == 30) operands.Add(Real(data, ref at));
            else if (b is >= 32 and <= 246) operands.Add(b - 139);
            else if (b is >= 247 and <= 250) operands.Add((b - 247) * 256 + data.U8(at++) + 108);
            else if (b is >= 251 and <= 254) operands.Add(-(b - 251) * 256 - data.U8(at++) - 108);
            else throw new InvalidDataException("Invalid CFF dictionary.");
        }
        return dict;
    }

    private static double Real(FontBytes data, ref int at)
    {
        var text = new System.Text.StringBuilder();
        while (true)
        {
            int b = data.U8(at++);
            for (int shift = 4; shift >= 0; shift -= 4)
            {
                int nibble = b >> shift & 15;
                switch (nibble)
                {
                    case <= 9: text.Append((char)('0' + nibble)); break;
                    case 10: text.Append('.'); break;
                    case 11: text.Append('E'); break;
                    case 12: text.Append("E-"); break;
                    case 14: text.Append('-'); break;
                    case 15:
                        return double.TryParse(text.ToString(), System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : 0;
                }
            }
        }
    }

    private static int Bias(int count) => count < 1240 ? 107 : count < 33900 ? 1131 : 32768;

    public void Read(int glyph, GlyphOutline outline)
    {
        if ((uint)glyph >= _glyphs) return;
        int fd = _fdSelect?[glyph] ?? 0;
        if (fd >= _localSubrs.Length) throw new InvalidDataException("Invalid CFF font dictionary.");
        new Interpreter(this, _localSubrs[fd], outline).Run(_charStrings[glyph]);
    }

    private sealed class Interpreter(CffOutlines font, List<FontBytes> local, GlyphOutline outline)
    {
        private readonly double[] _stack = new double[513];
        private readonly double[] _storage = new double[32];
        private int _count, _stems, _depth;
        private bool _widthDone, _ended;
        private double _x, _y;

        private void Push(double value)
        {
            if (_count >= _stack.Length) throw new InvalidDataException("CFF charstring stack overflow.");
            _stack[_count++] = value;
        }

        // The first stack-clearing operator may carry the advance width first.
        private int Width(bool odd)
        {
            if (_widthDone) return 0;
            _widthDone = true;
            return odd ? 1 : 0;
        }

        private void Line(double dx, double dy) { _x += dx; _y += dy; outline.LineTo((float)_x, (float)_y); }

        private void Curve(double ax, double ay, double bx, double by, double cx, double cy)
        {
            double x1 = _x + ax, y1 = _y + ay, x2 = x1 + bx, y2 = y1 + by;
            _x = x2 + cx;
            _y = y2 + cy;
            outline.CubicTo((float)x1, (float)y1, (float)x2, (float)y2, (float)_x, (float)_y);
        }

        private void Move(double dx, double dy)
        {
            _x += dx;
            _y += dy;
            outline.MoveTo((float)_x, (float)_y);
        }

        public void Run(FontBytes code)
        {
            if (++_depth > 10) throw new InvalidDataException("CFF subroutines nest too deeply.");
            for (int at = 0; at < code.Length && !_ended;)
            {
                int b = code.U8(at++);
                if (b >= 32 || b == 28)
                {
                    if (b == 28) { Push(code.I16(at)); at += 2; }
                    else if (b <= 246) Push(b - 139);
                    else if (b <= 250) Push((b - 247) * 256 + code.U8(at++) + 108);
                    else if (b <= 254) Push(-(b - 251) * 256 - code.U8(at++) - 108);
                    else { Push(code.I32(at) / 65536.0); at += 4; }
                    continue;
                }
                switch (b)
                {
                    case 1: case 3: case 18: case 23: // Stem hints.
                        _stems += (_count - Width(_count % 2 == 1)) / 2;
                        _count = 0;
                        break;
                    case 19: case 20: // hintmask, cntrmask
                        _stems += (_count - Width(_count % 2 == 1)) / 2;
                        _count = 0;
                        at += (_stems + 7) / 8;
                        break;
                    case 21: // rmoveto
                    {
                        int s = Width(_count > 2);
                        Move(_stack[s], _stack[s + 1]);
                        _count = 0;
                        break;
                    }
                    case 22: // hmoveto
                    {
                        int s = Width(_count > 1);
                        Move(_stack[s], 0);
                        _count = 0;
                        break;
                    }
                    case 4: // vmoveto
                    {
                        int s = Width(_count > 1);
                        Move(0, _stack[s]);
                        _count = 0;
                        break;
                    }
                    case 5: // rlineto
                        for (int i = 0; i + 1 < _count; i += 2) Line(_stack[i], _stack[i + 1]);
                        _count = 0;
                        break;
                    case 6: case 7: // hlineto, vlineto
                    {
                        bool horizontal = b == 6;
                        for (int i = 0; i < _count; i++, horizontal = !horizontal)
                            Line(horizontal ? _stack[i] : 0, horizontal ? 0 : _stack[i]);
                        _count = 0;
                        break;
                    }
                    case 8: // rrcurveto
                        for (int i = 0; i + 5 < _count; i += 6)
                            Curve(_stack[i], _stack[i + 1], _stack[i + 2], _stack[i + 3], _stack[i + 4], _stack[i + 5]);
                        _count = 0;
                        break;
                    case 24: // rcurveline
                    {
                        int i = 0;
                        for (; i + 7 < _count; i += 6)
                            Curve(_stack[i], _stack[i + 1], _stack[i + 2], _stack[i + 3], _stack[i + 4], _stack[i + 5]);
                        if (i + 1 < _count) Line(_stack[i], _stack[i + 1]);
                        _count = 0;
                        break;
                    }
                    case 25: // rlinecurve
                    {
                        int i = 0;
                        for (; i + 7 < _count; i += 2) Line(_stack[i], _stack[i + 1]);
                        if (i + 5 < _count)
                            Curve(_stack[i], _stack[i + 1], _stack[i + 2], _stack[i + 3], _stack[i + 4], _stack[i + 5]);
                        _count = 0;
                        break;
                    }
                    case 26: // vvcurveto
                    {
                        int i = 0;
                        double dx1 = 0;
                        if (_count % 2 == 1) dx1 = _stack[i++];
                        for (; i + 3 < _count; i += 4)
                        {
                            Curve(dx1, _stack[i], _stack[i + 1], _stack[i + 2], 0, _stack[i + 3]);
                            dx1 = 0;
                        }
                        _count = 0;
                        break;
                    }
                    case 27: // hhcurveto
                    {
                        int i = 0;
                        double dy1 = 0;
                        if (_count % 2 == 1) dy1 = _stack[i++];
                        for (; i + 3 < _count; i += 4)
                        {
                            Curve(_stack[i], dy1, _stack[i + 1], _stack[i + 2], _stack[i + 3], 0);
                            dy1 = 0;
                        }
                        _count = 0;
                        break;
                    }
                    case 30: case 31: // vhcurveto, hvcurveto
                    {
                        bool horizontal = b == 31;
                        for (int i = 0; i + 3 < _count; i += 4, horizontal = !horizontal)
                        {
                            double last = i + 5 == _count ? _stack[i + 4] : 0;
                            if (horizontal) Curve(_stack[i], 0, _stack[i + 1], _stack[i + 2], last, _stack[i + 3]);
                            else Curve(0, _stack[i], _stack[i + 1], _stack[i + 2], _stack[i + 3], last);
                        }
                        _count = 0;
                        break;
                    }
                    case 10: case 29: // callsubr, callgsubr
                    {
                        if (_count == 0) throw new InvalidDataException("CFF subroutine call without an index.");
                        var subrs = b == 10 ? local : font._globalSubrs;
                        int index = (int)_stack[--_count] + Bias(subrs.Count);
                        if ((uint)index >= subrs.Count) throw new InvalidDataException("Invalid CFF subroutine.");
                        Run(subrs[index]);
                        break;
                    }
                    case 11: // return
                        _depth--;
                        return;
                    case 14: // endchar
                        Width(_count is 1 or 5);
                        outline.Close();
                        _ended = true;
                        _count = 0;
                        break;
                    case 12:
                        Escape(code.U8(at++));
                        break;
                    default:
                        throw new InvalidDataException($"Unsupported CFF operator {b}.");
                }
            }
            _depth--;
        }

        private void Escape(int op)
        {
            double[] s = _stack;
            switch (op)
            {
                case 35: // flex
                    Curve(s[0], s[1], s[2], s[3], s[4], s[5]);
                    Curve(s[6], s[7], s[8], s[9], s[10], s[11]);
                    break;
                case 34: // hflex
                {
                    double y0 = _y;
                    Curve(s[0], 0, s[1], s[2], s[3], 0);
                    Curve(s[4], 0, s[5], y0 - (_y + 0), s[6], 0);
                    break;
                }
                case 36: // hflex1
                {
                    double y0 = _y;
                    Curve(s[0], s[1], s[2], s[3], s[4], 0);
                    Curve(s[5], 0, s[6], s[7], s[8], y0 - (_y + s[7]));
                    break;
                }
                case 37: // flex1
                {
                    double x0 = _x, y0 = _y;
                    double dx = s[0] + s[2] + s[4] + s[6] + s[8], dy = s[1] + s[3] + s[5] + s[7] + s[9];
                    Curve(s[0], s[1], s[2], s[3], s[4], s[5]);
                    if (Math.Abs(dx) > Math.Abs(dy)) Curve(s[6], s[7], s[8], s[9], s[10], y0 - (_y + s[7] + s[9]));
                    else Curve(s[6], s[7], s[8], s[9], x0 - (_x + s[6] + s[8]), s[10]);
                    break;
                }
                // Arithmetic and storage operators, rare in shipped fonts.
                case 9: s[_count - 1] = Math.Abs(s[_count - 1]); return;
                case 10: s[_count - 2] += s[_count - 1]; _count--; return;
                case 11: s[_count - 2] -= s[_count - 1]; _count--; return;
                case 12: s[_count - 2] /= s[_count - 1]; _count--; return;
                case 14: s[_count - 1] = -s[_count - 1]; return;
                case 24: s[_count - 2] *= s[_count - 1]; _count--; return;
                case 26: s[_count - 1] = Math.Sqrt(s[_count - 1]); return;
                case 18: _count--; return;
                case 27: Push(s[_count - 1]); return;
                case 28: (s[_count - 1], s[_count - 2]) = (s[_count - 2], s[_count - 1]); return;
                case 20: _storage[(int)s[_count - 1] & 31] = s[_count - 2]; _count -= 2; return;
                case 21: s[_count - 1] = _storage[(int)s[_count - 1] & 31]; return;
                case 3: s[_count - 2] = s[_count - 2] != 0 && s[_count - 1] != 0 ? 1 : 0; _count--; return;
                case 4: s[_count - 2] = s[_count - 2] != 0 || s[_count - 1] != 0 ? 1 : 0; _count--; return;
                case 5: s[_count - 1] = s[_count - 1] == 0 ? 1 : 0; return;
                case 15: s[_count - 2] = s[_count - 2] == s[_count - 1] ? 1 : 0; _count--; return;
                case 22: s[_count - 4] = s[_count - 2] <= s[_count - 1] ? s[_count - 4] : s[_count - 3]; _count -= 3; return;
                case 23: Push(.5); return;
                case 29:
                {
                    int i = (int)s[_count - 1];
                    s[_count - 1] = i < 0 || i >= _count - 1 ? s[_count - 2] : s[_count - 2 - i];
                    return;
                }
                case 30:
                {
                    int shift = (int)s[_count - 1], n = (int)s[_count - 2];
                    _count -= 2;
                    if (n <= 0 || n > _count) return;
                    var items = s.AsSpan(_count - n, n).ToArray();
                    for (int i = 0; i < n; i++) s[_count - n + ((i + shift) % n + n) % n] = items[i];
                    return;
                }
                default: throw new InvalidDataException($"Unsupported CFF operator 12 {op}.");
            }
            _count = 0;
        }
    }
}
