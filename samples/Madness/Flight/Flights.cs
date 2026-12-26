using System.Numerics;

namespace MantisProject;

/// <summary>
/// The flights of the story, each as something that a beat can play. The chapters call them, so that everything about flying stays in this folder.
/// Distances that a plane needs an hour for are cut, and every stretch that is left is flown at the plane's true speed.
/// </summary>
internal static class Flights
{
    /// <summary>What a big plane cruises at, in metres per second: 120 knots.</summary>
    public const float Pace = 62;
    private static float Bell(float x) => 1 / (1 + x * x * (1 + x * x));
    private static Vector3 Above(World w, float x, float z, float up) => new(x, (w.Level.Ground?.Height(x, z) ?? 0) + up, z);

    // ---- Chapter 3: what no map has

    /// <summary>
    /// Forty seconds. Clear air, and mountains in it that are black and higher than anything should be. Then an engine coughs, the plane goes down into the drift,
    /// and the ground comes out of the white far too late. The right ski breaks and slides on alone. When the snow settles the mountains stand over them.
    /// The guest can pump one engine back to life, and then the blow is softer.
    /// </summary>
    public static IEnumerable<Func<bool>> West(World w)
    {
        var fine = w.Coming with { Wind = new(6, 2), Gusts = .2f, Drift = .01f, Snow = 0, Cloud = .18f, Mist = 0, Dark = 0, Thin = .4f, Clean = 1, SunHeight = 11, SunWay = 50 }; w.Blow(fine, 0); var down = Downed.Of(w);
        var fly = new Fly([new(90, 290, 2640), new(-60, 285, 1420), new(-128, 45, 250), w.Level.On(-130, -110) + new Vector3(0, 1.7f, 0)], Pace, pilot: false) { Helps = true, Rime = .2f, Cloud = 0, Mate = "moulton", Stays = true, Drops = 5.2f }; w.Be(fly, cut: true); w.Rest(); w.Play("awe", .8f); yield return w.After(.8f); w.Speak(Lines03.Range);
        yield return () => fly.At.Z < 1440; fly.Fail(w, 2); w.Hero.Shake = .25f; w.Play("storm", .8f); w.Blow(fine with { Wind = new(21, 8), Gusts = 1, Drift = .12f, Snow = .02f, Cloud = .45f }, 6); yield return w.After(1.2f); w.Speak(Lines03.Down); bool saved = false, dies = false, broke = false;
        // The drift is as deep as a church tower. From above it is a white river. In it there is no up and down.
        while (true)
        {
            var plane = fly.Plane; saved |= fly.Dead < 0; if (!dies && plane.Over < 105) { dies = true; fly.Fail(w, 0, 0); w.Hero.Shake = .3f; } float deep = Range.Smooth(92, 48, plane.Over); if (!broke && w.Tick % 15 == 0) w.Blow(w.Coming with { Snow = .02f + .54f * deep, Drift = .12f + .8f * deep, Mist = .17f * deep, Cloud = .45f + .52f * deep, Dark = .10f * deep, Thin = .4f * (1 - deep) }, .35f);
            if (!broke && plane.Grounded) { broke = true; down.Snap(w, plane); w.Hero.Shake = saved ? .8f : 1.2f; w.Blow(w.Coming with { Snow = .05f, Drift = .16f, Mist = 0, Cloud = .45f, Dark = 0, Thin = 0, Clean = 0 }, 1.6f); }
            if (broke && Exact.Length(plane.Velocity) < 1.2f) break; int now = w.Tick; yield return () => w.Tick > now;
        }
        w.Hero.Shake = .5f; w.Say("crash", w.Hero.Eye, Vector3.UnitY, .6f, "plane"); w.Wound(saved ? .12f : .3f, w.Hero.Eye - w.Hero.Forward); if (saved) w.Know("cave.engines"); for (int i = 0; i < 3; i++) fly.Fail(w, i, 0); yield return w.After(2.2f);
        // Outside, a few steps behind the tail, with the plane on its one ski and the mountains over it.
        yield return w.Veil(); down.Rest(fly); var way = fly.Plane.Ahead with { Y = 0 }; way = Exact.Scale(way, 1 / Exact.Length(way)); var stands = fly.At + Exact.Scale(way, -18) + new Vector3(way.Z, 0, -way.X) * 8; w.Be(new Walk(), cut: true); w.Hero.Place(w, w.Level.On(stands.X, stands.Z), .30f); w.Hero.Pitch = .06f; w.Cut = true;
        w.Blow(w.Coming with { Wind = new(11, 4), Gusts = .6f, Drift = .08f, Snow = 0, Mist = 0, Cloud = .2f }, 5); w.Speak(Lines03.Landed, Lines03.Peaks); w.Aim("Look up"); w.Mark(WhiteSouth.Overhead); yield return w.Hush(); yield return w.After(1.5f); down.Clear(); w.Blow(w.Chapter.Air, 0);
    }

