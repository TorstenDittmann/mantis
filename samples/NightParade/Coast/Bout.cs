using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The night in the boat, for the contract <see cref="Lend"/>. The six come with the ladles that a child has hung up for them, and empty their boat into yours. They go to the side where the lantern hangs.
/// Whoever thrusts a hand from the rail has peace for a moment. Whoever pulls a ladle out of a hand has one less against him, for good. When five are gone it begins to rain, and nobody hears them any more.
/// Then Nami has rowed after you, and if your lantern hangs on her side, they find her boat. <see cref="Knocks"/> asks this one for everything that is different in this night.
/// </summary>
internal sealed class Bout
{
    public const int First = 5, Second = 4, Shifts = 4 * 60; private const int Patience = 90 * 60, Thrown = 5 * 60, Breath = 7 * 60, Grows = 14 * 60, Later = 400;
    /// <summary>One pair of hands: on which side of the boat, whether they have a ladle, and when they are back.</summary>
    internal struct Arm { public int Side, Back, Turns; public bool Ladle, Hers, Told; }
    public readonly Arm[] Arms = new Arm[Knocks.Most];
    /// <summary>On which side the lantern hangs, 1 or -1, and how many ladles lie in your boat now.</summary>
    public int Peg { get; private set; } = 1; public int Taken { get; private set; } public bool Rains { get; private set; } public bool Over { get; private set; }
    /// <summary>How full Nami's boat is, from 0 to 1, and where it is: the angle round yours, from the right side over the bow to the left.</summary>
    public float Hers { get; private set; } public float Round, RoundWas; public int Comes { get; private set; } = -1;
    private readonly bool _splits; private bool _open; private readonly float _mercy; internal int Watch { get; private set; } private int _ticks, _moved = -9999, _goal = -1, _rows, _since, _first; public int Since => _ticks; internal int Moved => _ticks - _moved;
    /// <param name="splits">Whoever has written the wrong name does not know what the lantern does to them, and they come from both sides until the first ladle is gone.</param>
    /// <param name="tries">How often the boat has gone down. Each time they pour a little less.</param>
    public Bout(bool splits, int tries) { (_splits, _mercy) = (splits, MathF.Max(.42f, 1 - .13f * tries)); for (int i = 0; i < Arms.Length; i++) Arms[i] = new() { Side = splits && i % 2 == 1 ? -1 : 1 }; Wave(60); }
    /// <summary>After each ladle they sink, and for a breath nothing knocks. Then come the bare hands, one after another, and last the one that has a ladle. If nobody takes it from him, others bring theirs too.</summary>
    private void Wave(int quiet)
    {
        _since = _ticks + quiet; _first = (Taken * 2 + 1 + (Rains ? 1 : 0)) % Knocks.Most;
        for (int k = 0; k < Arms.Length; k++) { int i = (_first + 1 + k) % Arms.Length; ref var a = ref Arms[i]; if (_open && i == Arms.Length - 1) continue; (a.Ladle, a.Told, a.Back) = (k == Arms.Length - 1, false, Knocks.Even(i, _ticks + quiet + (k == Arms.Length - 1 ? Later : 70 * k))); }
    }
    /// <summary>How many of them have a ladle now, and who is next.</summary>
    private int Many => Math.Clamp((Rains ? 2 : 1) + Math.Max(0, _ticks - _since - Later) / Grows, 1, Math.Min(3, Math.Max(1, Left)));
    /// <summary>One of them has a ladle without a bottom. He bails all night and pours out nothing.</summary>
    internal void Opens() { _open = true; Arms[^1].Back = int.MaxValue / 2; }

