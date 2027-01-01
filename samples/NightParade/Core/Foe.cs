using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A capsule of a body: the picture, the blade and the blows all use the same ones.</summary>
internal readonly record struct Bone(Vector3 A, Vector3 B, float Radius);

/// <summary>Anything that one can fight. Its bones are what the blade cuts and what hits the hunter.</summary>
internal abstract class Foe(int bones)
{
    public readonly Bone[] Body = new Bone[bones], Before = new Bone[bones];
    /// <summary>What each part has suffered.</summary>
    public readonly float[] Hurt = new float[bones];
    public Vector3 Feet, Ahead = new(0, 0, 1);
    public float Health;

    /// <summary>It is in the world and can be met.</summary>
    public abstract bool Here { get; }
    /// <summary>It cannot answer for a moment, so every blow bites deeper.</summary>
    public virtual bool Open => false;
    /// <summary>There is bone right under the skin, so a blade sticks in it for a moment.</summary>
    public virtual bool Hard(int part) => false;
    /// <summary>There is no blood in it: paper, wood, bones. What flies from a cut is drawn by the foe itself, see <see cref="Blade.Landed.Dry"/>.</summary>
    public virtual bool Dry => false;
    /// <summary>The colour of the splash where a blade lands in it, see <see cref="Blade.Paint"/>: paint, brighter than what lies on the ground afterwards.</summary>
    public virtual Vector3 Ink => new(.40f, .012f, .010f);
    /// <summary>What a blade cuts off it at this part, and what lies there afterwards. See <see cref="Blade.Tufts"/>.</summary>
    public virtual Blade.Coat Wears(int part) => Blade.Coat.None;
    /// <summary>Its feet pack the snow down. False for what floats or weighs nothing.</summary>
    public virtual bool Treads => true;
    /// <summary>What it leaves in wet earth: which print, how deep from 0 to 1, and how far from one to the next. Null for what leaves none. See <see cref="Prints"/>.</summary>
    public virtual (Hounds.Mark Mark, float Weighs, float Stride)? Steps => null;
    /// <summary>It wants to fight. Dog, music and the blade's rest position follow this.</summary>
    public virtual bool Hostile => Here;
    /// <summary>Where it waits for you, as long as it has not moved: an owl on a pine sees it and looks there, see <see cref="Hounds.Perch"/>. Null when nothing is to be feared, for the bird is never wrong.</summary>
    public virtual Vector3? Lurks => null;
    public virtual Vector3 Head => Body[0].B;
    public virtual Vector3 Heart => Body[Math.Min(1, Body.Length - 1)].A;
    /// <summary>How far its body gives way to a cut, see <see cref="Blade.Give"/>. 1 is a man, less is heavier, and 0 is for whoever bends by themselves.</summary>
    public virtual float Recoils => 1;
    /// <summary>Whether a cut in this part is seen for a while. Not where the blade went into an open mouth.</summary>
    public virtual bool Scars(int part) => true;
    /// <summary>What lies about where it falls and flies up at the last blow, see <see cref="Blade.LastCut"/>. Null for whoever is not the end of a hunt.</summary>
    public virtual Blade.Drift? Drifts => null;
    /// <summary>The middle of the ring in which that flies up, on the ground or on the water, and how far from it the body reaches.</summary>
    public virtual (Vector3 At, float Wide) RisesFrom => (Feet, 0);
    /// <summary>What else happens around it at that moment.</summary>
    public virtual void AtLast() { }
    /// <summary>It is so large that the eyes of whoever stands close would be inside it. Then it is kept out of them, see <see cref="Blade.Room"/>.</summary>
    public virtual bool Fills => false;
    /// <summary>How far the eyes stay from its skin when it <see cref="Fills"/> the picture.</summary>
    public virtual float Apart => Blade.Room.Skin;
    /// <summary>What strikes: a hand, a blade, a jaw. For the tests that ask whether one can see it come, see Art/rounds.cs -- view.</summary>
    public virtual Vector3 Striker => Head;
    /// <summary>In how many ticks a blow that has begun is there, or -1 while none is on its way. Whoever has the half second (<see cref="Blade.HalfSecond"/>) knows it 30 ticks before.</summary>
    public virtual int Soon => -1;
    /// <summary>The same for somebody who believes what they see: a false blow looks like a true one. For the tests, see Art/same.cs.</summary>
    public virtual int Seems => Soon;
    /// <summary>What the blow is called that is on its way, as in <see cref="Blade.Hunter.Struck"/>, and whether a blade turns it. Whoever does not know the keys yet is told them then, see <see cref="Blade.Lessons"/>. Empty for one that nobody has to be told of.</summary>
    public virtual string NowComes => "";
    public virtual bool CanTurn => true;
    /// <summary>Where the blow that is on its way lands, painted on the ground. Null for one that is answered at any distance, or that nobody has to be shown.</summary>
    public virtual Blade.Lands? Marks => null;
    /// <summary>What helps against it now, for the goal on the picture: one sentence with its key, and where one does it. Few of them, each for one stretch of the fight and not for one blow: whoever fights cannot read a new one every second. Null for a foe that steel and a guard are enough for.</summary>
    public virtual (string Do, Vector3 At)? Helps => null;
    /// <summary>A blade does something to it. Nobody is told to cut at what no steel goes through.</summary>
    public virtual bool Cuttable => true;
    /// <summary>A paper with a name does something to it now.</summary>
    public virtual bool HeedsPaper => false;
    /// <summary>How much harder its blows are than their table says.</summary>
    public virtual float Force => 1;