    // ---- Chapter 5: seven hundred miles in two gales

    private const float Sea5 = 60;
    public static IEnumerable<Func<bool>> Northwest(World w)
    {
        yield return w.Veil(); w.Play("awe", .5f); w.Aim("Take her up"); w.Speak(Lines05.Flight, Lines05.Shaft);
        var fly = new Fly([Above(w, 30, 0, 2), new(0, 130, -1100), new(-150, 310, -1750)], Pace) { Sea = Sea5, Mate = "mctighe", Stays = true, Near = 420, Rime = .1f, Cloud = 0, Teaches = true }; w.Be(fly, cut: true); yield return fly.There();
    }

    /// <summary>
    /// The gale. High up there is no ground, and ice chokes the engines: the cores are full of it, and there are lanes for whoever looks ahead. Down on the deck
    /// all three run, and hills jump out of the blown snow. It gets darker all the way, and at the darkest place the radio answers.
    /// </summary>
    public static IEnumerable<Func<bool>> Gale(World w)
    {
        w.Play("danger", .7f); w.Aim("Get through the storm, above or below"); w.Speak(LinesFly.Gale); var fine = w.Coming; var tempest = Tempest.Of(w); Vector3[] way = [new(-150, 310, -1750), new(-430, 760, -2900), new(-540, 870, -3700), new(-420, 940, Tempest.End - 500)];
        if (w.Role is not Fly fly) w.Be(fly = new Fly(way, Pace) { Sea = Sea5, Mate = "mctighe", Stays = true, Fuel = .7f, Rime = .1f }, cut: true); else fly.Send(w, [fly.At, .. way[1..]]); (fly.Near, fly.Low, fly.Rock, fly.Air.More) = (250, 1000, tempest.Within, Tempest.Push);
        bool ice = false, calls = false; int starved = 0; var there = fly.There(); while (!there() && fly.At.Z > Tempest.End - 100)
        {
            float z = fly.At.Z; bool high = fly.Plane.Over > 520; Weather(w, fly, fine); if (!ice && !calls && fly.Plane.Ice > .32f) { ice = true; w.Speak(Lines05.Ice); }
            // The thin wet cloud gets into the engines of whoever flies in it, first in the nose, then on the left.
            if (high && starved == 0 && z < -2750) { starved = 1; fly.Fail(w, 0, 1); } else if (high && starved == 1 && !calls && z < -3050) { starved = 2; w.Speak(Lines05.Engine, LinesFly.Pump); fly.Fail(w, 1); }
            // Where it is darkest it is still for a moment, and he calls once more. Somebody answers, and it is not Lake. After that nobody says anything.
            if (!calls && z < -3340) { calls = fly.Quiet = true; w.Speak(LinesFly.Answer); }
            yield return w.After(.25f);
        }
        (fly.Icing, fly.Cloud, fly.Sun, fly.Rock, fly.Air.More) = (0, 0, .6f, null, null); w.Blow(Opened(fine), 3.5f); fly.Quiet = false;
    }
    private static Air Opened(Air air) => air with { Wind = new(5, 2), Gusts = .15f, Cloud = .22f, Snow = 0, Drift = .06f, Mist = 0, Dark = .28f, Lid = 0, SunHeight = 5 };

