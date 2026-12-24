using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Grip { Nothing, Door, Lamp, Item, Key, Closet, Rope, Exit }

/// <summary>What the player looks at and could use.</summary>
internal readonly record struct Target(Grip Kind, int Index = -1)
{
    public override string ToString() => Kind == Grip.Nothing ? "nothing" : $"{Kind}-{Index}".ToLowerInvariant();
}

public sealed partial class ProjectGame
{
    internal Target Aimed;

    private ReadOnlySpan<PhysicsBox> Boxes => CollectionsMarshal.AsSpan(_solids);

    /// <summary>Tell the ears and the eyes that something happened at a place.</summary>
    internal void Say(string kind, string id, Vector3 at, string? reason = null)
    {
        Emit(new(kind, id, reason));
        Speak(kind, id);
        Voice(kind, id, at, reason);
    }

    /// <summary>Collect what stops feet now.</summary>
    private void Gather()
    {
        _solids.Clear();
        _solids.AddRange(House.Masonry);
        _solids.AddRange(House.Panes);
        _solids.AddRange(House.Slabs);
        _solids.AddRange(House.Rails);
        _solids.AddRange(Furnishing.Solids);
        foreach (var door in Doors)
            if (door.Blocks) _solids.Add(door.Closed);
        if (Chandelier.Down) _solids.Add(PhysicsBox.FromBounds(House.Chandelier with { Y = 0 } - new Vector3(.6f, 0, .6f), House.Chandelier with { Y = .9f } + new Vector3(.6f, 0, .6f)));
    }

    private Target Aim()
    {
        var eye = Eye;
        var along = Direction(_yaw, _pitch);
        float wall = float.PositiveInfinity;
        foreach (var box in House.Masonry) wall = MathF.Min(wall, House.Ray(eye, along, box.Min, box.Max));
        foreach (var box in House.Slabs) wall = MathF.Min(wall, House.Ray(eye, along, box.Min, box.Max));
        var best = new Target(Grip.Nothing);
        float nearest = MathF.Min(Reach, wall + .3f);
        void Offer(Grip kind, int index, Vector3 middle, Vector3 half, float prefer = 0)
        {
            float far = House.Ray(eye, along, middle - half, middle + half);
            if (far <= Reach + .2f && far - prefer < nearest) (best, nearest) = (new(kind, index), far - prefer);
        }
        for (int i = 0; i < Keys.Length; i++)
            if (!Keys[i].Taken) Offer(Grip.Key, i, Keys[i].At, new(.16f, .12f, .16f), .8f);
        if (Held == null)
            for (int i = 0; i < Items.Length; i++)
                if (!Items[i].Broken) Offer(Grip.Item, i, Items[i].Now.At + Rotate(Items[i].Middle, Items[i].Now.Turn), new(.13f), .3f);
        for (int i = 0; i < Lamps.Length; i++)
            if (!Lamps[i].Broken && !Lamps[i].Fixed) Offer(Grip.Lamp, i, Lamps[i].Flame - new Vector3(0, .12f, 0), new(.17f, .24f, .17f), .2f);
        for (int i = 0; i < Doors.Length; i++)
        {
            var door = Doors[i];
            if (door.Broken) continue;
            if (door.Front) { Offer(Grip.Exit, i, door.Middle, door.Closed.HalfSize + new Vector3(0, 0, .15f)); continue; }
            if (door.Open < .5f) { Offer(Grip.Door, i, door.Middle, door.Closed.HalfSize); continue; }
            // An open leaf, as two boxes along it.
            var leaf = door.Leaf(door.Open);
            for (int k = 1; k <= 3; k++) Offer(Grip.Door, i, leaf.At + Rotate(new(.3f * k, 1.1f, 0), leaf.Turn), new(.18f, 1.1f, .18f));
        }
        for (int i = 0; i < Furnishing.Closets.Length; i++) Offer(Grip.Closet, i, Furnishing.Closets[i].Box.Center, Furnishing.Closets[i].Box.HalfSize);
        if (!Chandelier.Cut) Offer(Grip.Rope, 0, House.Cleat, new(.3f, .3f, .3f), .3f);
        return best;
    }

