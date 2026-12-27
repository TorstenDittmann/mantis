using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The children's castle: a hollow maple with a fence of sticks, a gate that is as high as Kichi, and a gap at the back that is the kitchen. The maple asks for the word. It is drawn in chalk on three boards on the way there, and whoever says
/// another one is shot at with acorns until the sleeve is full. One can ward them off with the blade, wait it out, or come in through the kitchen, which the court will remember. Inside a straw doll stands trial for you, and you beside it.
/// Points are metres to the right (X) of somebody who comes out of the castle, and out of it (Z), from its middle.
/// Facts: "fort.in" is how one came in, word or kitchen, "astray.fort" what one said: guilty, not or dog, "fort.charm" that it was taken.
/// </summary>
internal sealed class Fort
{
    private static readonly ConditionalWeakTable<ProjectGame, Fort> Games = [];
    public static Fort Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) { Games.Remove(w); Trails.Remove(w); }
    private static readonly ConditionalWeakTable<ProjectGame, object> Trails = [];

    // ---------------------------------------------------------------- where everything is

    /// <summary>How far out the fence stands, half the width of the gate and of the gap, and where the gap is, in radians from the gate.</summary>
    public const float Ring = 3.7f, Half = .56f, Gap = 2.62f, Level = 10.0f, Lintel = 1.22f;
    public static Vector3 Middle => Ground.On(Astray.Fort.To);
    private static Vector3? _front; public static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Fort, Astray.Fort.Length - Ring - 3) - Astray.Fort.To));
    public static Vector3 World(float x, float z, float up = 0) { var m = Astray.Fort.To; var f = Front; return Ground.On(new Vector3(m.X + f.Z * x + f.X * z, 0, m.Z - f.X * x + f.Z * z)) + new Vector3(0, up, 0); }
    private static Vector2 In(Vector3 p) { var m = Astray.Fort.To; var f = Front; float x = p.X - m.X, z = p.Z - m.Z; return new(x * f.Z - z * f.X, x * f.X + z * f.Z); }
    public static readonly Vector2 Trunk = new(0, -1.35f), Tub = new(.30f, .55f), Doll = new(-1.55f, 1.15f), You = new(-.55f, 1.95f), Pot = new(-1.55f, -2.35f), DogAt = new(1.55f, 1.75f), People_ = new(-1.35f, -.15f), Hole = new(.0f, -.10f);

    /// <summary>Children do not build on a slope. Somebody has stamped it flat.</summary>
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Fort.To.X, dz = z - Astray.Fort.To.Z, d = dx * dx + dz * dz; if (d > 81) return land; d = MathF.Sqrt(d); float t = Math.Clamp((9 - d) / 4.6f, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) => Far(p, Astray.Fort.To) < Ring - .2f;
    public static IEnumerable<Pillar> Solids()
    {
        yield return new(World(Trunk.X, Trunk.Y), 1.0f, 5, Pillar.Post); yield return new(World(Tub.X, Tub.Y), .26f, .4f, Pillar.Post); yield return new(World(Doll.X, Doll.Y), .14f, 1.4f, Pillar.Post);
        for (float a = 0; a < MathF.Tau; a += .075f) if (Stands(a, .14f)) { var (s, c) = SinCos(a); yield return new(World(s * Ring, c * Ring), .13f, 1.2f, Pillar.Post); }
    }
    /// <summary>Whether there is fence at this angle.</summary>
    public static bool Stands(float a, float more = 0) => MathF.Abs(MathF.IEEERemainder(a, MathF.Tau)) * Ring > Half + more && MathF.Abs(MathF.IEEERemainder(a - Gap, MathF.Tau)) * Ring > Half + more;

    // ---------------------------------------------------------------- who is there

    private static bool Light(ProjectGame w) => w.Hour is > 7.5f and < 18;
    /// <summary>The dog does not lead to an empty castle.</summary>
    public static bool Open(ProjectGame w) => Light(w) && !Tale.Quiet.Here(w);
    public bool Here { get; private set; }
    /// <summary>He cannot be a maple and stand in the street.</summary>
    public static bool Out(ProjectGame w, string id) => id == "kichi" && Games.TryGetValue(w, out var n) && n.Here;

    internal sealed class Child(string id, Vector2 at)
    {
        public readonly string Id = id; public Vector3 Feet = World(at.X, at.Y), Before = World(at.X, at.Y), Ahead = Front; public Vector2 Goal = at; public Vector3? Look; public bool Sits, Shown; public float Up, UpBefore, High;
        public void Tick(Vector3 face)
        {
            (Before, UpBefore) = (Feet, Up); var way = Flat(World(Goal.X, Goal.Y) - Feet); float far = Length(way); if (far > .05f) { Feet = Ground.On(Feet + Scale(Unit(way), MathF.Min(far, 1.5f / 60))); Ahead = Unit(Mix(Ahead, Unit(way), .16f)); } else Ahead = Unit(Mix(Ahead, Unit(Flat(face - Feet)), .08f));
            float to = far < .35f ? High : 0; Up += Math.Clamp(to - Up, -.03f, .03f);
        }
        public bool There => Far(Feet, World(Goal.X, Goal.Y)) < .12f;
    }
    public readonly Child Kichi = new("kichi", Hole), Mei = new("mei", new(Pot.X + .55f, Pot.Y - .15f)) { Sits = true, Shown = true };

    internal enum Does { Waits, Asks, Shoots, Lets, Court, Over }
    public Does Now { get; private set; }
    /// <summary>What is asked just now: the word at the gate, or the plea.</summary>
    public string Ask { get; private set; } = ""; private string _said = ""; private int _heard, _since, _wrong, _parried, _shot, _bump = -999; private bool _late, _begun, _gives;
    private string _text = "", _who = ""; private long _at; private IEnumerator<Func<bool>>? _does; private Func<bool>? _until; private bool _dog; private Vector3 _paws; private string? _act;
    public string Who => _who; internal static Vector3 Gate_ => World(0, Ring + 1.2f, .8f); internal static Vector3 Inner => World(0, Ring - 1.4f, .8f); internal static Vector3 Straw => World(Doll.X, Doll.Y, 1.1f); public float Falls { get; private set; } public float FallsBefore { get; private set; } private bool _falling;
    public bool Barred(ProjectGame w) => w.Fact("fort.in") == "" && w.Fact("astray.fort") == "";

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Astray.Fort.To); if (far > 240) Trails.Remove(w); else if (far < 200 && Trails.TryAdd(w, w.Facts)) Trail(w); if (far > 70) { if (Games.TryGetValue(w, out var old)) { old.Lets(w); Games.Remove(w); } if (w.Fact("fort.in") != "" && w.Fact("astray.fort") == "") w.Facts.Remove("fort.in"); return; }
        var n = Of(w); if (!n._begun) { n._begun = true; n.Here = Open(w) && w.Fact("astray.fort") == ""; } n.Gate(w); n.Flies(w); if (!n.Here) return; n.Lives(w, far);
    }
    private void Lets(ProjectGame w) { if (_dog) { _dog = false; w.Dog.Treads = null; } }

    /// <summary>Too low for whoever stands, and shut for whoever does not know the word.</summary>
    private void Gate(ProjectGame w)
    {
        var h = w.Hunter; var p = In(h.Feet); if (MathF.Abs(p.X) > Half + .3f || MathF.Abs(p.Y - Ring) > .42f || h.Feet.Y > Level + 1.3f || h.Crouched && !Barred(w)) return; bool out_ = In(h.FeetBefore).Y > Ring; float to = out_ ? .425f : -.425f; h.Feet = World(p.X, Ring + to); if (w.Tick - _bump < 90) return; _bump = (int)w.Tick;
        w.Cue("wood", World(p.X, Ring, 1.1f), .5f); if (Here && !Barred(w) && w.VoiceTicks <= 0) Says(w, "kichi", Now == Does.Lets ? "“Duck!” says the maple." : "“Everybody has to duck there,” says Kichi.");
    }

    private void Says(ProjectGame w, string who, string text) { (_text, _who, _at) = (text, who, w.Tick); w.Speak(text, 90 + text.Length * 4); }
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n._text == text && w.VoiceTicks > 0 ? n._who == "mei" ? n.Mei.Feet + new Vector3(0, n.Mei.Sits ? .6f : .85f, 0) : n.Kichi.Shown ? n.Kichi.Feet + new Vector3(0, 1.15f + n.Kichi.Up, 0) : World(Trunk.X, Trunk.Y + .9f, 1.5f) : null;

    private void Lives(ProjectGame w, float far)
    {
        var h = w.Hunter; _since++; var p = In(h.Feet); bool inside = p.Length() < Ring - .25f; var gate = World(0, Ring); FallsBefore = Falls; if (_falling) Falls = MathF.Min(1, Falls + (.004f + Falls * .06f));
        if (w.Rival != null) { if (Ask != "") Ask = ""; Kichi.Tick(h.Feet); Mei.Tick(h.Feet); return; }
        switch (Now)
        {
            case Does.Waits:
                if (inside && Barred(w)) { Kitchen(w); break; } if (Far(h.Feet, gate) < 3.4f && p.Y > Ring && _since > 40) { Do(Does.Asks); Says(w, "kichi", _wrong == 0 ? "“Halt!” says the maple. “The word!”" : _wrong == 1 ? "“Once more,” says the maple. “The word!”" : "“It is written on the way here,” says the maple. “Even Mei can read it.”"); } break;
            case Does.Asks:
                if (inside) { Ask = ""; Kitchen(w); break; } if (Far(h.Feet, gate) > 4.6f) { Ask = ""; Do(Does.Waits); break; } if (_since > 70) Ask = "word"; if (_said == "") break; string said = _said; (_said, Ask) = ("", "");
                if (said == "right") { w.Facts["fort.in"] = "word"; Do(Does.Lets); w.Cue("bar-knock", gate + new Vector3(0, .7f, 0), .6f); Says(w, "kichi", "“That is it,” says the maple. “Come in. And duck!”"); break; }
                _wrong++; (_parried, _shot) = (0, 0); Do(Does.Shoots); Says(w, "kichi", said == "mother" ? "“That is what they always say!” shouts the maple." : "“Wrong!” shouts the maple. “Fire!”"); break;
            case Does.Shoots:
                if (_since > 45 && _since % 9 == 0 && _shot < 22) Shoot(w); if (_shot < 22 || _since < 45 + 22 * 9 + 90) break; if (_parried >= 6 && !_late) { _late = true; Says(w, "kichi", "“With a sword is not allowed!” calls the maple."); } Do(Does.Waits); _since = _late ? -200 : -60; break;
            case Does.Lets: if (inside) Court(w); break;
            case Does.Court:
                if (far > Ring + 5) { Ask = ""; _does = null; _until = null; Lets(w); Says(w, "kichi", "“The hunter has run away!” calls Kichi."); Kichi.High = 0; Do(Does.Lets); break; } Runs(w); break;
            case Does.Over: Runs(w); break;
        }
        var face = Now is Does.Court or Does.Over ? h.Feet : gate; Kichi.Tick(face); Mei.Tick(Now is Does.Waits or Does.Asks or Does.Shoots && !inside ? World(Pot.X, Pot.Y) : h.Feet); Leads(w);
    }
    private void Do(Does does) { (Now, _since) = (does, 0); }

    private void Kitchen(ProjectGame w) { w.Facts["fort.in"] = "kitchen"; Do(Does.Court); _does = Comes(w).GetEnumerator(); _until = null; }
    private IEnumerable<Func<bool>> Comes(ProjectGame w)
    {
        Says(w, "mei", "“This is the kitchen,” says Mei."); yield return Wait(170); Says(w, "kichi", "“Who is in the kitchen?” calls the maple."); yield return Wait(200); Says(w, "mei", "“Nobody,” calls Mei. “With a dog.”"); yield return Wait(190); foreach (var wait in Trial(w)) yield return wait;
    }
    private void Court(ProjectGame w) { Do(Does.Court); _does = Trial(w).GetEnumerator(); _until = null; }
    private void Runs(ProjectGame w) { if (_does == null || _until?.Invoke() == false) return; if (_does.MoveNext()) _until = _does.Current; else (_does, _until) = (null, null); }
    private static Func<bool> Wait(int ticks) { int t = 0; return () => ++t >= ticks; }

    /// <summary>What he knows of you. Children hear everything.</summary>
    private static string Charge(ProjectGame w) => w.Fact("fort.in") == "kitchen" ? "“The hunter came in through the kitchen,” says Kichi. “With shoes!”" : w.Fact("wake.rice") != "" ? "“The hunter has eaten rice out of the dead bowl,” says Kichi." : w.Fact("loot.spoon") != "" ? "“The hunter had Otama's spoon,” says Kichi. “The whole summer!”" : w.Fact("hunt.ape") == "killed" ? "“The monkeys have no king now,” says Kichi. “They come and eat our persimmons.”" : "“The hunter walks past us every day,” says Kichi, “and never says good morning.”";

    private IEnumerable<Func<bool>> Trial(ProjectGame w)
    {
        var h = w.Hunter; Kichi.Shown = true; (Kichi.Goal, Kichi.High) = (Tub, .36f); (Mei.Goal, Mei.Sits) = (People_, false); w.Cue("patter-earth", Kichi.Feet, .3f); yield return () => Kichi.There; yield return Wait(30);
        Says(w, "kichi", "“That there is you,” says Kichi, and points at the straw. “Stand beside it.”"); yield return Wait(230); yield return () => Far(h.Feet, World(Doll.X, Doll.Y)) < 1.9f; yield return Wait(50);
        Says(w, "kichi", "“The court is open. I am the judge.”"); yield return Wait(200); Says(w, "mei", "“I am the people,” says Mei."); yield return Wait(180); Says(w, "kichi", "“The accuser is ill,” says Kichi. “I am doing that as well.”"); yield return Wait(260);
        // The accuser stands beside the tub, and the judge on it.
        (Kichi.Goal, Kichi.High) = (new(Tub.X + .62f, Tub.Y + .10f), 0); yield return () => Kichi.There; yield return Wait(20); string charge = Charge(w); Says(w, "kichi", charge); yield return Wait(110 + charge.Length * 3); (Kichi.Goal, Kichi.High) = (Tub, .36f); yield return () => Kichi.There; yield return Wait(40);
        Says(w, "kichi", "“That is bad,” says the judge. “What does the straw say to it?”"); yield return Wait(150); _said = ""; Ask = "plea"; yield return () => _said != ""; string said = _said; (_said, Ask) = ("", ""); yield return Wait(35);
        if (said == "guilty")
        {
            Says(w, "kichi", "“Prison,” says Kichi. “Until I have counted to ten. Do not move!”"); yield return Wait(230); string[] counts = ["“One. Two.”", "“Four.”", "“Seven.”", "“Seven,” says Mei.", "“Ten.”"]; var spot = h.Feet; bool ran;
            do { ran = false; foreach (string count in counts) { Says(w, count.Contains("Mei") ? "mei" : "kichi", count); int t = 0; yield return () => ++t > 130 || Far(h.Feet, spot) > .35f; if (Far(h.Feet, spot) <= .35f) continue; ran = true; break; } if (ran) { Says(w, "kichi", "“It moves!” shouts Kichi. “From the beginning!”"); yield return Wait(200); spot = h.Feet; } } while (ran);
            yield return Wait(60);
        }
        else if (said == "not")
        {
            Says(w, "kichi", "“They all say that,” says Kichi. “The witness!”"); yield return Wait(230); Says(w, "mei", "“I saw everything,” says Mei. “I was not there.”"); yield return Wait(300); Says(w, "kichi", "The judge thinks about it."); yield return Wait(230); Says(w, "kichi", "“Then it was the straw.”"); yield return Wait(110); Mei.Goal = new(Doll.X + .10f, Doll.Y - .55f); yield return () => Mei.There; w.Cue("straw", World(Doll.X, Doll.Y, .6f), .9f); _falling = true; yield return Wait(60); w.Cue("thud", World(Doll.X, Doll.Y), .4f); w.Cue("child-laughs", Mei.Feet, .7f); yield return Wait(80);
        }
        else if (!_dog) { Says(w, "kichi", "“He is not here,” says Kichi. “Then it was him.”"); yield return Wait(240); }
        else
        {
            _act = "come"; Says(w, "kichi", "“Was it you?” asks Kichi."); yield return Wait(200); _act = "lie"; w.Cue("whine", w.Dog.Feet, .6f); yield return Wait(190); Says(w, "kichi", "“He does not say no,” says Kichi."); yield return Wait(190); Says(w, "mei", "“Then he has to be petted,” says Mei. “For a year.”"); yield return Wait(120);
            Mei.Goal = new(DogAt.X - .52f, DogAt.Y - .20f); yield return () => Mei.There; _act = "stroked"; Mei.Sits = true; w.Cue("child-laughs", Mei.Feet, .6f); (Kichi.Goal, Kichi.High) = (new(DogAt.X + .30f, DogAt.Y - .62f), 0); yield return () => Kichi.There; Kichi.Sits = true; yield return Wait(330); _act = "sit"; Mei.Sits = Kichi.Sits = false; yield return Wait(40);
        }
        w.Facts["astray.fort"] = said; Do(Does.Over); (Kichi.Goal, Kichi.High) = (Tub, .36f); Says(w, "kichi", "“The court is closed,” says Kichi. “The judge is hungry.”"); yield return Wait(200); Mei.Goal = new(You.X + .15f, You.Y - .75f); yield return () => Mei.There; _gives = true; Says(w, "mei", "Mei holds something out to you."); yield return () => w.Fact("fort.charm") != ""; yield return Wait(330);
        Says(w, "kichi", "“It helps,” says Kichi. “No whale has ever come here.”"); yield return Wait(260); Lets(w); (Mei.Goal, Mei.Sits) = (new(Pot.X + .55f, Pot.Y - .15f), true); (Kichi.Goal, Kichi.High) = (new(Pot.X - .10f, Pot.Y - .62f), 0); yield return () => Kichi.There; Kichi.Sits = true;
    }

    /// <summary>He sits where he can see all of it.</summary>
    private void Leads(ProjectGame w)
    {
        var d = w.Dog; if (Now is not (Does.Court or Does.Over) || _does == null) return; if (!_dog) { if (d.Mood != Dogs.Heel || Far(d.Feet, World(0, 0)) > 14) return; (_dog, _paws, _act) = (true, d.Feet, null); } if (d.Mood != Dogs.Heel) { Lets(w); return; }
        // Through the gate as everybody, and only then to his place.
        var p = In(_paws); var to = p.Length() > Ring - .3f ? MathF.Abs(p.X) > .3f || p.Y < Ring ? World(0, Ring + .8f) : World(0, Ring - .9f) : World(DogAt.X, DogAt.Y); if (p.Length() is > Ring - .3f and < Ring + .9f && MathF.Abs(p.X) < .5f && p.Y > 0) to = World(0, Ring - .9f); var way = Flat(to - _paws); float far = Length(way); bool there = far < .06f; if (!there) _paws = Ground.On(_paws + Scale(Unit(way), MathF.Min(far, 2.2f / 60)));
        d.Treads = (_paws, Kichi.Feet + new Vector3(0, 1, 0), there ? _act ?? (_since % 600 > 480 ? "tilts" : "sit") : null, q => Ground.Height(q.X, q.Z));
    }

    // ---------------------------------------------------------------- acorns

    internal struct Acorn { public Vector3 At, Was, By; public int Lies; public float Turn; }
    public readonly List<Acorn> Acorns = [];
    /// <summary>One after the other out of the knothole. Half of them are meant well.</summary>
    private void Shoot(ProjectGame w)
    {
        var h = w.Hunter; int k = _shot++; var from = World(Trunk.X + .12f, Trunk.Y + 1.0f, 2.1f); var to = h.Feet + new Vector3(0, .7f + .7f * Dice(k, 1), 0) + Scale(Right(h.Ahead), 1.3f * (Dice(k + _wrong * 30, 2) - .5f)) + Scale(h.Ahead, .5f * (Dice(k, 3) - .5f)); const float air = 34; var d = to - from; Acorns.Add(new() { At = from, Was = from, By = new(d.X / air, d.Y / air + .5f * Falling * air, d.Z / air), Turn = Dice(k, 4) * 6 }); if (Acorns.Count > 70) Acorns.RemoveAt(0); w.Cue("twig", from, .25f);
    }
    private const float Falling = 9.8f / 3600;
    private void Flies(ProjectGame w)
    {
        var h = w.Hunter; for (int i = 0; i < Acorns.Count; i++)
        {
            var a = Acorns[i]; if (a.Lies > 2) continue; a.Was = a.At; if (a.Lies > 0) { a.Lies++; Acorns[i] = a; continue; } a.At += a.By; a.By.Y -= Falling; float floor = Ground.Height(a.At.X, a.At.Z) + .012f;
            if (Far(a.At, h.Feet) < .34f && a.At.Y < h.Feet.Y + h.Eye + .1f && a.At.Y > h.Feet.Y + .2f && Dot(Flat(a.By), h.Feet - World(0, 0)) > 0)
            {
                bool wards = h.Guarding && Dot(h.Ahead, Unit(Flat(a.By))) < -.3f; if (wards) { _parried++; w.Cue("acorn", h.Eyes + Scale(h.Ahead, .5f), .9f); } else { w.Cue("acorn", h.Eyes, 1); h.Shake = MathF.Max(h.Shake, .16f); } a.By = new Vector3(-a.By.X, 0, -a.By.Z) * (wards ? .7f : .25f) + new Vector3(0, .02f, 0); a.At += a.By;
            }
            if (a.At.Y < floor) { a.At.Y = floor; if (a.By.Y < -.03f) { a.By = new(a.By.X * .4f, -a.By.Y * .3f, a.By.Z * .4f); w.Cue("patter-earth", a.At, .08f); } else a.Lies = 1; } Acorns[i] = a;
        }
    }

    // ---------------------------------------------------------------- the hands

    private static readonly (PlayerButtons Press, string Text, string Does)[] Words = [(Interact, "[look] “Moon, snail, fish”", "wrong"), (Reload | Inventory, "[scroll] “Fish, moon, snail”", "right"), (Use, "[charm] “Your mother is calling you”", "mother")], Pleas = [(Interact, "[look] “Guilty”", "guilty"), (Reload | Inventory, "[scroll] “Not guilty”", "not"), (Use, "[charm] “It was the dog”", "dog")];
    private const PlayerButtons Interact = PlayerButtons.Interact, Reload = PlayerButtons.Reload, Inventory = PlayerButtons.Inventory, Use = PlayerButtons.Use;
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Ask != "";
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. (Of(w).Ask == "word" ? Words : Pleas).Select(s => (s.Text, ""))] : null;
    public static bool Hands(ProjectGame w, PlayerCommand input) { if (!Asks(w)) { if (Games.TryGetValue(w, out var no)) no._heard = 0; return false; } var n = Of(w); if (++n._heard < 25) return false; foreach (var (press, _, does) in n.Ask == "word" ? Words : Pleas) if ((input.Pressed & press) != 0) { (n._said, n._heard) = (does, 0); return true; } return false; }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || Far(w.Hunter.Feet, Middle) > 9 || Asks(w)) yield break; bool done = w.Fact("astray.fort") != "";
        if (n._gives && w.Fact("fort.charm") == "") { var hand = n.Mei.Feet + Scale(n.Mei.Ahead, .25f) + new Vector3(0, .62f, 0); yield return new("fort.charm", hand, "Take it", g => { g.Facts["fort.charm"] = "1"; g.Charms++; g.Cue("paper", hand, .6f); g.Tell("A charm. The paper is from the headman's book, and the sign on it is a fish.", 320); }) { Reach = 2.4f }; }
        if (n.Here && !done) yield break; var doll = World(Doll.X, Doll.Y, 1.1f); if (n.Falls == 0) yield return new("fort.hat", doll, "Look under the hat", g => { g.Cue("straw", doll, .4f); g.Tell(done ? "A face in charcoal. The mouth has been wiped away and drawn again, friendlier." : "A face in charcoal. It looks strict.", 260); }) { Reach = 2.0f };
    }

    /// <summary>Two pairs of small feet, there and back, and one pair that runs.</summary>
    private static float Dice(int k, uint row) => Homes.Maker.Dice(k, 7500 + row);
    public static void Trail(ProjectGame w)
    {
        var l = Astray.Fort; var prints = Prints.Of(w); int k = 0; for (float s = 1; s < l.Length - Ring; s += .36f, k++) { var on = Astray.On(l, s); int who = k % 3; float size = who == 1 ? .42f : .58f; bool back = who == 2; var at = Astray.Point(l, s) + Scale(Right(on), (who - 1) * .32f + .18f * SinCos(s * .7f + who).Sin); prints.Leave(Prints.Before, Mark.Sandal, Ground.On(at), back ? Scale(on, -1) : on, k / 3 % 2 == 0, .6f, size).Lasts = true; }
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        FortShape.Boards(canvas); if (!canvas.Sees(Middle, 9, 170)) return; Games.TryGetValue(w, out var n); FortShape.Draw(canvas, w, n); if (n is not { Here: true }) return;
        foreach (var c in (Child[])[n.Mei, n.Kichi])
        {
            if (!c.Shown) continue; string? said = w.VoiceTicks > 0 && w.Voice == n._text && n._who == c.Id && n._text.Contains('“') ? n._text[n._text.IndexOf('“')..] : null; var feet = canvas.Between(c.Before, c.Feet) + new Vector3(0, float.Lerp(c.UpBefore, c.Up, canvas.Blend), 0); bool pets = n._act == "stroked" && n._dog; Vector3? look = pets ? w.Dog.Feet + new Vector3(0, .4f, 0) : n.Now is Does.Court or Does.Over ? canvas.Eye : null; var ahead = pets ? Unit(Flat(w.Dog.Feet - c.Feet)) : c.Ahead;
            People.Draw(canvas, new(c.Id, feet, ahead, look, c.Sits && c.There, said, (w.Tick - n._at) / 60f, Barefoot: true, Idles: false));
        }
    }

    /// <summary>For looks: close before the gate, "court" inside with the word said, "plea" when the straw is asked, "kitchen" behind, and "fire" while acorns fly.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("court") || words.Contains("plea")) { Astray.Eager = true; w.Facts["fort.in"] = "word"; var n = Of(w); n.Now = Does.Lets; var at = World(-.2f, 2.3f); var to = World(Tub.X, Tub.Y) - at; return (at, Math.Atan2(-to.X, -to.Z)); }
        if (words.Contains("kitchen")) { var (s, c) = SinCos(Gap); var at = World(s * (Ring + 1.6f), c * (Ring + 1.6f)); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z)); }
        if (words.Contains("fire")) { var n = Of(w); n._wrong = 1; n.Do(Does.Shoots); n.Here = n._begun = true; } if (words.Contains("close") || words.Contains("fire")) { Astray.Eager = true; var at = World(.3f, Ring + 2.4f); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z)); } return Astray.Stage(w, Astray.Fort, words);
    }
}
