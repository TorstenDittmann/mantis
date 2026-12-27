using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Everybody who comes behind whoever walks ahead. One hears them the whole way. Below the gate the road turns sharply, and whoever looks back from there sees all their lights on the slope at once: that is the night parade.
/// They do what the one light does, one after the other from the front to the back: they stop, lift their lanterns when you stand still, and go dark when yours goes out.
/// </summary>
internal sealed class Followers
{
    private const int Many = 58; private const float Apart = 2.7f, Turned = 24;
    private static float Dice(int i, uint k) => Maker.Dice(i, 6300 + k);
    /// <summary>Between the slope and the road below it stand no trees, so that one sees across.</summary>
    internal static bool Clear(Vector3 p)
    {
        var (a, b, c) = Corners.Value; if (p.X < b.X - 30 && p.X < c.X - 3 && p.X < a.X - 3 || MathF.Abs(p.X - b.X) > 140 || MathF.Abs(p.Z - b.Z) > 140) return false; float Side(Vector3 u, Vector3 v) => (v.X - u.X) * (p.Z - u.Z) - (v.Z - u.Z) * (p.X - u.X); float x = Side(a, b), y = Side(b, c), z = Side(c, a); return x > 0 && y > 0 && z > 0 || x < 0 && y < 0 && z < 0;
    }
    private static readonly Lazy<(Vector3 A, Vector3 B, Vector3 C)> Corners = new(() => (Front.Down(18), Front.Down(Front.Bend), Front.Down(Front.Bend + 92)));

