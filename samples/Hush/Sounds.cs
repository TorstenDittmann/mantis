using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
namespace MantisProject;
public sealed partial class ProjectGame
{
    private AudioEnvironment MakeAcoustics()
    {
        var a = new AudioEnvironment(Audio) { Blend = 1.1f, WallOcclusion = .93f };
        var rooms = House.Rooms.Select(r => a.AddRoom(r.Title, r.Min, r.Max, r.Zone switch
        {
            Zone.Hall => new(.86f, .3f, .36f), Zone.Kitchen => new(.55f, .35f, .26f), Zone.Library => new(.4f, .8f, .12f), Zone.Cabinet or Zone.Dining => new(.5f, .5f, .2f), _ => new(.42f, .7f, .14f)
        })).ToArray();
        foreach (var wall in House.Walls)
            foreach (var hole in wall.Holes)
                if (!hole.Window && wall.Low != wall.High)
                {
                    var (low, high) = (wall.Low == Zone.Outside ? wall.High : wall.Low, wall.Low == Zone.Outside || wall.High == Zone.Outside ? Zone.Outside : wall.High);
                    a.AddPortal(hole.Name, wall.Point(hole.At, hole.Bottom + 1.1f), rooms[(int)low], high == Zone.Outside ? null : rooms[(int)high], open: 0);
                }
        return a;
    }
    private void Listen()
    {
        if (Tick == 0) foreach (var door in Doors) _acoustics.Portals.First(p => p.Name == door.Name).Open = Math.Clamp(.08f + door.Open * 1.3f, 0, 1);
        _acoustics.Update(Eye);
    }
}
