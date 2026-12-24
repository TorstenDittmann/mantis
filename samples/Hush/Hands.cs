using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Grip { Nothing, Door, Lamp, Item, Body, Heart, Rope }

/// <summary>What the creature could use now.</summary>
internal readonly record struct Target(Grip Kind, int Index = -1)
{
    public override string ToString() => Kind == Grip.Nothing ? "nothing" : $"{Kind}-{Index}".ToLowerInvariant();
}

/// <summary>What it does to a man. Pounce: through the air at him. Haul: from above, and up with him. Bite: on the floor.</summary>
internal enum Deed { None, Pounce, Haul, Bite }

public sealed partial class ProjectGame
{
    internal const int HaulTicks = 82, BiteTicks = 74;
    internal Target Aimed;
    /// <summary>The man that a strike would reach.</summary>
    internal Man? Prey;
    private Deed _deed;
    private int _deedAt, _deedFor;
    private Man? _prey, _carried, _flung;
    private Vector3 _from, _goal;
    private bool _warded;

    internal Deed Deed => _deed;
    internal int DeedTicks => Tick - _deedAt;
    internal Man? Victim => _prey;
    internal Man? Carried => _carried;

    /// <summary>Tell the ears and the eyes that something happened at a place.</summary>
    internal void Say(string kind, string id, Vector3 at, string? reason = null)
    {
        Emit(new(kind, id, reason));
        if (kind is "crash" or "bang" or "struck" or "shot" or "repel" or "seize" or "kill" or "bite" or "perish") Jar(kind switch { "crash" => .07f, "bite" or "kill" => .022f, "seize" => .03f, "bang" => .02f, _ => .055f });
        else if (kind == "land" && id == "creature") Jar(reason == "hard" ? .014f : .006f);
        Voice(kind, id, at, reason);
    }

    /// <summary>Collect what claws can hold now.</summary>
    private void Gather()
    {
        var loose = Doors.Where(d => d.Blocks && !d.Front).Select(d => d.Closed);
        if (Chandelier.Down) loose = loose.Append(PhysicsBox.FromBounds(House.Chandelier with { Y = 0 } - new Vector3(.6f, 0, .6f), House.Chandelier with { Y = .9f } + new Vector3(.6f, 0, .6f)));
        _shell.Gather(loose);
    }

    // ---- Things

    private Target Aim()
    {
        var best = new Target(Grip.Nothing);
        float least = float.PositiveInfinity;
        var where = Vector3.Zero;
        void Offer(Grip kind, int index, Vector3 at, float reach, float prefer = 0)
        {
            var way = at - You.At;
            float far = Length(way);
            if (far > reach) return;
            float score = far - .9f * Dot(Unit(at - Camera.Eye, Camera.Way), Camera.Way) - prefer;
            if (score < least) (best, least, where) = (new(kind, index), score, at);
        }
        if (_carried != null) return new(Grip.Body, _carried.Number);
        if (Heart is { Taken: false, Carrier: null, Home: false }) Offer(Grip.Heart, 0, Heart.At, 1.7f, 1);
        if (Held == null)
            for (int i = 0; i < Items.Length; i++)
                if (!Items[i].Broken) Offer(Grip.Item, i, Items[i].Now.At + Rotate(Items[i].Middle, Items[i].Now.Turn), 1.7f);
        for (int i = 0; i < Lamps.Length; i++)
            if (Lamps[i].Lit && Lamps[i].Plan.Name != "fire") Offer(Grip.Lamp, i, Lamps[i].Flame, Lamps[i].Plan.Name == "chandelier" ? 3.1f : 1.75f, .5f);
        for (int i = 0; i < Doors.Length; i++)
            if (Doors[i].Goal > .5f)
            {
                var leaf = Doors[i].Leaf(Doors[i].Open);
                Offer(Grip.Door, i, leaf.At + Rotate(new(.55f, 1.2f, 0), leaf.Turn), 1.5f, -.3f);
            }
        foreach (var man in Men)
            if (man.Mode == Mode.Dead) Offer(Grip.Body, man.Number, man.Hung ?? man.Feet + new Vector3(0, .25f, 0), 1.5f, .1f);
        if (!Chandelier.Cut) Offer(Grip.Rope, 0, House.Cleat, 1.8f, .4f);
        return best.Kind == Grip.Nothing || Reaches(Lerp(where, You.At, .2f)) ? best : new(Grip.Nothing);
    }

