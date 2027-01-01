using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>What one sees of the night in which somebody asks for cold water: her, what she holds, ice that grows where her hands have closed, and the spring that freezes.</summary>
internal static class Frost
{
    private static float Dice(int k) => Maker.Dice(k, 1201);
    private static float Smooth(float t) => Easing.Smooth(Math.Clamp(t, 0, 1));

    /// <summary>Ice that has shot out of the ground: blades that lean away from the middle, and a white crust round their feet.</summary>
    private static readonly House[] Flowers = [.. Enumerable.Range(0, 3).Select(kind => new House("yunomori-ice-" + kind, (m, _, _) =>
    {
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.399f + kind, r = .03f + .15f * Sqrt(i / 17f), l = (.62f - .42f * Sqrt(i / 17f)) * (.65f + .6f * Dice(i + kind * 40)), lean = .12f + .75f * r / .18f * (.6f + .6f * Dice(i + 20 + kind * 40)); var way = Vector3.Normalize(new Vector3(Cos(a) * lean, 1, Sin(a) * lean)); var foot = new Vector3(Cos(a) * r, -.04f, Sin(a) * r); float thick = .012f + .030f * l;
            m.Tube(Snow.Ice, [foot, foot + way * l * .35f, foot + way * l * .75f, foot + way * l], t => thick * (t < .12f ? .8f + t * 1.6f : Pow(1 - (t - .12f) / .88f, .75f)) + .0006f, new(.30f + .45f * Dice(i + 60), 0, 0), 5, (t, turn) => 1 + .16f * Sin(turn * 2 + i), i, true);
        }
    }, .7f))];
    /// <summary>A stone from the stove, tied up in a cloth: the four corners go over it and make a knot with two ears.</summary>
    private static readonly House Stone = new("yunomori-hot-stone", (m, _, _) =>
    {
        // Down from the knot the cloth lies in folds, and further below the stone fills them.
        Vector3 On(float u, float v) { float a = u * Tau, down = v * PI * .94f + .10f, folds = Pow(1 - v, 1.6f), r = Sin(down) * (1 + folds * (.20f * Sin(a * 8 + 1) + .11f * Sin(a * 13)) + .05f * Sin(a * 2 + 1) + .03f * Sin(a * 3 + v * 4)); return new(Cos(a) * .061f * r, .046f + .044f * Cos(down) + .010f * folds, Sin(a) * .053f * r); }
        m.Sheet(Looks.Indigo, On, 56, 18, Vector3.UnitY, (u, v) => new(u * .36f, v * .14f), (_, v) => { float shade = .75f + .5f * Smooth(v * 3); return new(shade, shade, shade, 1); }, (u, v, n) => Vector3.Dot(n, On(u, v) - new Vector3(0, .046f, 0)) < 0 ? -n : n);
        m.Stone(Looks.Indigo, new(0, .100f, 0), new(.026f, .020f, .022f), 5, .3f, new(.9f, .9f, .9f), 6);
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Indigo, [new(s * .006f, .101f, 0), new(s * .024f, .110f, s * .004f), new(s * .044f, .106f, s * .010f), new(s * .058f, .092f, s * .015f)], t => .0045f + .013f * t * (1 - .35f * t), Vector3.One, 10, (t, turn) => .55f + .45f * Abs(Cos(turn)), 3, true);
    }, .3f);
    private static readonly House Cup = new("yunomori-cup", (m, _, _) => m.Turned(Looks.Clay, default, [new(.026f, 0), new(.036f, .012f), new(.040f, .045f), new(.041f, .062f), new(.037f, .062f), new(.035f, .050f), new(0, .049f)], new(.62f, .66f, .64f), 22), .2f);

    /// <summary>On the turntable, to be painted for the scroll: she holds what is warm.</summary>
    public static void Shows() => Show.Add("guest", c => { var at = new Vector3(0, 1.22f, .30f); Folk.People.Draw(c, new("yuki", default, Vector3.UnitZ, at, Bow: .14f, Still: 1, Holds: true, Barefoot: true, Takes: at, Took: 1)); Stone.Draw(c, Matrix4x4.CreateTranslation(at - new Vector3(0, .045f, .045f))); });

    private static readonly PuffField Puffs = new(420, new PuffStyle { Erosion = .5f, Translucency = .85f, Billows = 1.5f, Strokes = 1 });
    private static readonly Vector3 White = new(.74f, .79f, .86f);

    public static void Draw(ProjectGame w, Canvas canvas, ColdWater.Now n)
    {
        var middle = BathYard.On(0, 0); if (Vector3.Distance(canvas.Eye, middle) > 160) return; float ice = float.Lerp(n.Frosts, n.Frost, canvas.Blend), clock = n.Clock + canvas.Blend; Puffs.Clear();
        // Where the edge of the frost runs, the last of the steam stands up and falls down as snow.
        if (ice is > .02f and < 1) for (int i = 0; i < 90; i++) { float q = Math.Clamp(ice * 1.12f + .10f * (Dice(i) - .6f), 0, 1), x = 39 - q * 60, along = Math.Clamp((x + 10) / 49, 0, 1); var p = BathYard.Stream(along) + new Vector3(Dice(i + 100) * 2.4f - 1.2f, 0, Dice(i + 200) * 2.4f - 1.2f); float age = (clock * .012f + Dice(i + 300)) % 1; Puffs.Add(new Puff(p + new Vector3(0, 1.5f * (1 - age * age), 0), .05f + .22f * (1 - age), White, .26f * Smooth(age * 6) * Smooth((1 - age) * 3), Dice(i + 400), 0, .3f, canvas.Time - age, .2f)); }
        foreach (var (at, size, tick, seed) in n.Flowers)
        {
            if (!canvas.Sees(at, 1, 45)) continue; float age = clock - tick, up = age < 0 ? 0 : Smooth(age / 7) * (1 + .10f * Exp(-age / 5) * Sin(age * .9f)), melts = Smooth((age - 1500) / 300); if (up <= 0 || melts >= 1) continue; float big = size * (.75f + .5f * Dice(seed));
            Flowers[(seed % 3 + 3) % 3].Draw(canvas, Matrix4x4.CreateScale(big * (1 - .4f * melts), big * up * (1 - melts), big * (1 - .4f * melts)) * Matrix4x4.CreateRotationY(seed * 1.7f) * Matrix4x4.CreateTranslation(at));
            if (age < 40) for (int i = 0; i < 5; i++) { float a = (i + Dice(seed + i)) * 1.26f, o = age / 40; Puffs.Add(new Puff(at + new Vector3(Cos(a), 0, Sin(a)) * (.15f + .6f * Sqrt(o)) + new Vector3(0, .12f + .35f * o, 0), .12f + .30f * o, White, .22f * Smooth((1 - o) * 1.6f), Dice(i + seed), 0, .3f + .5f * o, canvas.Time - o, .2f)); }
        }
        // Where the blade went through her: a spray of snow, or splinters of ice when she was a body.
        foreach (var (at, solid, tick) in n.Chips)
        {
            float age = (clock - tick) / 46; if (age is <= 0 or >= 1) continue; for (int i = 0; i < 16; i++) { float a = Dice(i + tick) * Tau, up = Dice(i * 3 + tick) - .25f, far = age * (.5f + .9f * Dice(i * 5 + tick)); var p = at + new Vector3(Cos(a) * far, up * age * 1.2f - 1.6f * age * age, Sin(a) * far); Puffs.Add(new Puff(p, solid ? .022f + .02f * Dice(i) : .06f + .16f * age, solid ? new(.85f, .92f, 1) : White, (solid ? .85f : .20f) * Smooth((1 - age) * 2), Dice(i + 900), 0, solid ? .05f : .4f, canvas.Time - age, .05f)); }
        }
        if (n.Stone is { } lies) { Stone.Draw(canvas, Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateRotationY(lies.X * 3) * Matrix4x4.CreateTranslation(lies)); Steams(canvas, lies + new Vector3(0, .10f, 0), clock, 1); canvas.Lights.Add(LocalLight.Point(lies + new Vector3(0, .35f, 0), new Vector3(1, .46f, .18f) * .05f, 3.5f, false) with { Scatter = .3f, Falloff = 1.5f }); }
        if (n.Carries > 0)
        {
            var right = Vector3.Normalize(Vector3.Cross(canvas.Front, Vector3.UnitY)); var up = Vector3.Cross(right, canvas.Front); var at = canvas.Eye + canvas.Front * .560f - right * .146f - up * (.236f + .003f * Sin(canvas.Time * 2.1f)); int first = canvas.Scene.Batches.Count; Stone.Draw(canvas, Matrix4x4.CreateScale(.86f) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, -canvas.Front.X, -canvas.Front.Y, -canvas.Front.Z, 0, at.X, at.Y, at.Z, 1), RenderPass.Color);
            for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer }; Steams(canvas, at + up * .06f, clock, .45f); canvas.Lights.Add(LocalLight.Point(at + up * .12f + canvas.Front * .1f, new Vector3(1, .46f, .18f) * .03f, 3, false) with { Scatter = .2f, Falloff = 1.5f });
        }
        Her(w, canvas, n, clock); Others(w, canvas, n);
        if (Puffs.Count > 0) Puffs.Draw(canvas.Scene);
    }

    private static void Steams(Canvas canvas, Vector3 at, float clock, float much) { for (int i = 0; i < 12; i++) { float age = (clock / 95 + Dice(i + 500)) % 1; Puffs.Add(new Puff(at + new Vector3((Dice(i + 520) - .5f) * .12f * (1 + age), .55f * age * (.6f + .4f * much), (Dice(i + 540) - .5f) * .12f * (1 + age)), (.05f + .20f * age) * (.4f + .6f * much), White, .16f * much * Smooth(age * 5) * Smooth((1 - age) * 1.5f), Dice(i + 560), 0, .3f + .6f * age, canvas.Time - age, .2f)); } }

    private static void Her(ProjectGame w, Canvas canvas, ColdWater.Now n, float clock)
    {
        string step = n.Visits ? "knock" : w.Fact("hunt.water"); float t = n.T + canvas.Blend;
        if (n.Guest is not { } g)
        {
            if (step != "knock" || t < ColdWater.Sinks) return; var stands = n.Left > 0 ? ColdWater.Away(n.Left + canvas.Blend) : ColdWater.Her; if (!canvas.Sees(stands, 2, 80)) return;
            // On her way back the snow closes behind her, until one cannot say any more which of the two is she.
            if (n.Left > 0) { float turns = Smooth(n.Left / 50f), gone = n.Left / (float)ColdWater.Leaves; for (int i = 0; i < 60; i++) { float age = (clock * .010f + Dice(i + 900)) % 1; Puffs.Add(new Puff(stands + new Vector3((Dice(i + 920) - .5f) * .9f, 1.75f * Dice(i + 940), (Dice(i + 960) - .5f) * .9f), .16f + .30f * age, White, .34f * Smooth(gone * 3 - 1.9f) * Smooth(age * 4) * Smooth((1 - age) * 2), Dice(i + 980), 0, .3f + .4f * age, canvas.Time - age, .3f)); } if (gone > .97f) return; var way = Vector3.Normalize(ColdWater.Away(2000) - ColdWater.Her); Folk.People.Draw(canvas, new("yuki", stands, Vector3.Normalize(Vector3.Lerp(new(-.80f, 0, -.60f), way, turns) + new Vector3(0, 0, .001f)), stands + way * 4 + new Vector3(0, 1.4f, 0), Barefoot: true)); Glow(canvas, stands); return; }
            // She listens to the door with her side to you, as somebody who is not sure that she may come in. She is blind, and looks up only when something is warm.
            var side = Vector3.Normalize(new Vector3(-.80f, 0, -.60f)); Folk.People.Draw(canvas, new("yuki", stands, side, stands + side * 3 + new Vector3(-.2f, .75f, .8f), Says: t is > ColdWater.Begs and < ColdWater.Begs + 190 ? "Forgive me. A cup of cold water." : null, Since: (t - ColdWater.Begs) / 60)); Glow(canvas, stands); return;
        }
        if (g.Mood == GuestMood.Gone) return; var her = canvas.Between(g.FeetBefore, g.Feet); if (!canvas.Sees(her, 2, 90)) return; var ahead = Vector3.Normalize(Vector3.Lerp(g.AheadBefore, g.Ahead, canvas.Blend)); float took = float.Lerp(g.TookBefore, g.Took, canvas.Blend), since = g.Ticks + canvas.Blend; var to = Vector3.Lerp(g.ToBefore, g.To, canvas.Blend); bool glides = g.Mood is GuestMood.Goes && Vector3.Distance(g.Feet, g.FeetBefore) > .03f;
        string? says = w.VoiceTicks > 0 && (w.Voice.Contains("she says") || w.Voice.Contains("“She is not cold")) ? w.Voice : null; Vector3? look = g.Mood switch { GuestMood.Kneels => canvas.Eye, GuestMood.Drinks => n.Cup >= 3 ? n.Child + new Vector3(0, 1.05f, 0) : n.Yasu + new Vector3(0, .9f, 0), GuestMood.Holds or GuestMood.Bitten => her + ahead * .5f + new Vector3(0, 1.0f, 0), GuestMood.Seeks when g.Ticks % 220 is > 150 => her + ahead * 3 + new Vector3(Sin(since * .02f) * 2, 1.4f, 0), GuestMood.Freezes => BathYard.On(BathYard.Pool.X, BathYard.Pool.Y, .2f), _ => to }; if (g.Mood == GuestMood.Comes) look = ahead * 3 + her + new Vector3(0, 1.4f, 0);
        // A kneeling body is placed by its knees, with the feet under it.
        int first = canvas.Scene.Batches.Count; var flinch = g.Open ? Blade.Flinch.Of(canvas, w, g) : default; bool cup = g.Mood == GuestMood.Drinks && n.Cup is 2 or 3; var shifts = Vector3.Zero;
        // What is in her hands goes with them when the blow bends her over it.
        void Gives(Folk.Stance s) { var was = (s.At("hand.L") + s.At("hand.R")) / 2; s = flinch.Does(s, false); shifts = (s.At("hand.L") + s.At("hand.R")) / 2 - was; }
        Folk.People.Draw(canvas, new("yuki", her, ahead, look, g.Sits, says, says == null ? 0 : (400 - w.VoiceTicks) / 60f, Bow: g.Mood switch { GuestMood.Blows => since < 46 ? -.10f * Smooth(since / 40) : .16f, GuestMood.Goes when glides => .20f, GuestMood.Kneels => .16f, GuestMood.Freezes when g.Dips > 0 => .42f, GuestMood.Bursts => .12f, _ => 0 }, Still: .5f, Holds: took > .02f || cup, Barefoot: true, Grip: cup ? .040f : 0, Lift: cup && n.Cup == 2 ? 1 : 0, Takes: took > .01f ? to : null, Took: took, Glides: glides, Stance: flinch.Any ? Gives : null, Pain: flinch.Pain)); Great.Binding.Keep(canvas, w, g, first);
        if (cup) Cup.Draw(canvas, Folk.People.Held("yuki")); Glow(canvas, her);
        // What she holds: a stone in its cloth, or somebody's breath, round and white between two hands.
        if (g.Has != "" && g.Open)
        {
            float left = g.Left / (float)g.All; var at = to - ahead * .045f + new Vector3(ahead.Z, 0, -ahead.X) * shifts.X + new Vector3(0, shifts.Y, 0) + ahead * shifts.Z; if (g.Has == "stone") { Stone.Draw(canvas, Matrix4x4.CreateTranslation(0, -.045f, 0) * Matrix4x4.CreateRotationY(Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(at)); Steams(canvas, at + new Vector3(0, .04f, 0), clock, .8f * left); }
            else if (g.Has == "breath") for (int i = 0; i < 22; i++) { float a = i * 2.399f + clock * .02f, y = 1 - 2 * (i + .5f) / 22, r = Sqrt(1 - y * y) * .085f * (.6f + .4f * left); Puffs.Add(new Puff(at + new Vector3(Cos(a) * r, y * .075f, Sin(a) * r), .085f, new(.90f, .94f, 1), .22f * Smooth(left * 3), Dice(i), 0, .2f, canvas.Time * .4f, .08f)); }
            canvas.Lights.Add(LocalLight.Point(at + ahead * .10f + new Vector3(0, .10f, 0), (g.Has is "stone" or "lamp" ? new Vector3(1, .50f, .22f) : new Vector3(.62f, .78f, 1)) * (.035f * left + .008f), 2.6f, false) with { Scatter = .2f, Falloff = 1.4f });
        }
        Blade.Give.Sway(canvas, w, g, first); Blade.Paint.Outline(canvas, w, g, first);
        // Snow goes with her, and most of it when she glides.
        var back = Vector3.Normalize(g.Feet - g.FeetBefore + ahead * .001f); int many = glides ? 46 : 14; for (int i = 0; i < many; i++) { float age = (clock * (glides ? .035f : .012f) + Dice(i + 640)) % 1; var p = her + new Vector3(Dice(i + 660) - .5f, 0, Dice(i + 680) - .5f) * (glides ? .55f : .9f) + new Vector3(0, glides ? 1.5f * Dice(i + 700) * (1 - .6f * age) : .05f + .25f * Dice(i + 700), 0) - (glides ? back * (1.7f * age) : default); Puffs.Add(new Puff(p, glides ? .09f + .30f * age : .10f + .14f * age, White, (glides ? .20f : .07f) * Smooth(age * 5) * Smooth((1 - age) * 1.5f), Dice(i + 720), 0, .3f + .5f * age, canvas.Time - age, .2f)); }
        // Under her arms the frost runs out in a ring before the ice comes.
        if (g.Mood == GuestMood.Bursts && since < 44) for (int i = 0; i < 40; i++) { float a = i * Tau / 40, o = Smooth(since / 40), r = 1.9f * o * (.85f + .3f * Dice(i + 740)); Puffs.Add(new Puff(Guest.Floor(g.Feet + new Vector3(Cos(a) * r, 0, Sin(a) * r)) + new Vector3(0, .05f, 0), .10f + .10f * o, new(.85f, .92f, 1), .30f * Smooth(since / 8), Dice(i + 760), 0, .25f, canvas.Time, .05f)); }
        // Her breath: a white wall that gets wider.
        if (g.Mood == GuestMood.Blows && since > 46) for (int i = 0; i < 130; i++) { float start = Dice(i + 800) * 46, age = (since - 46 - start) / 52; if (age is <= 0 or >= 1) continue; float far = 13 * age, wide = .12f + .26f * far; var side = new Vector3(-ahead.Z, 0, ahead.X); var p = g.Head + ahead * (.2f + far) + side * ((Dice(i + 820) - .5f) * wide) + new Vector3(0, (Dice(i + 840) - .5f) * wide * .8f - .10f * far, 0); Puffs.Add(new Puff(p, .10f + .85f * age, White, .28f * Smooth(age * 8) * Smooth((1 - age) * 1.7f) * Math.Clamp((Vector3.Distance(p, canvas.Eye) - .4f) / .8f, 0, 1), Dice(i + 860), 0, .25f + .5f * age, canvas.Time - age, .3f)); }
    }
    /// <summary>The night around her is a little lighter than it should be.</summary>
    private static void Glow(Canvas canvas, Vector3 her) => canvas.Lights.Add(LocalLight.Point(her + new Vector3(-.5f, 2.5f, -1.5f), new Vector3(.55f, .72f, 1) * .10f, 6) with { Scatter = .1f, Falloff = 1.2f, Specular = .2f });

    /// <summary>The child in the open door, and her father with the cup.</summary>
    private static void Others(ProjectGame w, Canvas canvas, ColdWater.Now n)
    {
        string step = w.Fact("hunt.water"); bool after = step == "after"; if (!after && !(step == "fight" && n.Frost > .5f)) return; var stands = after ? canvas.Between(n.ChildBefore, n.Child) : ColdWater.Door; var her = n.Guest?.Feet ?? canvas.Eye; string voice = w.VoiceTicks > 0 ? w.Voice : "";
        var ahead = after ? n.ChildAhead : Vector3.Normalize((her - stands) with { Y = 0 }); Folk.People.Draw(canvas, new("koyuki", stands, ahead, n.Guest is { Mood: not GuestMood.Gone } g ? g.Head : canvas.Eye, Says: voice.Contains("asks Koyuki") ? voice : null, Since: (260 - w.VoiceTicks) / 60f));
        if (!after || n.Yasu == default) return; var feet = canvas.Between(n.YasuBefore, n.Yasu); string? says = voice.Contains("says Yasu") || voice.Contains("We sang") ? voice : null;
        Folk.People.Draw(canvas, new("yasu", feet, n.YasuAhead, n.Guest?.Head ?? canvas.Eye, Says: says, Since: (380 - w.VoiceTicks) / 60f, Bow: n.Goes ? 0 : .16f, Holds: n.Cup == 1, Idles: false)); if (n.Cup == 1) Cup.Draw(canvas, Folk.People.Held("yasu"));
    }
}