    private sealed class One { public Vector3 Feet, Before, Ahead; public float Lit = 1, LitBefore = 1, Up, UpBefore; public bool There; }
    // Beside the road below the slope some stand and wait for a light. When it comes they bow, light their own, and walk along behind it. So there are always more of them.
    private const int Joins = 13; private sealed class Waiter { public Vector3 Home, Feet, Before, Ahead; public float Bow, BowBefore, Lit, LitBefore; public int Since; }
    private Waiter[]? _waiters; private float _more;
    private void Waiting(ProjectGame w, Func<float, float, Vector3> at, float walked, float gone, bool dark, float dawn)
    {
        var h = w.Hunter; _waiters ??= [.. Enumerable.Range(0, Joins).Select(i => { float s = Front.Bend + 47 + i * 12.5f + 5 * Dice(i, 11), side = (Dice(i, 12) < .5f ? -1 : 1) * (3.5f + 1.1f * Dice(i, 13)); var on = Front.Down(s); var way = Unit(Flat(Front.Down(s + 1) - on)); var home = Ground.On(on + Scale(Right(way), side)); return new Waiter { Home = home, Feet = home, Before = home, Ahead = Unit(Flat(on - home)) }; })];
        int come = 0; for (int i = 0; i < Joins; i++)
        {
            var o = _waiters[i]; (o.Before, o.BowBefore, o.LitBefore) = (o.Feet, o.Bow, o.Lit); float far = Far(o.Home, h.Feet); if (o.Since == 0 && (dark || far > 15 || dawn > .5f)) continue; o.Since++; if (o.Since == 1) w.Cue("cloth", o.Feet + new Vector3(0, 1, 0), 1); if (o.Since == 130) w.Cue("paper", o.Feet + new Vector3(0, 1.6f, 0), 1);
            // It bows until the light has gone by.
            bool passed = o.Since > 130 && (far > 7 || o.Since > 330); if (o.Since > 130 && !passed && o.Bow < .1f) o.Since = 130; o.Bow += Math.Clamp((o.Since < 110 ? 1 : 0) - o.Bow, -.022f, .022f); o.Lit += Math.Clamp((dark || o.Since < 130 || dawn > .35f + .03f * i ? 0 : 1) - o.Lit, -.05f, .02f);
            if (!passed && o.Lit < 1) { var to = Flat(h.Feet - o.Feet); if (Length(to) > .5f) o.Ahead = Turn(o.Ahead, Unit(to), .06f); continue; } come++; float s = MathF.Max(1, gone - 10.8f - (Joins - i) * .2f - come * 1.5f); var goal = at(s, (i % 2 == 0 ? -1 : 1) * .7f); var way_ = Flat(goal - o.Feet); float left = Length(way_); if (left < .02f) continue; float step = MathF.Min(left, MathF.Min(left * .03f, 3.4f / 60)); o.Feet = Ground.On(o.Feet + Scale(way_, step / left)); o.Ahead = Turn(o.Ahead, Unit(left > 1.2f ? way_ : Flat(at(s + 1.5f, 0) - at(MathF.Max(0, s - 1), 0))), .07f);
        }
        _more += Math.Clamp(come * 1.5f - _more, -.02f, .02f);
    }
    private void Waiters(Canvas canvas, List<Instance>[] some, List<Instance> lamps)
    {
        if (_waiters == null) return; for (int i = 0; i < Joins; i++)
        {
            var o = _waiters[i]; var feet = canvas.Between(o.Before, o.Feet); if (!canvas.Sees(feet + new Vector3(0, 1.5f, 0), 3, 60)) continue; float bow = Easing.Smooth(float.Lerp(o.BowBefore, o.Bow, canvas.Blend)), lit = float.Lerp(o.LitBefore, o.Lit, canvas.Blend), size = i % 4 == 1 ? 1.9f : .85f + .3f * Dice(i, 14), step = Far(o.Feet, o.Before) > .004f ? MathF.Sin(canvas.Time * 5.2f + i) : .3f * MathF.Sin(canvas.Time * .8f + i);
            var place = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(.62f * bow) * Matrix4x4.CreateRotationZ(.05f * step) * Matrix4x4.CreateRotationY(MathF.Atan2(o.Ahead.X, o.Ahead.Z)) * Matrix4x4.CreateTranslation(feet); some[(i * 5 + 2) % Throng.Kinds].Add(new(place, Vector4.One)); if (lit < .05f) continue; var fire = Vector3.Transform(new Vector3(.33f, 3.08f, .62f), place);
            lamps.Add(new(place * Matrix4x4.CreateTranslation(-fire) * Matrix4x4.CreateScale(lit) * Matrix4x4.CreateTranslation(fire), Vector4.One)); // On the road they walk close together, and so each of them gives less.
            float walks = Math.Clamp(Far(o.Feet, o.Home) / 3, 0, 1); if (walks < 1 || i % 3 == 0) canvas.Lights.Add(LocalLight.Point(fire - new Vector3(0, .9f, 0), new Vector3(1, .43f, .13f) * ((30 - 17 * walks) * lit * Skies.Candle.Flicker(canvas.Time + i * 2.7f)), 8) with { Scatter = .15f - .10f * walks });
        }
    }

    private readonly One[] _all = [.. Enumerable.Range(0, Many).Select(_ => new One())]; private float _pace, _was; private int _seen, _waited; private bool _rose;
    /// <summary>Below the bend all their feet stop at once, until one has looked round. Nobody waits for longer than eight seconds.</summary>
    internal bool Waits { get; private set; } internal Vector3 Middle { get; private set; }