    /// <summary>Out of the cloud into copper light. The mountains stand there, far too high, and a city hangs over them with its towers down. It breaks before anybody gets close.</summary>
    public static IEnumerable<Func<bool>> Hanging(World w)
    {
        w.Play("awe", .8f); w.Rest(); Vector3[] way = [new(-420, 940, Tempest.End - 500), new(-200, 1000, Tempest.End - 2200), new(0, 1080, Tempest.End - 4100)]; if (w.Role is not Fly fly) { w.Blow(Opened(w.Air), 0); w.Be(fly = new Fly(way, Pace) { Sea = Sea5, Mate = "mctighe", Stays = true, Fuel = .6f, Rime = .5f }, cut: true); } else fly.Send(w, [fly.At, .. way[1..]]);
        // The wind from below takes the nose up, nobody touches the engines, and there it is, from the edge of the roof down to the peaks. Twenty seconds.
        (fly.Near, fly.Low, fly.Cloud, fly.Sun) = (500, 1300, 0, .6f); var mirage = Mirage.Of(w); mirage.Land(w); w.Speak(Lines05.Larsen); yield return w.After(2.5f); mirage.City(w); fly.Carried = true; fly.Air.More = (tick, at, wind) => wind + new Vector3(0, 11, 0); yield return w.After(6.5f); w.Speak(Lines05.Mirage); yield return w.After(15); mirage.Break(w); (fly.Carried, fly.Air.More) = (false, null); w.Play("awe", .3f); w.Speak(Lines05.Mirage2); yield return w.After(11); yield return w.Hush(); w.Be(new Walk(), cut: true);
    }
    private static void Weather(World w, Fly fly, Air fine)
    {
        float inside = Tempest.Inside(fly.At), still = Tempest.Still(fly.At), night = Tempest.Night(fly.At), thick = Tempest.Thick(fly.At), low = inside * Range.Smooth(420, 200, fly.Plane.Over), core = Range.Smooth(.45f, .9f, thick), late = Range.Smooth(-3300, -3450, fly.At.Z); (fly.Icing, fly.Sun) = (.050f * MathF.Max(0, thick - .42f), 0);
        // The frost on the glass grows with the dark, and not with the core in which one happens to be. The same is true for the light: it goes out once.
        fly.Cloud = inside * (.16f + .34f * night) * (1 - .4f * low);
        w.Blow(fine with { Wind = Vector2.Lerp(new(8, 4), new(24, 11), inside), Gusts = (.3f + .6f * inside) * (1 - .7f * still), Cloud = .28f, Snow = .22f * MathF.Max(inside, night) + .30f * MathF.Max(core, late) * night * night, Drift = .03f + .07f * inside + .7f * low * (1 - .5f * night), Mist = .045f * low + .06f * inside * night, Lid = Range.Smooth(0, .4f, night), Dark = MathF.Min(1, 1.05f * night), SunHeight = fine.SunHeight + (6 - fine.SunHeight) * night }, .6f);
    }

    // ---- Chapter 7: over the pass