    /// <summary>Whether no wall is between it and a thing. A long arm finds its way over the edge of a table.</summary>
    private bool Reaches(Vector3 at) => House.Clear(You.At, at, House.Masonry) && House.Clear(You.At, at, House.Slabs) && !Doors.Any(d => d.Open < .35f && !d.Front && House.Ray(You.At, at - You.At, d.Closed.Min, d.Closed.Max) < 1);

    private void Interact(Target target)
    {
        switch (target.Kind)
        {
            case Grip.Heart:
                Heart.Taken = true;
                _health = 1;
                Say("swallow", "heart", You.At);
                Tell("It beats in your chest again. They will not find it now.", null, 5);
                break;
            case Grip.Item:
                Held = Items[target.Index];
                Held.Thrown = false;
                _world.SetMotion(Held.Body, RigidMotion.Dynamic);
                Say("taken", "hand", Held.Now.At, Held.Title);
                break;
            case Grip.Lamp:
                Put(Lamps[target.Index]);
                break;
            case Grip.Door:
                var door = Doors[target.Index];
                door.Jam = door.Front ? 190 : 80;
                Push(door, false, .14f);
                Sound(door.Middle, 9, "door");
                break;
            case Grip.Body when _carried != null:
                Release();
                break;
            case Grip.Body:
                if (Held != null) Drop();
                _carried = Men[target.Index];
                (_carried.Held, _carried.Hung) = (true, null);
                Say("lift", _carried.Who.Name, You.At);
                break;
            case Grip.Rope:
                Chandelier.Cut = true;
                Say("cut", "rope", House.Cleat);
                break;
        }
    }

    /// <summary>A cold breath, and the flame is gone.</summary>
    private void Put(Lamp lamp)
    {
        lamp.Lit = false;
        lamp.Changed = Tick;
        _snuffed++;
        Say("snuffed", "lamp", lamp.Flame);
        foreach (var man in Men) man.Dark(lamp.Flame);
    }

    internal void Light(Lamp lamp)
    {
        if (lamp.Broken) return;
        lamp.Lit = true;
        lamp.Changed = Tick;
        Say("lit", "lamp", lamp.Flame);
    }

    /// <summary>Open or close a door. The faster it goes, the louder it is.</summary>
    internal void Push(Door door, bool open, float speed, string? how = null)
    {
        door.Goal = open ? 1 : 0;
        door.Speed = speed;
        if (open) door.Jam = 22;
        Say(how ?? (open ? "open" : speed > .1f ? "slam" : "close"), door.Name, door.Middle);
    }

    private void Drop()
    {
        if (Held is not { } item) return;
        Held = null;
        _world.SetVelocity(item.Body, default);
    }

    /// <summary>What the player looks at, past the body of the creature.</summary>
    private Vector3 Sight(float most)
    {
        var way = Camera.Way;
        float skip = MathF.Max(0, Dot(You.At - Camera.Eye, way)) + .4f, best = _shell.Cast(Camera.Eye + Scale(way, skip), way, most, .05f) + skip;
        // The eyes help a little when a man or a lamp is close to the line.
        foreach (var man in Men)
        {
            if (!man.Free) continue;
            var to = man.Chest + new Vector3(0, .15f, 0) - Camera.Eye;
            float along = Dot(to, way);
            if (along > skip && along < best && Length(to - Scale(way, along)) < .3f + along * .05f) return man.Chest + new Vector3(0, .15f, 0);
        }
        foreach (var lamp in Lamps)
        {
            if (lamp.Broken || lamp.Fixed || lamp.Glow < .1f) continue;
            var to = lamp.Flame - new Vector3(0, .1f, 0) - Camera.Eye;
            float along = Dot(to, way);
            if (along > skip && along < best + .4f && Length(to - Scale(way, along)) < .15f + along * .035f) return lamp.Flame - new Vector3(0, .1f, 0);
        }
        return Camera.Eye + Scale(way, best);
    }

    private void Throw(Item item)
    {
        var to = Sight(16) - item.Now.At;
        float t = MathF.Max(.12f, Length(to) / 13);
        Held = null;
        item.Thrown = true;
        _thrown++;
        _world.SetVelocity(item.Body, Shorten(Scale(to, 1 / t) + new Vector3(0, .5f * 9.81f * t, 0), 17), new(-6, 3, 2));
        Say("throw", "hand", You.At);
    }