    private void Interact(Target target)
    {
        switch (target.Kind)
        {
            case Grip.Key:
                var key = Keys[target.Index];
                key.Taken = true;
                Say("key", "key", key.At, key.Title);
                Sound(key.At, 2);
                Hunter.Stir(Found);
                break;
            case Grip.Item:
                Held = Items[target.Index];
                Held.Thrown = false;
                _world.SetMotion(Held.Body, RigidMotion.Dynamic);
                Say("taken", "hand", Held.Now.At, Held.Title);
                break;
            case Grip.Lamp:
                var lamp = Lamps[target.Index];
                lamp.Lit = !lamp.Lit;
                lamp.Changed = Tick;
                if (!lamp.Lit) _snuffed++;
                Say(lamp.Lit ? "lit" : "snuffed", "lamp", lamp.Flame);
                Sound(lamp.Flame, .8f);
                Hunter.Notice(lamp);
                break;
            case Grip.Door:
                var door = Doors[target.Index];
                if (door.Need >= 0)
                {
                    if (!Keys[door.Need].Taken)
                    {
                        Say("locked", door.Name, door.Middle);
                        Sound(door.Middle, 3);
                        break;
                    }
                    // The key fits every door of its side of the house.
                    foreach (var other in Doors)
                        if (other.Need == door.Need) Hunter.Unlock(other);
                    Say("unlocked", door.Name, door.Middle);
                    Sound(door.Middle, 4, true);
                    break;
                }
                if (door.Bolted)
                {
                    door.Bolted = false;
                    Say("bolt", door.Name, door.Middle);
                    Sound(door.Middle, 2);
                }
                Push(door, door.Goal < .5f, _crouched ? .014f : .045f, true);
                break;
            case Grip.Closet:
                _closet = target.Index;
                _hidden = 0;
                Say("closet", "closet", Furnishing.Closets[_closet].Inside, "in");
                Sound(Furnishing.Closets[_closet].Inside, 3);
                Hunter.Vanish(_closet);
                _lean = 0;
                var way = Furnishing.Closets[_closet].Out;
                _yaw = way.X > 0 ? Math.PI / 2 : -Math.PI / 2;
                _pitch = 0;
                break;
            case Grip.Rope:
                Chandelier.Cut = true;
                Say("cut", "rope", House.Cleat);
                break;
            case Grip.Exit:
                if (Found < Keys.Length)
                {
                    Say("locked", "front", Doors[target.Index].Middle);
                    Sound(Doors[target.Index].Middle, 5);
                    break;
                }
                _lock = Math.Max(_lock, 0) + 1;
                _turn = 0;
                _turning = true;
                Say("turn", "front", Doors[target.Index].Middle);
                break;
        }
    }

    private int _turn;
    private bool _turning;
    private bool Turning => _turning;
    /// <summary>How far the lock is that the player turns now, from 0 to 1.</summary>
    internal float LockShare => _turning ? _turn / (float)LockTicks : 0;

    /// <summary>Three locks, each turned slowly. Whoever steps back can go on later.</summary>
    private void TurnLock(PlayerCommand command)
    {
        _noise *= .97f;
        bool leaves = Math.Abs(command.MoveX) + Math.Abs(command.MoveY) > .3;
        if (leaves)
        {
            _turning = false;
            if (_turn < LockTicks) _lock--;
            return;
        }
        if (++_turn < LockTicks) return;
        var door = Doors.First(d => d.Front);
        Say("unlocked", "front", door.Middle, _lock.ToString());
        Sound(door.Middle, 9);
        _turning = false;
        if (_lock < Keys.Length)
        {
            _lock++;
            _turn = 0;
            _turning = true;
            Say("turn", "front", door.Middle);
            return;
        }
        door.Goal = 1;
        door.Speed = .012f;
        Say("freed", "front", door.Middle);
        Held = null;
        Hunter.Dawn();
        Enter(Phase.Escaping);
    }

