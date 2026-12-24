using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The photographs of rock and snow that the mountains and the city share. Red is how light a place is, green and blue are which way it leans.</summary>
internal static class Stone
{
    private static ModelScene? _from; private static Dictionary<string, TextureMap> _maps = [];
    /// <summary>"cliff" shows 20 metres of a crag, "slab" two metres of dark slate, "grit" two metres of rough schist, "snow" two metres of snow.</summary>
    public static TextureMap Map(string name)
    {
        var scene = Stock.Of("land").Scene("land_stone"); if (scene != _from) { _from = scene; _maps = scene.Primitives.ToDictionary(p => scene.Nodes[p.NodeIndex].Name!, p => p.Mesh.Maps!.MetallicRoughness! with { Anisotropy = 8 }); }
        return _maps[name];
    }
}