    // ---- Men

    /// <summary>The man that it could take from here, and the one the player looks at first.</summary>
    private Man? Choose()
    {
        if (_carried != null || You.Flies) return null;
        Man? best = null;
        float least = float.PositiveInfinity;
        foreach (var man in Men)
        {
            if (!man.Free) continue;
            var way = man.Chest - You.At;
            float far = Length(way), aim = Dot(Unit(man.Chest - Camera.Eye, Camera.Way), Camera.Way);
            bool above = Above(man);
            if (far > (above ? 7.6f : 5.4f) || aim < (far < 1.7f || above ? .2f : .82f)) continue;
            if (_shell.Cast(You.At, Scale(way, 1 / far), far - .4f, .1f) < far - .55f) continue;
            float score = far - 5 * aim;
            if (score < least) (best, least) = (man, score);
        }
        return best;
    }
    private bool Above(Man man) => You.Up.Y < -.6f && Length(Flat(man.Feet - You.At)) < 1.5f && You.At.Y > man.Head.Y + .3f;

    private void Strike()
    {
        if (Held is { } item) { Throw(item); return; }
        if (_carried is { } body) { Fling(body); return; }
        if (Prey is not { } man) { Say("swipe", "creature", You.At); return; }
        _prey = man;
        (_from, _deedAt) = (You.At, Tick);
        if (Above(man)) { _deed = Deed.Haul; _goal = You.At; Say("reach", "creature", You.At); return; }
        _deed = Deed.Pounce;
        _deedFor = Math.Max(9, (int)(Length(man.Chest - You.At) / 12 * TicksPerSecond));
        You.Flies = true;
        Say("lunge", "creature", You.At);
    }

    /// <summary>Whether he sees it coming and holds the light against it.</summary>
    private bool Wards(Man man) => man.Ready && man.Fear < .85f;

    /// <summary>The light in its face. It lets go and pays for it.</summary>
    private void Repel(Man man)
    {
        _deed = Deed.None;
        _prey = null;
        _health -= .2f;
        _hurtAt = Tick;
        Say("repel", "creature", You.At);
        Tell("He saw you coming. Put out his light, or come from behind or above.", "repel", 6);
        var away = Unit(Flat(You.At - man.Feet), Scale(man.Ahead, 1));
        You.Let(Scale(away, 5.5f) + new Vector3(0, 2.2f, 0));
        man.Scare(.16f, You.At);
        if (_health <= 0) Perish();
    }

    /// <summary>One tick of what it does with a man. It owns the body for as long as that takes.</summary>
    private void Act()
    {
        int t = Tick - _deedAt;
        var man = _prey!;
        You.Velocity = default;
        switch (_deed)
        {
            case Deed.Pounce:
            {
                float s = MathF.Min(1, t / (float)_deedFor);
                if (Length(You.At - man.Chest) > .9f) _warded = Wards(man);
                var to = man.Chest + new Vector3(0, .1f, 0);
                var was = You.At;
                You.At = Lerp(_from, to, s) + new Vector3(0, .35f * 4 * s * (1 - s), 0);
                You.Velocity = Scale(You.At - was, 1 / Dt);
                You.Ahead = Unit(Flat(to - _from), You.Ahead);
                You.Up = Unit(Lerp(You.Up, Vector3.UnitY, .16f), Vector3.UnitY);
                You.Hips = You.At - Scale(Unit(You.Ahead + new Vector3(0, .25f, 0), You.Ahead), Climber.Long);
                if (s < 1) return;
                You.Flies = false;
                if (!man.Free) { _deed = Deed.None; _prey = null; You.Let(default); return; }
                if (_warded) { Repel(man); return; }
                (_deed, _deedAt, _from) = (Deed.Bite, Tick, You.At);
                _goal = man.Feet with { Y = Man.Floor(man.Feet + new Vector3(0, .2f, 0)) } + new Vector3(0, .62f, 0) + Scale(You.Ahead, .5f);
                Seize(man, 13);
                break;
            }
            case Deed.Bite:
            {
                You.At = Lerp(_from, _goal, Smooth(t / 14f));
                (You.Up, You.Flies) = (Vector3.UnitY, false);
                You.Hips = You.At - Scale(You.Ahead, Climber.Long * .92f) - new Vector3(0, .12f, 0);
                if (t is 22 or 38 or 54) Say("bite", man.Who.Name, You.At);
                if (t == 58) Kill(man);
                if (t >= BiteTicks) End(man);
                break;
            }
            case Deed.Haul:
            {
                // Down on long arms, and up again with him.
                var head = man.Head + new Vector3(0, .42f, 0);
                if (t <= 15)
                {
                    float s = t / 15f;
                    if (t < 11) _warded = Wards(man);
                    You.At = Lerp(_from, head, s * s);
                    You.Hips = You.At - Scale(Unit(Lerp(You.Ahead, new(0, -1, 0), MathF.Min(1, s * 2.2f)), You.Ahead), Climber.Long);
                    if (t < 15) break;
                    if (_warded) { Repel(man); return; }
                    Seize(man, 3.5f);
                    _goal = _from;
                    _from = You.At;
                    break;
                }
                float up = Smooth((t - 17) / 30f);
                You.At = Lerp(_from, _goal, up);
                You.Hips = You.At - Scale(Unit(Lerp(new(0, -1, 0), You.Ahead, Smooth(up * 2 - .8f)), You.Ahead), Climber.Long);
                man.Feet = You.At - new Vector3(0, 2.05f, 0);
                if (t is 52 or 64) Say("bite", man.Who.Name, You.At);
                if (t == 66) Kill(man);
                if (t >= HaulTicks) End(man);
                break;
            }
        }
    }

