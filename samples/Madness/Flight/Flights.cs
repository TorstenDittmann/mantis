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

    // ---- Chapter 5: seven hundred miles in two gales

    public static IEnumerable<Func<bool>> Gales(World w)
    {
        const float Sea = 60; w.Play("awe", .5f); w.Aim("Take her up"); w.Speak(Lines05.Flight, Lines05.Shaft);
        var fly = new Fly([Above(w, 30, 0, 2), new(30, 120, -1800), new(-200, 420, -4600)], Pace) { Sea = Sea, Stays = true }; w.Be(fly, cut: true); yield return fly.There();
        // The first gale: cloud with ice in it above, a calm layer full of blown snow and hills below. The player chooses.
        w.Aim("Get through the storm"); w.Speak(LinesFly.Gale); var fine = w.Air; w.Blow(fine with { Wind = new(24, 11), Gusts = .95f, Cloud = .9f, Snow = .35f, Mist = .25f }, 8);
        fly = new Fly([new(-300, 1300, -5200), new(-700, 1350, -8200), new(-500, 1300, -11200)], Pace) { Sea = Sea, Stays = true, Fuel = .7f }; w.Be(fly, cut: true);
        for (bool said = false; !fly.There()();) { bool low = fly.Plane.Over < 160; fly.Icing = low ? 0 : .021f; if (!said && fly.Plane.Ice > .35f) { said = true; w.Speak(Lines05.Ice); } yield return w.After(.5f); }
        fly.Icing = 0; w.Speak(Lines05.Engine, LinesFly.Pump); fly.Fail(w, 1); fly.Send(w, new(-500, 1300, -11200), new(-300, 1250, -13200), new(-100, 1300, -15600)); yield return fly.There();
        // Out of the cloud, into copper light, and the mirage.
        w.Blow(fine with { Wind = new(5, 2), Gusts = .15f, Cloud = .45f }, 12); w.Aim("Fly northwest"); w.Speak(Lines05.Larsen, Lines05.Mirage, Lines05.Mirage2); fly.Send(w, new(-100, 1300, -15600), new(-200, 1500, -18200), new(0, 1500, -20000)); yield return fly.There(); w.Be(new Walk(), cut: true);
    }

    // ---- Chapter 7: over the pass

    /// <summary>The lightened plane gives up a little above the gap.</summary>
    private const float Top = 7650;
    /// <summary>Up from the camp, and then as high as the pass. The engines alone hardly do it. The air that climbs the black slopes does.</summary>
    public static IEnumerable<Func<bool>> Climb(World w)
    {
        // Wind from the east climbs the western side of the valley.
        w.Blow(w.Air with { Wind = new(-12, 4), Gusts = .6f }, 0); w.Play("awe", .5f); w.Aim("Take her up, toward the pass", Range.Gap); w.Speak(Lines07.Start);
        var fly = new Fly([Above(w, 20, 30, 2), new(60, 160, -2200), Above(w, 500, -5200, 420)], Pace) { Ceiling = Top, Stays = true, Fuel = .8f, Endurance = 2600 }; w.Be(fly, cut: true); yield return fly.There();
        var gap = Range.Gap; var from = new Vector3(gap.X, gap.Y - 900, gap.Z + 10000);
        w.Speak(LinesFly.Lift, Lines07.Cubes, Lines07.Windows, Lines07.Caves); w.Aim("Find air that rises, and climb as high as the pass", gap); fly = new Fly([from, new(gap.X - 200, gap.Y - 500, gap.Z + 7500), gap + new Vector3(-300, 200, 4800)], Pace) { Ceiling = Top, Stays = true, Fuel = .6f, Endurance = 2600, Near = 900 }; w.Be(fly, cut: true); Columns(w, fly); yield return fly.There();
    }
    // Snow and ice dust that turn upward show them.
    private static void Columns(World w, Fly fly) { var gap = Range.Gap; fly.Air.Columns.Add(new(Above(w, gap.X - 700, gap.Z + 7600, 0), 640, 12)); fly.Air.Columns.Add(new(Above(w, gap.X + 550, gap.Z + 5200, 0), 470, 14)); }

    /// <summary>
    /// The gap. The wind falls through it in long breaths and takes the middle of the pass down with it. It climbs the left wall, close to the rock.
    /// Whoever comes high, waits for the lull or dares the wall gets through, and whoever does not is thrown back and may try again.
    /// </summary>
    public static IEnumerable<Func<bool>> Gap(World w)
    {
        w.Play("danger", .8f); w.Aim("Bring the plane through the pass", Range.Gap); w.Blow(w.Air with { Wind = new(6, 9), Gusts = .8f }, 8); var gap = Range.Gap; var fly = w.Role as Fly; Vector3[] way = [gap + new Vector3(-300, 260, 4800), gap + new Vector3(-400, 220, 2200), gap + new Vector3(-390, 170, 300), gap + new Vector3(0, 200, -1200)];
        if (fly == null) { w.Be(fly = new Fly(way, Pace) { Ceiling = Top, Stays = true, Fuel = .5f, Endurance = 2600, Near = 420 }, cut: true); Columns(w, fly); } else fly.Send(w, way);
        int began = w.Tick, tries = 1; bool inside = false; fly.Air.More = (tick, at, wind) => Breath(tick - began, at, wind); w.Speak(LinesFly.Breath);
        while (!fly.There()())
        {
            var to = fly.At - gap; if (!inside && to.Z < 2300) { inside = true; w.Speak(tries == 1 ? Lines07.Take : Lines07.Piping); }
            // Thrown back: below the lip, or out again on the near side.
            if (inside && to.Z > 100 && (to.Y < -260 || to.Z > 3000)) { inside = false; tries++; w.Speak(tries == 2 ? LinesFly.Again : LinesFly.Wall); }
            yield return w.After(.25f);
        }
        fly.Air.More = null; w.Know("pass.tries." + Math.Min(tries, 9));
    }
    /// <summary>How hard the pass breathes out now, from 0 to 1. A breath takes 26 seconds, and the lull in it nine.</summary>
    public static float Blows(int tick) { float t = (tick / 60f + 6) / 26; t -= MathF.Floor(t); float up = Math.Clamp(t / .14f, 0, 1), down = Math.Clamp((.66f - t) / .12f, 0, 1); up = up * up * (3 - 2 * up); down = down * down * (3 - 2 * down); return .16f + .84f * MathF.Min(up, down); }
    private static Vector3 Breath(int tick, Vector3 at, Vector3 wind)
    {
        var to = at - Range.Gap; float hard = Blows(tick), low = Bell((to.Y - 80) / 620), wide = Bell(to.X / 1100), along = Bell((to.Z - 700) / 1900) * low * wide;
        // Against the plane through the whole gap, down behind the lip in the middle, up along the left wall.
        float middle = Bell((to.X - 80) / 330), wall = Bell((to.X + 470) / 170); return new(wind.X * (1 - along), wind.Y + along * hard * (wall * 8 - middle * 17), wind.Z + along * hard * 24 * (1 - .55f * wall));
    }

    /// <summary>The city, from the air: down to where the wind is still, low over it, and a landing on the snow above.</summary>
    public static IEnumerable<Func<bool>> City(World w)
    {
        w.Play("city", 1); w.Blow(w.Air with { Wind = new(4, 0), Gusts = .2f }, 6); w.Rest(); var gap = Range.Gap; var land = Range.Landing; var fly = w.Role as Fly; Vector3[] way = [gap + new Vector3(0, 200, -1200), land + new Vector3(-900, 620, 3200), land + new Vector3(-1500, 330, -2200), land + new Vector3(-1200, 210, -5200)];
        if (fly == null) w.Be(fly = new Fly(way, Pace) { Ceiling = Top, Fuel = .4f, Endurance = 2600, Stays = true }, cut: true); else fly.Send(w, way); yield return fly.Past(.12f);
        w.Speak(Lines07.City, Lines07.City2, Lines07.River); yield return fly.There();
        w.Aim("Land on the snowfield above the city", land); w.Speak(LinesFly.Land); fly.Send(w, land + new Vector3(-1200, 210, -5200), land + new Vector3(-200, 240, -6400), land + new Vector3(500, 100, -4600), land + new Vector3(200, -140, -2900), Above(w, land.X, land.Z - 900, 2)); yield return fly.There(); w.Hero.Feet = land; w.Be(new Walk(), cut: true); w.Rest();
    }

    // ---- Chapter 14: home

    /// <summary>Off the ground through what comes up the ramp, and over the pass once more, with one hand on the wheel and one on Danforth.</summary>
    public static IEnumerable<Func<bool>> Home(World w, Vector3 plane, Vector3 gap)
    {
        w.Play("danger", .8f); w.Aim("Take off", gap); w.Speak(Lines14.Fly); float sea = 20000 * .3048f; var fly = new Fly([Above(w, plane.X, plane.Z, 2), new(1500, 40, 520), new(3000, 150, 700)], Pace) { Sea = sea, Ceiling = 7750, Fuel = .3f, Endurance = 1500, Stays = true }; w.Be(fly, cut: true); yield return fly.There();
        fly = new Fly([gap + new Vector3(-150, 170, -3000), gap + new Vector3(-150, 160, -1400)], Pace) { Sea = sea, Ceiling = 7750, Fuel = .2f, Endurance = 1500, Stays = true, Near = 500 }; w.Be(fly, cut: true); w.Aim("Bring the plane through the pass", gap); yield return fly.There();
        w.Speak(Lines14.Scream); fly.Send(w, gap + new Vector3(-150, 160, -1400), gap + new Vector3(0, 130, 0), gap + new Vector3(0, 150, 1500)); yield return fly.There(); w.Be(new Walk(), cut: true);
    }
}
