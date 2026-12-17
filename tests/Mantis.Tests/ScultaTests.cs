using System.Text;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class ScultaTests
{
    [Theory]
    [InlineData("base = load(\"model.glb\")")]
    [InlineData("carrier = import (file='model.obj')")]
    [InlineData("load_scene \\\n ('other.glb')")]
    [InlineData("def part() = load_solid('wing.stl')")]
    [InlineData("x = box(1,1,1) | cut(load # nested\n ('hole.glb'))")]
    [InlineData("x = box(1,1,1) | mat('steel #tag'); y = load('x.glb')")]
    public void FileInputsAreNeverImplicitDependencies(string source)
    {
        var error = Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource(Encoding.UTF8.GetBytes(source)));
        Assert.Contains("self-contained", error.Message);
    }

    [Fact]
    public void PreserveLiteralsCommentsAndNamesWhileRemovingTheUtf8Preamble()
    {
        var source = """
            # load_scene("not an input")
            payload = box(3,2,1) | mat("load('label')")
            load_cell = cyl(1,3) | mat('import # steel')
            """u8.ToArray();
        Assert.Equal(source, Sculta.ValidateSource([.. Encoding.UTF8.Preamble, .. source]).ToArray());
        Assert.Equal(source, Sculta.ValidateSource(source).ToArray());
    }

    [Fact]
    public void InvalidTextAndOversizedInputsFailBeforeStartingTheCompiler()
    {
        Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource([]));
        Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource([0xff]));
        Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource(" \t\n"u8.ToArray()));
        Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource("x=box(2,2,2)\0"u8.ToArray()));
        byte[] source = new byte[1024 * 1024 + 1];
        Array.Fill(source, (byte)'a');
        Assert.Throws<InvalidDataException>(() => Sculta.ValidateSource(source));
        Assert.Throws<OperationCanceledException>(() => Sculta.Resolve(new CancellationToken(true)));
    }
}