    /// <summary>The pass is the middle of the world of this chapter. Far from it numbers would get coarse, and the needles of the dials would tremble.</summary>
    public static readonly Vector3 Middle = Range.Gap;
    private static readonly Vector3 Lip = default, Camp = -Middle, Snowfield = Range.Landing - Middle; private static readonly float Sea7 = Range.Sea + Middle.Y;
    /// <summary>The lightened plane gives up a little above the gap.</summary>
    private const float Top = 7650;
    /// <summary>
    /// Two minutes up along the left wall, toward an edge that comes down as one climbs. The engines alone do not do it: snow that climbs the rock shows the air
    /// that does, and between two stretches of it the plane sinks. A cave breathes at it, a cloud hides the rock and leaves ice and a dead engine, and out of the
    /// second cloud one comes right before the open gap.
    /// </summary>
    public static IEnumerable<Func<bool>> Climb(World w)
    {
        // Wind from the east climbs the western side of the valley.
        var fine = w.Coming with { Wind = new(-10, 2), Gusts = .45f }; w.Blow(fine, 0); w.Play("awe", .6f); w.Aim("Climb along the wall, as high as the pass", Lip); w.Speak(Lines07.Start);
        var fly = new Fly(Ascent.Way, Pace) { Sea = Sea7, Ceiling = Top, Stays = true, Fuel = .6f, Endurance = 2600, Near = 420, Low = 190, Straight = true, Lags = Ascent.Short, Rime = .24f, Cloud = 0 }; w.Be(fly, cut: true); fly.Air.Slopes = .5f; Freight.Ready();
        var up = new Ascent(w.Level, fly.Plumes); Banners(fly); fly.Air.More = up.Air; fly.Hears = world => up.Hears(world, fly.At); fly.Shows = (scene, sight) => up.Draw(scene, sight);
        bool lift = false, heavy = false, cubes = false, caves = false, cough = false; float was = 0; var there = fly.There();
        while (!there())
        {
            float z = fly.At.Z, cloud = Ascent.Inside(fly.At); fly.Cloud = .6f * cloud; fly.Icing = .085f * cloud; if (!lift && z < 9250) { lift = true; w.Speak(LinesFly.Lift); } if (!heavy && z < 8650) { heavy = true; fly.Loose = Cargo; w.Speak(Lines07.Weight); }
            if (!cubes && z < 7500) { cubes = true; w.Speak(Lines07.Cubes, Lines07.Windows); } if (!caves && z < 6720) { caves = true; w.Speak(Lines07.Caves); }
            // What the cloud has put into the engine stops it, just when the glass is clear again.
            if (!cough && z < 4560) { cough = true; fly.Fail(w, 1, 1); }
            if (MathF.Abs(cloud - was) > .02f) { was = cloud; w.Blow(fine with { Mist = .06f * cloud, Snow = .07f * cloud, Dark = .24f * cloud, Cloud = float.Lerp(fine.Cloud, .97f, MathF.Min(1, cloud * 1.6f)), Gusts = .45f + .3f * cloud }, .5f); }
            // Whoever has left the wall stands too low before the edge, and has to circle for the rest in the valley.
            if (fly.Straight && z < 3500 && Ascent.Short(fly.At) > 230) { (fly.Straight, fly.Lags) = (false, null); Columns(w, fly); }
            yield return w.After(.1f);
        }
        w.Blow(fine, 1); fly.Air.More = null; (fly.Straight, fly.Lags, fly.Air.Slopes) = (false, null, 1); (fly.Icing, fly.Cloud) = (0, 0);
    }
    // The first is missed the least. All of it is missed later.
    private static readonly (string, string)[] Cargo = [("pass.threw.food", "the food"), ("pass.threw.blankets", "the blankets"), ("pass.threw.petrol", "the spare petrol")];
    // Rising air for whoever has been thrown back and has to climb once more: snow and ice dust that turn upward show it.
    private static void Columns(World w, Fly fly) { if (fly.Air.Columns.Count > 0) return; var gap = Lip; foreach (var (x, z, wide, fast) in new[] { (-700f, 7600f, 640f, 12f), (150, 4300, 640, 17) }) { var foot = Above(w, gap.X + x, gap.Z + z, 0); fly.Air.Columns.Add(new(foot, wide, fast)); fly.Plumes.Banners.Add(new(foot, new(0, fast, 0), 110, 110, 90, wide * .5f)); } }
    private static void Banners(Fly fly)
    {
        var gap = Lip;
        // The pass itself: a banner from each shoulder and a fall of snow through the middle, as long as it blows. In the lull they are gone.
        float Hard(int tick) => (Blows(tick) - .16f) / .84f; fly.Plumes.Banners.Add(new(gap + new Vector3(-820, 760, 0), new(4, -3, 24), 130, 55, 70, 0, Hard)); fly.Plumes.Banners.Add(new(gap + new Vector3(900, 700, 200), new(-5, -4, 24), 130, 55, 70, 0, Hard));
        fly.Plumes.Banners.Add(new(gap + new Vector3(80, 330, 100), new(0, -11, 22), 120, 40, 60, 0, Hard)); fly.Plumes.Banners.Add(new(gap + new Vector3(-560, -160, 1300), new(0, 13, 1), 34, 26, 40, 0, tick => .45f * Hard(tick)));
    }