    /// <summary>Where along the boat each of them holds on. All of them can be on one side.</summary>
    private static float Along(int i) => i switch { 0 => -.35f, 1 => .60f, 2 => 1.15f, 3 => -.95f, _ => -1.60f };
    internal (float Side, float Z) Seat(int i) => Arms[i].Hers ? (Round < MathF.PI / 2 ? -1 : 1, Along(i)) : (Arms[i].Side, Along(i));
    internal bool Works(int i, int since) => !Over && since >= Arms[i].Back; internal bool There(int i) => !Over && _ticks >= Arms[i].Back - 90;
    /// <summary>A lantern that swings from side to side does not fool them for long: the sooner it moves again, the sooner they are there.</summary>
    private float _fooled = 1;
    /// <summary>Whoever only bails cannot hold out for ever. A minute and a half after the last ladle they begin to pour more, and more with every minute, so this night always ends.</summary>
    private float Hurry => 1 + MathF.Max(0, _ticks - _since - Patience) / 3000f;
    internal int Left => (Rains ? First + Second : First) - Taken;

    public void Tick(ProjectGame w, Skiff boat)
    {
        if (Over) return; _ticks++; RoundWas = Round;
        if (_ticks == _since + Patience) w.Tell("They pour faster than one can bail. [guard] Pull the ladles out of their hands.", 300);
        // Whoever bails is somebody who bails. They look at him, and forget half of what they came for.
        if (boat.Bailing > 0) Watch = 90; else if (Watch > 0) Watch--;
        if (_ticks > _since + Later) for (int k = 1; k < Many; k++) { ref var more = ref Arms[(_first + 2 * k) % Arms.Length]; if (!more.Ladle && _ticks < more.Back) more.Ladle = true; else if (!more.Ladle && !(_open && k * 2 + _first == Arms.Length - 1)) { more.Ladle = true; more.Told = false; more.Back = Knocks.Even((_first + 2 * k) % Arms.Length, _ticks + 100); } }
        int side = Round < MathF.PI / 2 ? 1 : -1; bool near = Comes > 420, sees = near && Peg == side;
        for (int i = 0; i < Arms.Length; i++)
        {
            ref var a = ref Arms[i]; int at = Knocks.Turn(i, _ticks); if (_open && i == Arms.Length - 1) { continue; }
            // They sink, and come up again where the light is.
            bool wrong = a.Hers != sees || !sees && !(_splits && Taken == 0) && a.Side != Peg; if (wrong && _ticks >= a.Back) { a.Back = Knocks.Even(i, _ticks + (int)(Shifts * _fooled)); a.Turns = _ticks + (int)(100 * _fooled); } if (wrong && _ticks < a.Back && _ticks >= a.Turns) { a.Side = Peg; a.Hers = sees; a.Told = false; if (a.Back - _ticks < 100) a.Back = Knocks.Even(i, _ticks + 100); }
            if (_ticks < a.Back) continue; var where = Hull(i, boat);
            // Before the rain one hears each of them come: once on the wood, on the side where the hand will be.
            if (!a.Told) { a.Told = true; if (!Rains && !a.Hers) { w.Cue("hull-knock", where(new(a.Side * .8f, .3f, Along(i))), .8f); boat.Pushed(new(-a.Side * .020f, .008f, 0), new(a.Side * .8f, .3f, Along(i))); } }
            float s = Seat(i).Side, loud = Rains ? .35f : 1; if (at == 6) w.Cue("ladle-dips", where(new(s * 1.2f, .1f, Along(i))), (a.Ladle ? 1 : .5f) * loud);
            if (at != 52) continue; w.Cue(a.Ladle ? "ladle-pours" : "hands-pour", where(new(s * .4f, .3f, Along(i))), loud); float much = (a.Ladle ? .071f : .024f) * _mercy * (Watch > 0 ? .5f : 1) * Hurry; if (a.Hers) Hers += much * .47f; else boat.Pour(much);
        }
        // Whoever fights for a while without a ladle in his hands gets no new one. Nobody carves at night.
        if (Rains) Child(w, boat, sees);
    }

