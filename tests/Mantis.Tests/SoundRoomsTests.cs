using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public class SoundRoomsTests
{
    // Two rooms side by side with a door between them, and a corridor along both.
    private static readonly Vector3 Door = new(0, 1, 0);

    private static (SoundRooms Rooms, int Door) House(float open)
    {
        var rooms = new SoundRooms();
        int west = rooms.AddRoom(new(-6, 0, -4), new(-.1f, 3, 4)), east = rooms.AddRoom(new(.1f, 0, -4), new(6, 3, 4));
        return (rooms, rooms.AddPortal(Door, west, east, open));
    }

    [Fact]
    public void ANoiseBehindAClosedDoorIsQuieterThanThroughAnOpenOne()
    {
        var noise = new Noise(new(-3, 1, 2), 20, 1);
        Vector3 ear = new(3, 1, 2);
        var (rooms, door) = House(0);
        var shut = Perception.Listen(ear, noise, rooms);
        rooms.SetOpen(door, .5f);
        var ajar = Perception.Listen(ear, noise, rooms);
        rooms.SetOpen(door, 1);
        var open = Perception.Listen(ear, noise, rooms);
        Assert.True(shut.Heard);
        Assert.True(shut.Loudness < ajar.Loudness && ajar.Loudness < open.Loudness);
        // The way leads through the door and not straight through the wall.
        Assert.Equal(2 * MathF.Sqrt(13), open.Distance, 4);
        Assert.Equal((1, 0, Door), (open.Portals, open.Walls, open.Apparent));
        // The same noise in one room is louder still.
        var same = Perception.Listen(new(-3, 1, -2), noise, rooms);
        Assert.Equal((4, 0, noise.Position), (same.Distance, same.Portals, same.Apparent));
        Assert.True(same.Loudness > open.Loudness);
    }

    [Fact]
    public void SoundTurnsManyCornersAndTakesTheLoudestWay()
    {
        // A row of five rooms joined at alternating ends, so the way through winds.
        var rooms = new SoundRooms();
        for (int i = 0; i < 5; i++) rooms.AddRoom(new(i * 4, 0, 0), new(i * 4 + 4, 3, 10));
        var doors = Enumerable.Range(0, 4).Select(i => rooms.AddPortal(new(i * 4 + 4, 1, i % 2 == 0 ? 9 : 1), i, i + 1)).ToArray();
        var noise = new Noise(new(2, 1, 5), 100, 0);
        var heard = Perception.Listen(new(18, 1, 5), noise, rooms);
        Assert.Equal(4, heard.Portals);
        Assert.Equal(2 * MathF.Sqrt(20) + 3 * MathF.Sqrt(16 + 64), heard.Distance, 3);
        Assert.Equal(new(16, 1, 1), heard.Apparent);
        // A window outside offers a shorter way.
        rooms.AddPortal(new(2, 1, 0), 0);
        rooms.AddPortal(new(18, 1, 0), 4);
        var around = Perception.Listen(new(18, 1, 5), noise, rooms);
        Assert.Equal((2, 26f), (around.Portals, around.Distance));
        Assert.True(around.Loudness > heard.Loudness);
        foreach (int door in doors) rooms.SetOpen(door, 0);
        Assert.Equal(around, Perception.Listen(new(18, 1, 5), noise, rooms));
    }

    [Fact]
    public void ALongerLouderRouteCanStillWinAfterTheSameDoor()
    {
        var rooms = new SoundRooms { PortalMuffling = 1, WallMuffling = 0 };
        for (int i = 0; i < 3; i++) rooms.AddRoom(new(4 * i, 0, -5), new(4 * i + 4, 2, 5));
        int near = rooms.AddPortal(new(4, 1, 0), 0, 1, open: 0);
        rooms.AddPortal(new(8, 1, 0), 1, 2);
        var noise = new Noise(new(2, 1, 0), 40, 0);
        var ear = new Vector3(10, 1, 0);
        var quiet = Perception.Listen(ear, noise, rooms);
        // Add a longer path that meets the shorter one at the last portal.
        rooms.AddPortal(new(4, 1, 3), 1, 0);
        var around = Perception.Listen(ear, noise, rooms);
        Assert.True(around.Loudness > quiet.Loudness);
        Assert.Equal(MathF.Sqrt(13) + 7, around.Distance, 4);
        Assert.Equal(2, around.Portals);
        rooms.SetOpen(near, 1);
        Assert.Equal(8, Perception.Listen(ear, noise, rooms).Distance);
        rooms.SetOpen(near, 0);
        Assert.Equal(around, Perception.Listen(ear, noise, rooms));
    }

    [Fact]
    public void WithoutADoorSoundPassesTheWalls()
    {
        var rooms = new SoundRooms();
        rooms.AddRoom(new(-6, 0, -4), new(-.1f, 3, 4));
        rooms.AddRoom(new(.1f, 0, -4), new(6, 3, 4));
        var noise = new Noise(new(-1, 1, 0), 16, 0);
        var heard = Perception.Listen(new(1, 1, 0), noise, rooms);
        Assert.Equal((true, 2f, 1, .5f), (heard.Heard, heard.Distance, heard.Walls, heard.Loudness));
        // Out of one room, across the yard and into the next.
        rooms.AddRoom(new(10, 0, -4), new(14, 3, 4));
        Assert.Equal(3, Perception.Listen(new(12, 1, 0), noise with { Radius = 1000 }, rooms).Walls);
    }

    [Fact]
    public void AWideOpeningLetsSoundPassStraight()
    {
        var rooms = new SoundRooms();
        int west = rooms.AddRoom(new(-6, 0, -4), new(0, 3, 4)), east = rooms.AddRoom(new(0, 0, -4), new(6, 3, 4));
        rooms.AddPortal(new(0, 1.5f, 0), west, east, halfSize: new(0, 1.5f, 3));
        var heard = Perception.Listen(new(3, 1, 2), new(new(-3, 1, 2), 20, 0), rooms);
        Assert.Equal((6f, 1), (heard.Distance, heard.Portals));
        Assert.Equal(new(0, 1, 2), heard.Apparent);
    }

    [Fact]
    public void GuardsHearThroughTheDoorsOfTheAudioEnvironment()
    {
        var acoustics = new AudioEnvironment(new AudioMixer());
        var hall = acoustics.AddRoom("hall", new(-6, 0, -14), new(6, 8, 6), RoomAcoustics.Hall);
        var vestry = acoustics.AddRoom("vestry", new(6, 0, -10), new(11, 3.5f, -4), RoomAcoustics.Room);
        var door = acoustics.AddPortal("door", new(6, 1.1f, -7), vestry, hall, open: 0);
        var noise = new Noise(new(9, 1, -5), 20, 0);
        Vector3 ear = new(2, 1.6f, -9);
        float shut = Perception.Listen(ear, noise, acoustics.Sound).Loudness;
        door.Open = 1;
        Assert.Equal(1, acoustics.Sound.Open(0));
        var open = Perception.Listen(ear, noise, acoustics.Sound);
        Assert.True(open.Loudness > shut);
        Assert.Equal(door.Position, open.Apparent);
        Assert.Throws<ArgumentOutOfRangeException>(() => door.Open = 1.5f);
        Assert.Equal(1, door.Open);
    }
}