    /// <summary>
    /// The gap. The wind falls through it in long breaths and takes the middle of the pass down with it. It climbs the left wall, close to the rock.
    /// Whoever comes high, waits for the lull or dares the wall gets through, and whoever does not is thrown back and may try again.
    /// </summary>
    public static IEnumerable<Func<bool>> Gap(World w)
    {
        w.Play("danger", .8f); w.Aim("Bring the plane through the pass", Lip); w.Blow(w.Coming with { Wind = new(6, 9), Gusts = .8f }, 8); var gap = Lip; var fly = w.Role as Fly; Vector3[] way = [gap + new Vector3(120, 260, 3000), gap + new Vector3(-400, 220, 1500), gap + new Vector3(-390, 170, 300), gap + new Vector3(-100, 60, -700)];
        if (fly == null) { w.Be(fly = new Fly(way, Pace) { Sea = Sea7, Ceiling = Top, Stays = true, Fuel = .5f, Endurance = 2600, Near = 420, Cloud = 0 }, cut: true); Columns(w, fly); Banners(fly); } else { Columns(w, fly); fly.Send(w, [fly.At, .. way[1..]]); } (fly.Near, fly.Low) = (420, 260);
        if (fly.Loose.Length == 0) fly.Loose = Cargo; int tries = 1; bool inside = false, soft = false, called = false, lied = false; var throat = new CaveWind(gap); var plane1 = fly; int banners = fly.Plumes.Banners.Count; throat.Show(fly.Plumes); fly.Hears = world => throat.Pipe(world, plane1.At); throat.Begin(w.Tick, w.Again); fly.Rock = Cliffs.Within; fly.Sun = 0;
        fly.Air.More = (tick, at, wind) => Breath(tick, at, wind, throat.Ease) + throat.Push(tick, at, plane1.At); w.Speak(LinesFly.Breath);
        while (!fly.There()())
        {
            var to = fly.At - gap; if (!inside && to.Z < 2300 && (tries == 1 || to.Y > -120)) { inside = true; throat.Begin(w.Tick, w.Again + tries - 1); w.Speak(tries == 1 ? Lines07.Take : Lines07.Piping); }
            // Thrown back: below the lip, or out again on the near side.
            if (inside && to.Z > 100 && (to.Y < -260 || to.Z > 3000)) { inside = false; tries++; w.Speak(tries == 2 ? LinesFly.Again : LinesFly.Wall); }
            // Past the lip the cold takes the cables. The rest of the pass is flown with half the controls.
            if (!soft && inside && to.Z < 900 && to.Y > -100) { soft = true; w.Say("cable", fly.At, who: "plane"); w.Speak(Lines07.Rudder); }
            // He shouts at the first piping, and once when there is nothing.
            if (inside) { var now = throat.Now(w.Tick); if (!called && now is { Side: not 0, In: > 60 } && to.Z < 2000) { called = true; w.Speak(now.Side < 0 ? LinesFly.Left : LinesFly.Right); } else if (called && !lied && throat.Lie > 0 && w.Tick > throat.Lie && now.Side == 0) { lied = true; w.Speak(LinesFly.Early); } }
            // Over the lip the low sun stands before the glass, and the frost lets go of it just when there is something to see.
            if (inside && to.Z < 450) fly.Sun = 1;
            fly.Plane.Soft = soft ? MathF.Min(1, fly.Plane.Soft + .12f) : 0;
            yield return w.After(.1f);
        }
        fly.Air.More = null; fly.Hears = null; fly.Rock = null; fly.Plumes.Banners.RemoveRange(banners, fly.Plumes.Banners.Count - banners); if (fly.Plane.Scars[0] + fly.Plane.Scars[1] > 0) w.Know("pass.scraped"); w.Know("pass.tries." + Math.Min(tries, 9)); if (fly.Thrown == 0) w.Know("pass.kept");
    }
    /// <summary>How hard the pass breathes out now, from 0 to 1. A breath takes 26 seconds, and the lull in it nine.</summary>
    public static float Blows(int tick) { float t = (tick / 60f + 6) / 26; t -= MathF.Floor(t); float up = Math.Clamp(t / .14f, 0, 1), down = Math.Clamp((.66f - t) / .12f, 0, 1); up = up * up * (3 - 2 * up); down = down * down * (3 - 2 * down); return .16f + .84f * MathF.Min(up, down); }
    private static Vector3 Breath(int tick, Vector3 at, Vector3 wind, float ease)
    {
        var to = at - Lip; float hard = Blows(tick) * (ease < .7f ? .45f : ease), low = Bell((to.Y - 80) / 620), wide = Bell(to.X / 1100), along = Bell((to.Z - 700) / 1900) * low * wide;
        // Against the plane through the whole gap, down behind the lip in the middle, up along the left wall.
        float middle = Bell((to.X - 80) / 330), wall = Bell((to.X + 470) / 170); return new(wind.X * (1 - along), wind.Y + along * hard * (wall * 8 - middle * 17), wind.Z + along * hard * 24 * (1 - .55f * wall));
    }