    /// <param name="at">A place on the way that one has gone.</param> <param name="gone">How far those one knows are.</param> <param name="since">How far one has walked with the light.</param>
    internal void Tick(ProjectGame w, Func<float, float, Vector3> at, float walked, float gone, float since, bool dark, bool stands, float dawn)
    {
        // They come out of the gate and catch up, and where the road turns the whole row is on the slope.
        float late = MathF.Max(0, walked - since + 12 - .75f * since), first = gone - 13 - late - _more; Waiting(w, at, walked, gone, dark, dawn); _pace += (Math.Clamp(first - _was, 0, .1f) * 60 - _pace) * .1f; _was = first; float lit = dark ? 0 : 1, up = stands ? 1 : 0; int there = 0; Vector3 middle = default;
        for (int i = 0; i < Many; i++)
        {
            var o = _all[i]; (o.Before, o.LitBefore, o.UpBefore) = (o.Feet, o.Lit, o.Up); float s = first - i * Apart - 1.1f * Dice(i, 1); bool goes = dawn > .1f + .75f * (1 - i / (float)Many); bool before = o.There; o.There = s > 1; if (!o.There) continue;
            // Each of them does what the one before it does, a moment later. So it runs up the slope like a wave.
            o.Lit += Math.Clamp((goes ? 0 : lit) - o.Lit, -.10f, .10f); o.Up += Math.Clamp(up - o.Up, -.05f, .05f); lit = o.LitBefore; up = o.UpBefore; o.Feet = at(s, (i % 2 == 0 ? 1 : -1) * (.45f + .6f * Dice(i, 2))); if (!before || Far(o.Feet, o.Before) > 1.5f) o.Before = o.Feet; var way = Flat(at(s + 1.2f, 0) - at(MathF.Max(0, s - 1), 0)); if (Length(way) > .1f) o.Ahead = Unit(way); if (o.Lit > .5f) { there++; middle += o.Feet; }
        }
        Sounds(w, there, there > 0 ? Scale(middle, 1f / there) : default, walked, stands);
    }

    /// <summary>One hears that they are many: feet on the slope, paper, and at the bend a drum from up there.</summary>
    private void Sounds(ProjectGame w, int there, Vector3 middle, float walked, bool stands)
    {
        if (there < 6) return; var h = w.Hunter; var near = _all.Where(o => o.There && o.Lit > .5f).MinBy(o => Far(o.Feet, h.Feet))!.Feet; if (_pace > .4f && w.Tick % 21 == 0) { int i = (int)(w.Tick / 21 * 7 % Many); var o = _all[i]; if (o.There) w.Cue(i % 4 == 0 ? "geta" : "sandal", o.Feet, 1); }
        // Behind the bend they have to be heard from the side where the slope is, until one has looked.
        Middle = middle; if (walked < Front.Bend + Turned) return; Waits = _seen < 90 && _waited++ < 480; var to = middle + new Vector3(0, 1.5f, 0) - h.Eyes; if (_seen < 90) { _seen = Dot(Unit(to), h.Sight) > .72f ? _seen + 1 : _seen; if (_waited % 96 == 70 && walked < Front.Bend + 90) { w.Cue("temple-drum", Mix(near, middle, .5f) + new Vector3(0, 1.5f, 0), 1); w.Cue("bell", near + new Vector3(0, 1.4f, 0), .5f); } return; }
        if (!_rose && stands) { _rose = true; w.Cue("paper", near, 1); w.Cue("paper", middle, 1); w.Cue("breath", middle, 1); }
    }

    /// <summary>Now and then there is one among them that is twice as tall as the others.</summary>
    private static float Size(int i) => i % 9 == 4 ? 1.75f + .5f * Dice(i, 4) : .95f + .28f * Dice(i, 3);