    /// <summary>Nami looks for her father and rows round you, from one side to the other.</summary>
    private void Child(ProjectGame w, Skiff boat, bool sees)
    {
        Comes++; if (Comes == 1) { Round = RoundWas = Peg > 0 ? MathF.PI : 0; _goal = Peg > 0 ? -1 : 1; _rows = 0; } if (Comes == 200) w.Speak("“Father?” calls Nami. She has rowed after you.", 280); if (Comes < 420) { if (Comes % 100 == 30) w.Cue("oars", Hull(boat, 1)(new(0, .3f, 0)), 1); return; }
        if (++_rows > 26 * 60) { _rows = 0; _goal = -_goal; } float to = _goal > 0 ? 0 : MathF.PI; Round += Math.Clamp(to - Round, -1 / 420f * MathF.PI, 1 / 420f * MathF.PI); if (MathF.Abs(to - Round) > .02f && _rows % 100 == 40) w.Cue("oars", Hull(boat, 1)(new(0, .3f, 0)), 1);
        Hers = MathF.Max(0, Hers - (sees ? 0 : .00055f)); if (sees && Hers > .30f && w.VoiceTicks == 0) w.Speak("“They are at my boat!” calls Nami.", 200); if (Hers >= 1) Lend.Fails(w, "“Nami!” shouts somebody on the pier, and it is not quiet there any more.");
    }

    /// <summary>What the hook has done. True if it met one of them.</summary>
    internal bool Met(ProjectGame w, Skiff boat, int i, bool pulls)
    {
        ref var a = ref Arms[i]; if (pulls && !a.Ladle) return false; a.Told = false; w.Cue(pulls ? "ladle-wrested" : "hand-slips", boat.To(new(a.Side * 1.2f, .1f, Along(i))), 1);
        if (!pulls) { a.Back = Knocks.Even(i, _ticks + Thrown); return true; }
        // What is in a ladle comes with it, over your feet.
        Taken++; boat.Pour(.012f); if (Rains && Left <= 0) { End(w); return true; }
        if (!Rains && Taken >= First) { Rains = true; Comes = 0; Lend.Rain(w, true); Wave(420); w.Tell("It begins to rain. You do not hear them any more.", 280); return true; }
        if (Taken == 1) w.Once("One ladle less. They have only what she gave them.", 230); Wave(Breath); return true;
    }
    /// <summary>The lantern hangs over the rail as long as this night lasts, also while somebody asks and while one bails with them.</summary>
    internal void Hangs(ProjectGame w, Skiff boat) { var at = boat.To(Skiff.Pegs(Peg)); w.Hunter.Lamp.Hang(at); w.Hunter.Lamp.Carry(at); w.Hunter.Lamp.Lit = true; }
    private void End(ProjectGame w) { Over = true; Peg = 1; Lend.Kneels(w); }
    /// <summary>For the studio: the rain has begun, or all of it is over.</summary>
    internal void Shown(ProjectGame w, string how) { if (how == "") return; Taken = First; Rains = true; Comes = 700; (Round, RoundWas, _goal) = (MathF.PI, MathF.PI, -1); Wave(0); Lend.Rain(w, true); if (how == "asks") { Taken = First + Second; End(w); } }