    /// <summary>
    /// The city, from the air: Danforth has the plates ready, and the best pictures are taken low, slow and level between towers that nobody has a map of.
    /// How many plates are good is known later, as the fact plates.N.
    /// </summary>
    public static IEnumerable<Func<bool>> City(World w)
    {
        w.Play("city", 1); w.Blow(w.Coming with { Wind = new(6, 1), Gusts = .2f }, 6); w.Rest(); var gap = Lip; var land = Snowfield; var fly = w.Role as Fly; Vector3 Over(float x, float z, float high) => Above(w, land.X + x, land.Z + z, high);
        Vector3[] way = [gap + new Vector3(-100, 60, -700), Over(-1000, -2300, 190), Over(-1450, -3800, 110), Over(-800, -4650, 95), Over(600, -4250, 90), Over(1900, -3300, 95)];
        if (fly == null) w.Be(fly = new Fly(way, Pace) { Sea = Sea7, Ceiling = Top, Cloud = 0, Fuel = .4f, Endurance = 2600, Stays = true }, cut: true); else fly.Send(w, way);
        fly.Sun = 1; while (!fly.Past(.12f)()) { fly.Plane.Soft = MathF.Max(0, fly.Plane.Soft - .06f); yield return w.After(.25f); } (fly.Plane.Soft, fly.Sun) = (0, 0); fly.Loose = [];
        fly.Sights = [(Above(w, -1620, -9250, 15), 260, "the dry river"), (Above(w, 350, -8050, 30), 240, "the ramparts"), (Above(w, 1550, -7350, 90), 270, "the round tower")];
        // While they circle the sun goes round to the north. Over the shelf it stands beside the way, and every ridge throws its shadow across.
        w.Blow(w.Coming with { SunWay = 22, SunHeight = 11 }, 140); w.Speak(Lines07.City, Lines07.City2, LinesFly.Plates); w.Aim("Photograph the city, low and level"); yield return fly.There(); w.Know("plates." + fly.Plates.Count(p => p > .3f)); fly.Sights = [];
    }