    private void LeaveCloset()
    {
        var (_, inside, way, box) = Furnishing.Closets[_closet];
        var at = inside + way * (MathF.Abs(way.X * box.HalfSize.X + way.Z * box.HalfSize.Z) + .45f);
        _motor = new(at, new(.2f, (_crouched ? CrouchHeight : StandHeight) / 2, .2f));
        _height = at.Y;
        Say("closet", "closet", inside, "out");
        Sound(at, 2.5f);
        _closet = -1;
        _camera.Cut(null, new(at));
    }

    private void Bolt(Target target)
    {
        if (target.Kind != Grip.Door) return;
        var door = Doors[target.Index];
        if (door.Need >= 0) return;
        if (door.Bolted) door.Bolted = false;
        else
        {
            // From an open door, close and bolt it in one go.
            if (door.Goal > .5f) Push(door, false, .06f, true);
            door.Bolted = true;
        }
        Say("bolt", door.Name, door.Middle);
        Sound(door.Middle, 2.5f);
    }

    /// <summary>Open or close a door. The faster it goes, the louder it is.</summary>
    internal void Push(Door door, bool open, float speed, bool own)
    {
        door.Goal = open ? 1 : 0;
        door.Speed = speed;
        Say(speed < .02f ? "ease" : open ? "open" : "close", door.Name, door.Middle);
        if (own) Sound(door.Middle, speed < .02f ? 1.4f : 6, true);
    }

    private void Throw(Item item)
    {
        var along = Direction(_yaw, _pitch);
        Held = null;
        item.Thrown = true;
        _thrown++;
        _world.SetVelocity(item.Body, Scale(along, 9.2f) + new Vector3(0, 1.6f, 0), Rotate(new(-7, 2, 1), Turn(Vector3.UnitY, -_yaw)));
        Say("throw", "hand", Eye);
    }

    /// <summary>Use what the hands hold against the claws. Returns false if they are empty.</summary>
    internal bool Defend(Vector3 at)
    {
        if (Held is not { } item) return false;
        Held = null;
        if (item.Fragile) Break(item, at);
        else
        {
            item.Thrown = true;
            _world.SetVelocity(item.Body, Scale(Direction(_yaw, .4), 3), new(5, 3, 1));
            Say("clang", item.Name, at);
        }
        Say("struck", "hunter", at);
        return true;
    }

    /// <summary>The first grip tears a sleeve and throws the player to the side. Returns false if they still bleed from the last one.</summary>
    internal bool Wound(Vector3 from)
    {
        if (_wound > 0) return false;
        _wound = WoundTicks;
        _wounds++;
        _turning = false;
        var away = (_motor.Feet - from) with { Y = 0 };
        float far = MathF.Max(.05f, Length(away));
        _shove = Scale(away, 6.5f / far);
        Say("wound", "player", Eye);
        return true;
    }

    internal void Catch()
    {
        _caught++;
        _wound = 0;
        if (_closet >= 0) _closet = -1;
        Held = null;
        _turning = false;
        Enter(Phase.Caught);
        Say("caught", "player", Eye);
    }

    // ---- What moves by itself