    /// <summary>One tick: keep Body in Before, decide, move, set Body.</summary>
    public abstract void Tick();
    /// <summary>After everybody has moved: does it touch the hunter?</summary>
    public virtual void Touch() { }
    /// <summary>A part is hurt. How is "blade", "stab", "arrow", "fire", "fall" or a name of your own. Returns what it cost.</summary>
    public abstract float Wound(int part, float force, Vector3 at, string how);
    /// <summary>A paper with a name on it has reached it.</summary>
    public virtual void Named(bool right) { }
    /// <summary>The dog jumps at it. True if it has a hold.</summary>
    public virtual bool Bite() => false;
    /// <summary>The dog still has a hold, and what its teeth do meanwhile.</summary>
    public virtual bool Bitten => false;
    public virtual void Gnaw() { }
    /// <summary>A blow has begun that goes past you if somebody makes it look round now. See <see cref="Hounds.Dogs.Dart"/>.</summary>
    public virtual bool Heeds => false;
    /// <summary>The dog goes at it without being told, when it comes near you.</summary>
    public virtual bool Worries => false;
    /// <summary>How this one answers a lantern that is held up before it, see <see cref="Blade.Raised"/>, and what it does in the moment when the light reaches it.</summary>
    public virtual Blade.Minds Minds => Blade.Minds.Nothing; public virtual void Lit() { }
    /// <summary>It looks round at this in the middle of its blow, and stands open for less than a second.</summary>
    public virtual void Startles(Vector3 at) { }
    /// <summary>Somebody else has struck while it was open, see <see cref="Blade.Called"/>. So many ticks of its opening come back, and the blade may take from it as much as if nobody had.</summary>
    public virtual void Anew(int ticks) { }
    /// <summary>It is thrown down, and lies as it lies in its own fight when somebody does that to it.</summary>
    public virtual void Topples(Vector3 at) => Startles(at);
    /// <summary>It is in the air, and whoever gets hold of it brings it down.</summary>
    public virtual bool Airborne => false;
    /// <summary>For so many ticks somebody holds it: it does nothing and nobody is hurt by it. And for so many ticks it has no guard: whatever it does, steel bites as if it were <see cref="Open"/>. Every foe says so in its own Open.</summary>
    public int Seized, Unguarded;
    /// <summary>One tick of it, unless it is held.</summary>
    public void Lasts() { if (Unguarded > 0) Unguarded--; if (Seized <= 0) { Tick(); return; } Seized--; Array.Copy(Body, Before, Body.Length); }
    /// <summary>The dog can get at it.</summary>
    public virtual bool Reachable => Here;
    /// <summary>A stab while it holds the hunter. True when it lets go.</summary>
    public virtual void Stabbed(int count) { }
    public virtual void Draw(Canvas canvas) { }

    /// <summary>What a blade touches first between two moments, or null.</summary>
    public (int Part, Vector3 At)? Cut(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1)
    {
        for (int k = 1; k <= 5; k++)
        {
            Vector3 a = Mix(hilt0, hilt1, k / 5f), b = Mix(tip0, tip1, k / 5f);
            float best = .04f; int which = -1; float along = 0;
            for (int i = 0; i < Body.Length; i++)
            {
                var (s, _, d) = Closest(a, b, Body[i].A, Body[i].B);
                if (d - Body[i].Radius < best) (best, which, along) = (d - Body[i].Radius, i, s);
            }
            if (which >= 0) return (which, Mix(a, b, along));
        }
        return null;
    }
}
