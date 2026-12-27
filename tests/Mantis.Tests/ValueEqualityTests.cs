using System.Numerics;
using System.Reflection;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

/// <summary>
/// Some records compare their fields by hand, because a browser interprets the comparers that a generated equality asks. These tests
/// find a field that was added and not compared.
/// </summary>
public sealed class ValueEqualityTests
{
    private static object Another(Type type) =>
        Nullable.GetUnderlyingType(type) is { } inner ? Another(inner)
        : type == typeof(bool) ? true
        : type == typeof(int) ? 3
        : type == typeof(float) ? .375f
        : type == typeof(Vector3) ? new Vector3(0, .25f, 0)
        : type == typeof(Vector4) ? new Vector4(0, 0, 0, .25f)
        : type == typeof(HairShading) ? new HairShading(Depth: .02f)
        : type.IsEnum ? Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!
        : throw new NotSupportedException(type.Name);

    private static void EveryFieldCounts<T>() where T : struct, IEquatable<T>
    {
        var fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotEmpty(fields);
        Assert.True(default(T).Equals(default));
        foreach (var field in fields)
        {
            object changed = default(T), same = default(T);
            field.SetValue(changed, Another(field.FieldType));
            field.SetValue(same, Another(field.FieldType));
            Assert.False(((T)changed).Equals(default), field.Name);
            Assert.False(default(T).Equals((T)changed), field.Name);
            Assert.True(((T)changed).Equals((T)same), field.Name);
            Assert.Equal(((T)same).GetHashCode(), ((T)changed).GetHashCode());
        }
    }

    [Fact]
    public void MaterialStatesCompareEveryField() => EveryFieldCounts<MaterialState>();

    [Fact]
    public void MaterialsCompareEveryField() => EveryFieldCounts<PbrMaterial>();

    [Fact]
    public void HairIsPartOfAMaterial()
    {
        var one = new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .02f) };
        Assert.Equal(one, one with { Hair = new HairShading(Depth: .02f) });
        Assert.NotEqual(one, one with { Hair = new HairShading(Depth: .03f) });
        Assert.NotEqual(one, one with { Hair = null });
    }
}