    private void Carry()
    {
        if (Held is not { } held) return;
        var body = _world[held.Body];
        var view = Mul(Turn(Vector3.UnitY, -_yaw), Turn(Vector3.UnitX, _pitch * .8));
        var grip = held.Plan.Model switch { "pan" => Turn(Vector3.UnitX, .5), "book" => Mul(Turn(Vector3.UnitY, 1.2), Turn(Vector3.UnitZ, .3)), _ => Turn(Vector3.UnitY, -.5) };
        var turn = Mul(view, grip);
        float sway = MathF.Abs(_step % 1 - .5f) * .02f;
        var target = Eye + Rotate(new Vector3(.36f, -.36f + sway, -.66f), view) - Rotate(held.Middle, turn);
        var middle = target + Rotate(Rotate(body.CenterOfMass - body.Position, Back(body.Orientation)), turn);
        var off = middle - body.CenterOfMass;
        if (Length(off) > .9f)
        {
            _world.SetPose(held.Body, target, turn);
            _world.SetVelocity(held.Body, default);
            return;
        }
        var error = Mul(turn, Back(body.Orientation));
        float sign = error.W < 0 ? -2 : 2;
        _world.SetVelocity(held.Body, Shorten(Scale(off, 28), 11) + new Vector3(0, 9.81f * Dt, 0), Shorten(Scale(new(error.X * sign, error.Y * sign, error.Z * sign), 26), 16));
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
                Sound(at, item.Title == "book" ? 6 : contact.Speed > 3 ? 13 : 7);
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
            {
                if (lamp.Broken || lamp.Fixed || Vector3.DistanceSquared(middle, lamp.Flame - new Vector3(0, .1f, 0)) > .09f) continue;
                Shatter(lamp);
            }
            if (Hunter.Struck(middle, Length(body.Velocity))) { if (item.Fragile) Break(item, middle); else item.Thrown = false; }
        }
    }

    internal void Shatter(Lamp lamp)
    {
        lamp.Broken = true;
        lamp.Lit = false;
        lamp.Changed = Tick;
        // The pieces lie on the floor below.
        lamp.Shards = lamp.Plan.At with { Y = lamp.Plan.At.Y > House.Upper ? House.Upper : lamp.Plan.Name == "landing" ? House.Landing : 0 };
        Say("shatter", "lamp", lamp.Flame);
        Sound(lamp.Flame, 14);
        Hunter.Notice(lamp);
    }

    private void Break(Item item, Vector3 at)
    {
        item.Broken = true;
        item.Now = new(at, Quaternion.Identity);
        _world.SetEnabled(item.Body, false);
        Say("smash", item.Name, at);
        Sound(at, 13);
        // The pieces rain down to the floor.
        float floor = at.Y > House.Upper - .1f ? House.Upper : at.Y > House.Landing - .1f && House.At(at) == Zone.Hall && at.Z < House.StairTop ? House.Landing : 0;
        item.Now = new(at with { Y = floor }, Quaternion.Identity);
    }

    private void Swing(Door door)
    {
        door.Jolt *= .86f;
        if (door.Broken || door.Open == door.Goal) return;
        bool before = door.Blocks;
        // A closing leaf waits for whoever stands in the way.
        if (door.Goal < door.Open && door.Open < .75f && (Within(door, _motor.Feet) || Within(door, Hunter.Feet))) return;
        door.Open = door.Goal > door.Open ? MathF.Min(door.Goal, door.Open + door.Speed * (1.15f - door.Open * .7f)) : MathF.Max(door.Goal, door.Open - door.Speed);
        if (door.Open == 0)
        {
            Say("latch", door.Name, door.Middle, door.Speed > .02f ? "hard" : "soft");
            if (door.Speed > .02f) Sound(door.Middle, 5);
        }
        _world.SetEnabled(door.Body, door.Open < .1f);
        if (_acoustics.Portals.FirstOrDefault(p => p.Name == door.Name) is { } portal) portal.Open = Math.Clamp(.08f + door.Open * 1.3f, 0, 1);
        if (door.Blocks != before) Gather();
    }

    private static bool Within(Door door, Vector3 feet) => MathF.Abs(feet.Y - door.Hole.Bottom) < 1 && MathF.Abs(feet.X - door.Middle.X) < (door.Wall.AlongZ ? .35f : .8f) && MathF.Abs(feet.Z - door.Middle.Z) < (door.Wall.AlongZ ? .8f : .35f);

    /// <summary>A blow against a bolted door. The third one takes it off its hinges.</summary>
    internal void Batter(Door door, Vector3 from)
    {
        door.Health--;
        door.Jolt = 1;
        int side = (door.Wall.AlongZ ? door.Middle.X - from.X : door.Middle.Z - from.Z) > 0 ? 1 : -1;
        if (door.Health > 0) { Say("batter", door.Name, door.Middle); return; }
        door.Broken = true;
        door.Bolted = false;
        door.Fell = side;
        door.FellAt = Tick;
        _world.SetEnabled(door.Body, false);
        if (_acoustics.Portals.FirstOrDefault(p => p.Name == door.Name) is { } portal) portal.Open = 1;
        Gather();
        Say("burst", door.Name, door.Middle);
    }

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
        Hunter.Crushed(at);
        Sound(at, 45);
        Gather();
        if (Length((_motor.Feet - at) with { Y = 0 }) < 1.1f && _motor.Feet.Y < 1) Catch();
    }
}