    internal void Draw(Canvas canvas)
    {
        // Blue mist lies behind the road on the slope, so that they stand before it as outlines.
        if (_all[0].There && Middle != default) { var (a, b, c) = Corners.Value; var way = Unit(b - a); var off = Right(way); if (Dot(off, c - b) > 0) off = Scale(off, -1); for (int i = 0; i < 4; i++) { var mist = Ground.On(Mix(a, b, .12f + .24f * i) + Scale(off, 15)) - new Vector3(0, 4, 0); if (_all[^1].There || Far(_all[0].Feet, a) > Far(mist, a)) canvas.Lights.Add(LocalLight.Point(mist, new Vector3(.16f, .34f, 1) * 900, 34) with { Scatter = 1 }); } }
        var (dark, edge) = (new List<Instance>[Throng.Kinds], new List<Instance>[Throng.Kinds]); for (int k = 0; k < dark.Length; k++) (dark[k], edge[k]) = ([], []); var lamps = new List<Instance>(); int lights = 0; float time = canvas.Time;
        for (int i = 0; i < Many; i++)
        {
            var o = _all[i]; if (!o.There) continue; float lit = float.Lerp(o.LitBefore, o.Lit, canvas.Blend); var feet = canvas.Between(o.Before, o.Feet); if (!canvas.Sees(feet + new Vector3(0, 1.5f, 0), 3, 240)) continue; float far = Vector3.Distance(canvas.Eye, feet), up = Easing.Smooth(float.Lerp(o.UpBefore, o.Up, canvas.Blend)), step = MathF.Min(1, _pace) * MathF.Sin(time * 5.2f + i * 1.9f); int kind = i * 5 % Throng.Kinds; float size = Size(i);
            var place = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(.05f * step) * Matrix4x4.CreateRotationY(MathF.Atan2(o.Ahead.X, o.Ahead.Z)) * Matrix4x4.CreateTranslation(feet + new Vector3(0, .06f * MathF.Abs(step), 0)); if (far < 170) (far > 32 ? edge : dark)[kind].Add(new(far > 32 ? Matrix4x4.CreateScale(1 + MathF.Min(.35f, (far - 32) / 200)) * place : place, Vector4.One)); if (lit < .05f) continue;
            // Far away the paper is a little larger, so that the last one is still a point of light.
            var fire = Vector3.Transform(new Vector3(.33f, 3.08f, .62f), place); float grow = MathF.Max(1.15f, far / 48) * lit; lamps.Add(new(place * Matrix4x4.CreateTranslation(-fire) * Matrix4x4.CreateScale(grow) * Matrix4x4.CreateTranslation(fire + new Vector3(0, .8f * up, 0)), Vector4.One));
            if (i % 3 == 0 && far < 140 && lights++ < 16) canvas.Lights.Add(LocalLight.Point(fire - new Vector3(0, .9f, 0), new Vector3(1, .43f, .13f) * (70 * lit * Skies.Candle.Flicker(time + i * 2.3f)), 12) with { Scatter = .12f });
        }
        Waiters(canvas, dark, lamps); for (int k = 0; k < dark.Length; k++) if (dark[k].Count > 0) { Throng.Lit[k].Many(canvas, [.. dark[k]], "tail"); } for (int k = 0; k < edge.Length; k++) if (edge[k].Count > 0) Throng.Dark[k].Many(canvas, [.. edge[k]], "tail-edge"); if (lamps.Count > 0) Throng.Light.Many(canvas, [.. lamps], "tail");
    }
}