    /// <summary>
    /// The landing, on a shelf where nobody has ever stood. The snow that pours over its edge shows how the wind falls there. Whoever comes in low is pulled
    /// down before the edge, and whoever comes in high has little of the field left. Ridges of hard snow bend a ski, and that is felt again on the way home.
    /// </summary>
    public static IEnumerable<Func<bool>> Down(World w)
    {
        w.Play("city", .6f); var land = Snowfield; var fly = w.Role as Fly; var shelf = (Shelf)w.Level.Places.First(p => p is Shelf); Vector3 Over(float x, float z, float high) => Above(w, land.X + x, land.Z + z, high);
        // Around to the east, and back against the wind.
        if (fly == null) { w.Blow(w.Coming with { Wind = new(6, 1), Gusts = .2f, SunWay = 22, SunHeight = 11 }, 0); w.Be(fly = new Fly([Over(1300, -3750, 95), Over(1900, -3300, 95), Over(3100, -2100, 130)], Pace) { Sea = Sea7, Ceiling = Top, Cloud = 0, Fuel = .3f, Endurance = 2600, Stays = true }, cut: true); }
        fly.Plane.Snow = shelf.Height; shelf.Show(fly.Plumes.Banners); fly.Loose = [];
        // The sun stands over the city and takes the frost from the glass, just when one has to read the snow.
        fly.Sun = 1;
        w.Aim("Land on the shelf above the city", land); w.Speak(LinesFly.Land); fly.Air.More = (_, at, wind) => shelf.Push(at, wind); fly.Strip = Shelf.Edge - 60; Vector3 On(float along, float over) => shelf.At(along, Shelf.Way(along), over);
        fly.Send(w, Over(1900, -3300, 95), Over(3100, -2100, 130), On(3500, 0) with { Y = On(1200, 105).Y }, On(2500, 0) with { Y = On(1200, 74).Y }, On(Shelf.Edge + 60, 0) with { Y = On(1200, 27).Y }, On(1000, 4), On(850, 2), On(700, 2), On(550, 2), On(400, 2), On(200, 2), On(30, 2));
        bool near = false; while (!fly.There()()) { if (!near && fly.Left < Shelf.Edge + 1100) { near = true; w.Speak(LinesFly.Edge); } yield return w.After(.1f); }
        if (fly.Plane.Skis.Max() > .45f) w.Know("ski.bent"); w.Rest();
        // One engine after the other, and then nothing at all.
        w.Play("city", 0); w.Speak(LinesFly.Down); fly.Rests = true; yield return () => !fly.Loud; yield return w.After(2.5f); w.Speak(LinesFly.Nothing); yield return w.Hush(); yield return w.After(2);
        yield return w.Veil(); w.Hero.Feet = Over(0, 0, 0); w.Be(new Walk(), cut: true);
    }

    // ---- Chapter 14: home