    internal IEnumerable<Handle> Handles(Skiff boat)
    {
        if (!Over && _ticks - _moved > 30) yield return new("ladle.peg", boat.To(Skiff.Pegs(-Peg) - new Vector3(0, .25f, 0)), "Hang the lantern on this side", g => { Peg = -Peg; _fooled = Math.Clamp((_ticks - _moved) / 600f, .1f, 1); _moved = _ticks; g.Cue("wood", boat.To(Skiff.Pegs(Peg)), .6f); }) { Reach = 3.4f, Fights = true };
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>The middle of Nami's boat, in the numbers of yours.</summary>
    internal Matrix4x4 Child(float blend, float time)
    {
        float a = float.Lerp(RoundWas, Round, blend), far = Easing.Smooth(Math.Clamp((Comes + blend) / 420f, 0, 1)); var (s, c) = MathF.SinCos(a); var at = new Vector3(c * 3.1f, -.06f - .22f * Hers + .02f * MathF.Sin(time * 1.1f), .3f + s * 6.2f) + new Vector3(0, 0, -16 * (1 - far));
        return Matrix4x4.CreateRotationZ(.03f * MathF.Sin(time * .9f)) * Matrix4x4.CreateRotationY(-.16f * c + (a is > .1f and < 3.0f ? -MathF.PI / 2 * s * _goalSign : 0)) * Matrix4x4.CreateTranslation(at);
    }
    private float _goalSign => _goal < 0 ? 1 : -1;
    private Func<Vector3, Vector3> Hull(int i, Skiff boat) => Hull(boat, Arms[i].Hers ? 1 : 0);
    private Func<Vector3, Vector3> Hull(Skiff boat, int hers) => hers == 0 ? boat.To : p => boat.To(Vector3.Transform(p, Child(0, 0)));
    /// <summary>The boat to which one of them holds on, in the numbers of yours.</summary>
    internal Matrix4x4 Boat(int i, float blend, float time) => Arms[i].Hers ? Child(blend, time) : Matrix4x4.Identity;

    public void Draw(Canvas canvas, ProjectGame w, in Matrix4x4 boat)
    {
        foreach (int s in (int[])[-1, 1]) Cane.Draw(canvas, Matrix4x4.CreateScale(s, 1, 1) * boat, copy: s + 1, moves: true);
        for (int k = 0; k < Taken; k++) Pier.Whole.Draw(canvas, Matrix4x4.CreateRotationZ(MathF.PI / 2 + .1f * k) * Matrix4x4.CreateRotationY(.9f * k) * Matrix4x4.CreateTranslation(-.18f + .11f * (k % 4), .33f + .02f * k, 1.0f + .10f * (k % 3)) * boat, copy: 40 + k, moves: true);
        // The lantern hangs low here, and the water throws its light back up at the hands.
        canvas.Lights.Add(LocalLight.Point(Vector3.Transform(Skiff.Pegs(Peg) - new Vector3(0, .75f, 0), boat), new Vector3(1, .60f, .28f) * .13f, 3.2f, false) with { Falloff = 1.3f });
        // In a night without a moon the sea has a light of its own: it burns blue where something moves in it. And a little of the stars lies on the boats.
        canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(-3.5f, 7.0f, -4.5f), boat), new Vector3(.36f, .54f, 1) * 1.7f, 24, false) with { Falloff = 1.1f, Scatter = 0, Specular = .25f });
        if (!Over) for (int i = 0; i < Arms.Length; i++) { if (!There(i)) continue; var (side, z) = Seat(i); float moves = .75f + .25f * MathF.Sin(canvas.Time * 2.3f + i * 2.1f); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(side * 1.25f, -.28f, z), Boat(i, canvas.Blend, canvas.Time) * boat), new Vector3(.08f, .62f, 1) * .55f * moves, 2.8f, false) with { Scatter = 0, Falloff = 1.2f }); }
        if (Comes < 0 || Over) return; var hers = Child(canvas.Blend, canvas.Time) * boat; Skiff.Shell.Draw(canvas, hers, moves: true, copy: 1); if (Hers > .02f) Lend.Water(canvas, hers, .05f + .50f * Hers);
        var ahead = Unit(Vector3.TransformNormal(new(0, 0, -1), hers)); People.Draw(canvas, new("nami/boat", Vector3.Transform(new(0, .36f, -.55f), hers), ahead, Look: Vector3.Transform(new(0, .7f, -6), hers), Sits: true)); var lamp = Vector3.Transform(new(.30f, .95f, 1.0f), hers);
        Shed.Paper.Draw(canvas, Matrix4x4.CreateScale(.8f) * Matrix4x4.CreateTranslation(lamp), RenderPass.Color, light: Homestead.Glow(canvas)); canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .56f, .24f) * .16f, 5, false) with { Scatter = .2f, Falloff = 1.4f });
    }
    /// <summary>A bent cane at each side, and from both one can hang a lantern over the water.</summary>
    internal static readonly House Cane = new("coast-peg", (m, fine, _) =>
    {
        var p = Skiff.Pegs(1); m.Tube(Looks.Smoked, [new(p.X - .20f, .52f, p.Z), new(p.X - .17f, .95f, p.Z), new(p.X - .13f, p.Y + .02f, p.Z), new(p.X - .05f, p.Y + .055f, p.Z), new(p.X + .01f, p.Y, p.Z)], t => .017f - .007f * t, null, 9, null, 0, true); fine.Lash(Looks.Rope, new(p.X - .195f, .60f, p.Z), Vector3.UnitY, .020f, .005f, 5);
    }, .8f);
}