    private void Seize(Man man, float loud)
    {
        bool lit = man.Lit;
        man.Take();
        if (lit) { man.LampLeft = 1; man.Smash(); }
        Talk(man, loud > 5 ? "scream" : "choke", 7);
        if (_speaker == man.Who.Title) _captionFor = Math.Min(_captionFor, Tick - _captionAt + 16);
        Say("seize", man.Who.Name, man.Chest);
        Sound(man.Chest, loud, "scream", man);
        // Who sees it happen will not forget it.
        foreach (var other in Men)
            if (other != man && other.Free && Length(other.Head - man.Chest) < 9 && Dot(Unit(man.Chest - other.Head, other.Look), other.Look) > .3f && LightAt(man.Chest) > .08f && Sees(other.Head, man.Chest)) { other.Scare(.35f, man.Chest); other.Spot(); }
    }

    private void Kill(Man man)
    {
        man.Die();
        Stolen = man;
        _feastAt = Tick;
        _health = MathF.Min(1, _health + .5f);
        Say("kill", man.Who.Name, You.At);
    }

    private void End(Man man)
    {
        (_deed, _prey) = (Deed.None, null);
        _carried = man;
        man.Held = true;
        You.Velocity = default;
        You.At = _shell.Free(You.At, Climber.Size);
    }

    /// <summary>Let go of a body. From a ceiling it stays there, hooked by its coat, where few people look.</summary>
    private void Release()
    {
        if (_carried is not { } man) return;
        _carried = null;
        man.Held = false;
        if (You.Up.Y < -.6f && !You.Flies && _phase == Phase.Play) { man.Hung = You.At - Scale(You.Up, Climber.Size); Say("hang", man.Who.Name, You.At); }
        else Say("drop", man.Who.Name, You.At);
        man.Feet = You.At with { Y = Under2(You.At) };
    }

    /// <summary>The height of the ground below a place.</summary>
    private float Under2(Vector3 at) => at.Y - _shell.Cast(at, new(0, -1, 0), 9, .05f) - .05f;

    /// <summary>The dead at the living. Nothing else breaks a man as fast.</summary>
    private void Fling(Man man)
    {
        _carried = null;
        man.Held = false;
        man.Hung = null;
        var from = You.At + Scale(You.Up, .3f);
        var to = Sight(12) - from;
        float t = MathF.Max(.15f, Length(to) / 9.5f);
        man.Fling = Shorten(Scale(to, 1 / t) + new Vector3(0, .5f * 9.81f * t, 0), 13);
        man.Feet = from;
        _flung = man;
        _thrown++;
        Say("fling", man.Who.Name, You.At);
    }