    /// <summary>
    /// Off the ground before what comes up the ramp. Pieces of it already hold the skis to the snow, and the wheel has to rock the plane loose. Whatever else reaches
    /// it climbs on and has to be thrown off again. Then the pass once more, with one hand on the wheel and one on Danforth, who has looked back.
    /// </summary>
    // Under the way out the city breathes out, one mouth after the other. The breath carries a heavy plane, and something in it stays on the wings.
    private static readonly (float X, float Side, float Late)[] Mouths = [(840, -95, 0), (1080, 105, 3), (1310, -70, 5.5f), (1540, 120, 1.5f), (1760, -85, 4)];
    private static IEnumerable<(Vector3 Foot, float Late)> Throats(World w, Vector3 plane) { foreach (var (x, side, late) in Mouths) yield return (Above(w, plane.X + x, plane.Z + x * 440 / 3000 + side, 0), late); }
    private static float Out(int tick, float late) { float t = (tick / 60f + late) % 7; return Range.Smooth(0, .8f, t) * Range.Smooth(4.6f, 3, t); }
    private static float Over(Vector3 at, Vector3 foot) { float x = at.X - foot.X, z = at.Z - foot.Z, r = MathF.Sqrt(x * x + z * z); return Range.Smooth(95, 40, r) * Range.Smooth(260, 160, at.Y - foot.Y); }
    private static void Exhales(World w, Fly fly, Vector3 plane)
    {
        var throats = Throats(w, plane).ToArray(); fly.Air.More = (tick, at, wind) => { float up = 0; foreach (var (foot, late) in throats) up += Over(at, foot) * Out(tick, late); return wind + new Vector3(0, 11 * up, 0); };
        foreach (var (foot, late) in throats) fly.Plumes.Banners.Add(new(foot, new(-2, 23, 0), 74, 8, 60, 0, tick => Out(tick, late), 2.3f));
    }
    /// <summary>Mist comes after the plane, and in the mirror something stands in it.</summary>
    /// <param name="much">How clearly, from 0 to 1.</param>
    public static void Followed(Fly fly, float much) { var mist = new Pursuit(); (fly.Mirror.Mist, fly.Mirror.Stands) = (.9f, much); fly.Shows = (scene, sight) => mist.Draw(scene, fly, sight); }
    public static IEnumerable<Func<bool>> Home(World w, Vector3 plane, Vector3 gap)
    {
        yield return w.Veil(); w.Play("danger", 1); w.Aim("Take off", gap); w.Speak(Lines14.Starts, Lines14.Fly); float sea = 20000 * .3048f; bool petrol = !w.Facts.Contains("pass.threw.petrol"); var evening = w.Air;
        // Wind from the mountains stands against them. It is the only luck of this evening: a plane that has it before its nose needs half as much snow.
        w.Blow(evening with { Wind = new(-15, -2), Gusts = .35f, Drift = MathF.Max(evening.Drift, .22f) }, 0);
        static Vector3 Against(Vector3 wind, float over) => wind + new Vector3(-13 * Range.Smooth(70, 15, over), 0, 0);
        var fly = new Fly([Above(w, plane.X, plane.Z, 2), Above(w, plane.X + 900, plane.Z + 132, 45), Above(w, plane.X + 1900, plane.Z + 279, 150)], Pace) { Sea = sea, Ceiling = 7750, Fuel = petrol ? .3f : .16f, Endurance = 1500, Stays = true, Black = true, Clings = new() }; w.Be(fly, cut: true);
        if (w.Facts.Contains("ski.bent")) { fly.Bend(.7f); w.Speak(LinesFly.Ski); } foreach (var e in fly.Plane.Engines) (e.Heat, e.Cough) = (.5f, 40); (fly.Plane.Throttle, fly.Plane.Strong) = (.5f, 1.65f); fly.Air.More = (tick, at, wind) => Against(wind, fly.Plane.Over);
        // It comes out of the mist while its pieces hold the skis. The mirror shows it before anybody turns round. A plane that has flying speed gets rid of it.
        var it = (Shoggoth)w.Bring(new Shoggoth("ramp", Above(w, plane.X - 52, plane.Z - 40, 0)) { Open = true }); (it.Eyes, it.Long) = (.7f, 17); fly.Racer = new(it, 2); bool off = false; (fly.Mirror.Mist, fly.Mirror.Green) = (.22f, 1); yield return w.After(.1f);
        while (!fly.There()())
        {
            fly.Mirror.Real = off ? null : it.Feet - fly.At;
            if (!off && fly.Plane.Over > 25) { off = true; fly.Racer = null; fly.Plane.Strong = 1.25f; it.Rest(); (fly.Mirror.Mist, fly.Mirror.Green, fly.Mirror.Stands) = (.6f, 0, 0); w.Speak(Lines14.Caves); Exhales(w, fly, plane); var breath = fly.Air.More!; fly.Air.More = (tick, at, wind) => breath(tick, at, Against(wind, fly.Plane.Over)); }
            if (off) foreach (var (foot, late) in Throats(w, plane)) if (Out(w.Tick, late) > .1f) { if (Out(w.Tick - 6, late) <= .1f) w.Say("piping", foot, Vector3.UnitY, 1.2f, "city"); fly.Plane.Ice = MathF.Min(1, fly.Plane.Ice + .016f * Over(fly.At, foot) * Out(w.Tick, late)); }
            yield return w.After(.1f);
        }
        yield return w.Veil(); fly.Air.More = null; w.Beings.Remove(it); w.Blow(evening, 0);
        // Danforth looks back, and from here on the mirror shows why. Nobody says a word about it.
        fly = new Fly([gap + new Vector3(-150, 170, -3000), gap + new Vector3(-150, 160, -1400)], Pace) { Sea = sea, Ceiling = 7750, Fuel = petrol ? .2f : .09f, Endurance = 1500, Stays = true, Near = 500 }; w.Be(fly, cut: true); Followed(fly, .55f); w.Aim("Bring the plane through the pass", gap); w.Speak(Lines14.Tower); yield return fly.There(); fly.Mirror.Stands = 1;
        w.Speak(Lines14.Scream); fly.Send(w, gap + new Vector3(-150, 160, -1400), gap + new Vector3(-330, 165, -500), gap + new Vector3(-350, 160, 350), gap + new Vector3(-60, 150, 1500)); fly.Seize(w, -1); int next = w.Tick + 60 * 9, times = 1;
        fly.Rock = at => Cliffs.Within(at - gap); fly.Sun = .3f; while (!fly.There()()) { if (fly.Grab <= 0 && times < 4 && w.Tick >= next) { times++; next = w.Tick + 60 * 8; fly.Seize(w, times % 2 == 0 ? 1 : -1); } yield return w.After(.25f); } w.Be(new Walk(), cut: true);
    }
}