/// <summary>On the road down from the hut there are always some of them far ahead in the fog, with their lanterns. So there is never only fog, and one sees which way it goes.</summary>
internal static class Beacons
{
    private const int Many = 4;
    internal static void Tick(ProjectGame w, Parade.Now n)
    {
        float least = MathF.Max(Parade.Find(w.Hunter.Feet).S + 30, n.S + 16); if (n.Fore == 0 || least - n.Fore > 45) n.Fore = least + 8; n.ForeBefore = n.Fore; n.Fore += (Parade.Pace + Math.Clamp((least + 6 - n.Fore) * .15f, -Parade.Pace, 2.4f)) / 60;
    }
    internal static void Draw(ProjectGame w, Parade.Now n, Canvas canvas)
    {
        if (n.Fore == 0) return; float s = float.Lerp(n.ForeBefore, n.Fore, canvas.Blend), time = canvas.Time; var some = new List<Instance>(); var lamps = new List<Instance>();
        for (int i = 0; i < Many; i++)
        {
            float at = s + i * 5.5f + 2 * Maker.Dice(i, 6320); var feet = Parade.On(at, (i % 2 == 0 ? 1 : -1) * (.5f + .7f * Maker.Dice(i, 6321))); if (!canvas.Sees(feet + new Vector3(0, 1.5f, 0), 3, 130)) continue; var ahead = Parade.Along(at).Ahead; float step = MathF.Sin(time * 4.4f + i * 1.9f);
            var place = Matrix4x4.CreateScale(1.05f) * Matrix4x4.CreateRotationZ(.045f * step) * Matrix4x4.CreateRotationY(MathF.Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(feet + new Vector3(0, .05f * MathF.Abs(step), 0)); some.Add(new(place, Vector4.One)); lamps.Add(new(place, Vector4.One)); var fire = Vector3.Transform(new Vector3(.33f, 3.08f, .62f), place);
            canvas.Lights.Add(LocalLight.Point(fire - new Vector3(0, .6f, 0), new Vector3(1, .43f, .13f) * (30 * Skies.Candle.Flicker(time + i * 2.3f)), 10) with { Scatter = .30f });
        }
        if (some.Count > 0) { Throng.Lit[5].Many(canvas, [.. some], "fore"); Throng.Light.Many(canvas, [.. lamps], "fore"); }
    }
}

/// <summary>
/// Beside the road down from the hut, between the trees, stand some who only watch. In the row of the wet ones there are few, and before the gate many. Whoever is near is a dark outline, whoever is far is only a paler spot in the fog: so the fog has a depth.
/// They are a picture and nothing else, like those round the gate (<see cref="Throng"/>).
/// </summary>
internal static class Bystanders
{
    private const float Every = 1.7f, Near = 7, Far_ = 46;
    internal static void Draw(Parade.Now n, Canvas canvas)
    {
        if (n.Row is < 1 or > 3) return; float you = Parade.Find(canvas.Eye).S, much = n.Row switch { 1 => .66f, 2 => .74f, _ => .85f }, time = canvas.Time; var all = new List<Instance>[Throng.Kinds]; for (int k = 0; k < all.Length; k++) all[k] = []; int lights = 0;
        for (int i = Math.Max(0, (int)((you + Near) / Every)); i * Every < you + Far_; i++)
        {
            // They stay where they are. Whoever comes close finds them a little further back between the trees.
            if (Dice(i, 0) > much) continue; float s = i * Every, ahead = s - you, side = (Dice(i, 1) < .5f ? -1 : 1) * (3.2f + 4.2f * Dice(i, 2) * Dice(i, 3)); var at = Parade.On(s, side); if (Ground.Slope(at.X, at.Z) > 1.1f || !canvas.Sees(at + new Vector3(0, 1.4f, 0), 3, 60)) continue;
            float shows = Math.Clamp((ahead - Near) / 3, 0, 1); if (shows <= 0) continue; int kind = i * 5 % Throng.Kinds; float size = (Dice(i, 4) < .18f ? 1.9f : 1) * (.95f + .4f * Dice(i, 5)); var to = canvas.Eye - at;
            // They sink into the ground as one comes near, slowly and without a sound.
            var place = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(.03f * MathF.Sin(time * .8f + i)) * Matrix4x4.CreateRotationY(MathF.Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(at - new Vector3(0, 2.7f * size * (1 - Easing.Smooth(shows)), 0)); all[kind].Add(new(place, Vector4.One));
            if (Dice(i, 6) > .42f || lights >= 7) continue; lights++; var hand = Vector3.Transform(new Vector3(.26f, .82f, .42f), place); canvas.Glow(Matrix4x4.CreateScale(.075f, .12f, .075f) * Matrix4x4.CreateTranslation(hand)); canvas.Lights.Add(LocalLight.Point(hand, new Vector3(1, .45f, .14f) * (7 * shows * Skies.Candle.Flicker(time + i * 1.7f)), 6.5f) with { Scatter = .5f });
        }
        for (int k = 0; k < all.Length; k++) if (all[k].Count > 0) Throng.Dark[k].Many(canvas, [.. all[k]], "bystanders");
    }
    private static float Dice(int i, uint k) => Maker.Dice(i, 6340 + k);
}