    /// <summary>What a body in the air does, and where one in the claws is.</summary>
    private void Bodies()
    {
        if (_carried is { } held) held.Feet = You.At;
        if (_flung is not { } man) return;
        man.Fling += new Vector3(0, -9.81f * Dt, 0);
        man.Feet += Scale(man.Fling, Dt);
        foreach (var other in Men)
        {
            if (!other.Free || Length(other.Chest - man.Feet) > .95f) continue;
            other.Smash();
            other.Stagger(man.Feet - man.Fling, .6f);
            Say("thud", man.Who.Name, man.Feet, "hard");
            man.Fling = Scale(man.Fling, .2f);
        }
        if (_shell.Near(man.Feet, out _, 1) > .28f) return;
        man.Fling = default;
        man.Feet = man.Feet with { Y = Under2(_shell.Free(man.Feet, .3f)) };
        _flung = null;
        Say("thud", man.Who.Name, man.Feet, "hard");
        Sound(man.Feet, 9, "crash");
    }

    /// <summary>It speaks with the voice of the last one it took. Before the first, it scratches.</summary>
    private void Whisper()
    {
        if (Tick < _called + 270) return;
        _called = Tick;
        if (Stolen is { } dead)
        {
            string id = $"{dead.Who.Name}.lure.{_dice.Next(Lines.Count(dead.Who.Name, "lure"))}";
            var line = Lines.All[id];
            Emit(new("voice", id));
            Speech(id, You.At, 6);
            Caption(line.Text, (int)(line.Seconds * TicksPerSecond), "You", true);
        }
        else Say("scratch", "creature", You.At);
        // Only the closest one comes.
        var near = Men.Where(m => m.Free).MinBy(m => Length(m.Feet - You.At));
        near?.Hear(You.At, 15, "voice");
    }
    private int _called = -9999;
    internal bool CanCall => Tick >= _called + 270;

    /// <summary>A pistol. The ball flies to where the creature was a moment ago.</summary>
    internal void Bang(Man man, Vector3 at)
    {
        Say("bang", man.Who.Name, man.Lamp);
        Sound(man.Chest, 24, "crash", man);
        if (Length(at - You.At) < .62f && Sees(man.Lamp, You.At)) Struck(man, .34f, "shot");
        else Say("ricochet", "wall", at);
    }

    // ---- What moves by itself

    private void Carry()
    {
        if (Held is not { } held) return;
        var body = _world[held.Body];
        var turn = body.Orientation;
        var target = You.At + Scale(You.Ahead, .52f) + Scale(You.Up, .02f);
        var off = target - body.CenterOfMass;
        if (Length(off) > 1.2f)
        {
            _world.SetPose(held.Body, target - Rotate(held.Middle, turn), turn);
            _world.SetVelocity(held.Body, default);
            return;
        }
        _world.SetVelocity(held.Body, Shorten(Scale(off, 30), 14) + new Vector3(0, 9.81f * Dt, 0), default);
    }

    private void Follow()
    {
        for (int i = 0; i < _world.ContactCount; i++)
        {
            var contact = _world.Contact(i);
            if (contact.Speed < 1.1f) continue;
            foreach (var item in Items)
            {
                if (item.Body != contact.BodyA && item.Body != contact.BodyB || item == Held || item.Broken || Tick < item.Quiet) continue;
                item.Quiet = Tick + 8;
                var at = item.Now.At;
                if (item.Fragile && contact.Speed > 3) { Break(item, at); continue; }
                Say(item.Title == "book" ? "thud" : "clang", item.Name, at, contact.Speed > 3 ? "hard" : "soft");
                Sound(at, item.Title == "book" ? 6 : contact.Speed > 3 ? 13 : 7, "thing");
            }
        }
        foreach (var item in Items)
        {
            if (item.Broken) continue;
            var body = _world[item.Body];
            if (body.Sleeping && item != Held) { item.Thrown = false; continue; }
            item.Now = new(body.Position, body.Orientation);
            if (!item.Thrown) continue;
            var middle = item.Now.At + Rotate(item.Middle, item.Now.Turn);
            foreach (var lamp in Lamps)
                if (!lamp.Broken && !lamp.Fixed && Vector3.DistanceSquared(middle, lamp.Flame - new Vector3(0, .1f, 0)) < .1f) Shatter(lamp);
            foreach (var man in Men)
            {
                if (!man.Free || Length(body.Velocity) < 3.5f) continue;
                var near = Vector3.Clamp(middle, man.Feet + new Vector3(0, .2f, 0), man.Feet + new Vector3(0, 1.75f, 0)) with { X = man.Feet.X, Z = man.Feet.Z };
                if (Length(middle - near) > .46f && Length(middle - man.Lamp) > .4f) continue;
                Say("hit", man.Who.Name, middle);
                Sound(middle, 9, "crash", man);
                man.Smash();
                man.Stagger(middle - body.Velocity, .22f);
                item.Thrown = false;
                if (item.Fragile) Break(item, middle);
                break;
            }
        }
    }

    internal void Shatter(Lamp lamp)
    {
        bool lit = lamp.Lit;
        lamp.Broken = true;
        lamp.Lit = false;
        lamp.Changed = Tick;
        // The pieces lie on the floor below.
        lamp.Shards = lamp.Plan.At with { Y = Man.Floor(lamp.Plan.At + new Vector3(0, .2f, 0)) };
        if (lit) _snuffed++;
        Say("shatter", "lamp", lamp.Flame);
        Sound(lamp.Flame, 14, "thing");
        foreach (var man in Men) man.Dark(lamp.Flame);
    }

    private void Break(Item item, Vector3 at)
    {
        item.Broken = true;
        _world.SetEnabled(item.Body, false);
        Say("smash", item.Name, at);
        Sound(at, 13, "thing");
        item.Now = new(at with { Y = Man.Floor(at + new Vector3(0, .1f, 0)) }, Quaternion.Identity);
    }

    private void Swing(Door door)
    {
        door.Jolt *= .86f;
        if (door.Open == door.Goal) return;
        bool before = door.Blocks;
        // A closing leaf waits for whoever stands in the way.
        if (door.Goal < door.Open && door.Open < .75f && (Within(door, You.Ground) || Men.Any(m => m.Alive && Within(door, m.Feet)))) return;
        door.Open = door.Goal > door.Open ? MathF.Min(door.Goal, door.Open + door.Speed * (1.15f - door.Open * .7f)) : MathF.Max(door.Goal, door.Open - door.Speed);
        if (door.Open == 0) { Say("latch", door.Name, door.Middle, door.Speed > .1f ? "hard" : "soft"); if (door.Speed > .1f) door.Jolt = 1; }
        _world.SetEnabled(door.Body, door.Open < .1f);
        if (_acoustics.Portals.FirstOrDefault(p => p.Name == door.Name) is { } portal) portal.Open = Math.Clamp(.08f + door.Open * 1.3f, 0, 1);
        if (door.Blocks != before) Gather();
    }

    private static bool Within(Door door, Vector3 at) => at.Y > door.Hole.Bottom - .6f && at.Y < door.Hole.Top && MathF.Abs(at.X - door.Middle.X) < (door.Wall.AlongZ ? .4f : .8f) && MathF.Abs(at.Z - door.Middle.Z) < (door.Wall.AlongZ ? .8f : .4f);

    private void Fall()
    {
        if (!Chandelier.Cut || Chandelier.Down) return;
        Chandelier.Speed += 9.81f * Dt;
        Chandelier.Y -= Chandelier.Speed * Dt;
        var lamp = Lamps.First(l => l.Plan.Name == "chandelier");
        lamp.Flame.Y = Chandelier.Y - MantisProject.Chandelier.Candles;
        if (Chandelier.Y > MantisProject.Chandelier.Rest) return;
        Chandelier.Y = MantisProject.Chandelier.Rest;
        Chandelier.Down = true;
        lamp.Broken = true;
        lamp.Lit = false;
        lamp.Shards = House.Chandelier with { Y = 0 };
        var at = House.Chandelier with { Y = .5f };
        Say("crash", "chandelier", at);
        foreach (var man in Men)
        {
            if (!man.Free || man.Feet.Y > 1.5f || Length(Flat(man.Feet - at)) > 1.9f) continue;
            if (man.Lit) { man.LampLeft = 1; man.Smash(); }
            Talk(man, "choke", 7);
            man.Die();
            Stolen = man;
            Crushed++;
        }
        Sound(at, 45, "crash");
        Gather();
        if (Length(Flat(You.At - at)) < 1.3f && You.At.Y < 2) { _health -= .5f; if (_health <= 0) Perish(); else You.At = _shell.Free(You.At, Climber.Size); }
    }
    internal int Crushed;
}
