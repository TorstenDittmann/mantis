using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

internal enum Phase { Title, Build, Feast, Free }

internal readonly record struct News(Kind Kind, string Head, string Detail, int Tick)
{
    public const int Length = 200;
}

/// <summary>
/// Build a village on a hillside in Nepal. Pick one of three pieces, find it a good place and earn marigolds, and the
/// mist gives up more of the hill. The year ends with an evening of lamps, and then the hill is yours.
/// </summary>
public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    internal const int Goal = 70;
    internal static readonly int[] Prices = [0, 10, 34];
    private const float DragStart = .022f;
    /// <summary>What the village gets once enough people live in it.</summary>
    internal static readonly (int People, Kind Gift)[] Gifts = [(6, Kind.Pagoda), (14, Kind.Stupa), (26, Kind.Pagoda)];
    /// <summary>What a village can be known for.</summary>
    internal static readonly (Kind Kind, string Name, string Feast)[] Fames =
        [(Kind.Field, "Harvest", "known for its harvest"), (Kind.Stall, "Market", "known for its market"), (Kind.Pagoda, "Temples", "known for its temples")];
    // The first hands teach one thing each. After them every seed deals its own.
    private static readonly Kind[] Opening = [Kind.House, Kind.Field, Kind.Tree, Kind.House, Kind.Tap, Kind.Field, Kind.Tree, Kind.House, Kind.Stall, Kind.Field, Kind.House, Kind.Shed,
        Kind.House, Kind.Stall, Kind.Field, Kind.Tree, Kind.House, Kind.Tap];

    private readonly List<Piece> _pieces = [];
    private readonly List<Villager> _people = [];
    private Card[] _hand = [];
    private Vector2[] _parade = [];
    private readonly List<News> _told = [];
    private Random _random = new(0);
    private Kind[] _deck = [];
    private int _drawn, _lands, _held, _turn, _phaseTick, _nextId, _hourStep, _known, _gifts;
    private float _hour, _lastHour;
    private Phase _phase;
    private Vector2? _spot;
    private Vector2 _pointer, _pressedAt, _dragged;
    private bool _over, _wasOver, _dragging, _finger, _pressed;

    public override string Title => "Pahad";
    public override bool SupportsViewSwitch => false;
    public override bool FreePointer => _raid == null;
    public override bool HearsLetters => true;
    public override bool EscapePauses => _raid != null;
    public override string ActionLabel => "Build";
    public GameProfile Profile { get; } = new("mantis-pahad", version: 1);
    /// <summary>A recorded run ends after the feast. Somebody who plays may build on.</summary>
    public override bool IsComplete => !Profile.Enabled && _raid == null && _phase == Phase.Feast && Tick - _phaseTick >= 1650;
    public override bool Succeeded => IsComplete;

    internal IReadOnlyList<Piece> Pieces => _raid?.Pieces ?? _pieces;
    internal IReadOnlyList<Villager> People => _raid?.People ?? _people;
    internal Phase Phase => _raid == null ? _phase : Phase.Free;
    internal int Since => Tick - _phaseTick;
    internal int Lands => _raid == null ? _lands : Hill.Lands;
    internal int LandTick { get => _raid == null ? field : -9999; private set; }
    /// <summary>What can be picked now: three pieces, or all of them once the year is over.</summary>
    internal IReadOnlyList<Card> Hand => _hand;
    /// <summary>The tick of the last deal, and which slots it filled.</summary>
    internal int DealTick { get; private set; }
    internal bool[] Dealt { get; private set; } = [];
    /// <summary>The hand before the last deal, and the slot that was played from it, or -1.</summary>
    internal Card[] Cleared { get; private set; } = [];
    internal int Used { get; private set; }
    /// <summary>What the village has to say, one after the other.</summary>
    internal IReadOnlyList<News> Told => _told;
    /// <summary>One bit for each find in the book.</summary>
    internal int Known => _known;
    internal int Found => int.PopCount(_known);
    internal (int People, Kind Gift)? NextGift => _gifts < Gifts.Length && _phase == Phase.Build ? Gifts[_gifts] : null;
    /// <summary>What the village is known for, an index of <see cref="Fames"/>, or -1.</summary>
    internal int Fame { get; private set; }
    /// <summary>Near the front of the procession.</summary>
    internal Vector2 Head { get; private set; }
    internal bool Choosing { get; private set; }
    internal bool BookOpen { get; private set; }
    /// <summary>The choice waits until the mist has gone.</summary>
    internal bool Asking => Choosing && Tick - LandTick > 270 && _phase == Phase.Build;
    internal bool Bare { get; private set; }
    internal int BareTick { get; private set; }
    internal (Find Find, Piece? With)? Chance { get; private set; }
    internal const int MarchStart = 150, MarchEnd = 900;
    internal IEnumerable<Kind> Coming => _phase == Phase.Build ? Enumerable.Range(_drawn, 3).Select(i => _deck[i % _deck.Length]) : [];
    /// <summary>The card in the player's hand, or -1.</summary>
    internal int Held => _held;
    internal int HeldTurn => _turn;
    internal Vector2? Spot => _spot;
    internal string? Refusal { get; private set; }
    internal (int Marigolds, string Why) Promise { get; private set; }
    internal int Marigolds => _pieces.Sum(p => p.Marigolds);
    internal int NextId => _nextId;
    internal int Souls => _pieces.Sum(p => p.People);
    internal (string Text, int Tick) Said { get; private set; }
    internal Vector2 Pointer => _pointer;
    internal bool Over => _over;
    internal bool Touch => _finger;
    internal float Hour(float blend) => _lastHour + (_hour - _lastHour) * blend;

    protected override void OnReset()
    {
        _pieces.Clear();
        _people.Clear();
        _told.Clear();
        (Cleared, Used) = ([], -1);
        _random = new(Seed);
        var rest = new List<Kind>();
        for (int i = 0; i < 12; i++)
        {
            Kind[] more = [Kind.House, Kind.Field, Kind.House, Kind.Tree, Kind.Stall, Kind.Tap, Kind.Shed, Kind.House, Kind.Field];
            _random.Shuffle(more);
            rest.AddRange(more);
        }
        _deck = [.. Opening, .. rest];
        _hand = [.. _deck[..3].Select(k => new Card(k))];
        (_known, _gifts, Fame, Choosing, BookOpen, Bare, DealTick, Dealt, _parade, Chance) = (0, 0, -1, false, false, false, -9999, [], [], null);
        (_drawn, _lands, _held, _turn, _nextId, _hourStep) = (3, 1, -1, 0, 0, 0);
        _phase = Phase.Title;
        (_phaseTick, LandTick, Said, _spot, Refusal) = (Tick, -9999, ("", -9999), null, null);
        _hour = _lastHour = 7.4f;
        (_over, _wasOver, _dragging, _finger, _pressed) = (false, false, false, false, false);
        (_raid, _raids, _typed, _wokeTick) = (null, 0, "", -9999);
        ResetCamera();
        Restore();
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _lastHour = _hour;
        RememberCamera();
        if (Dream(input)) return;
        (_wasOver, _over) = (_over, input.AbsoluteLook);
        if (_over) _pointer = new((float)input.LookX, (float)input.LookY);
        bool confirm = (input.Pressed & (PlayerButtons.Jump | PlayerButtons.Use)) != 0;

        if (_phase == Phase.Title)
        {
            if (Since > 30 && (confirm || (input.Released & PlayerButtons.Fire) != 0))
            {
                Enter(_pieces.Count > 0 && Marigolds >= Goal ? Phase.Free : Phase.Build);
                Emit(new("begun", "village"));
            }
        }
        else Play(input, confirm);

        var before = _phase;
        if (_phase == Phase.Build && Marigolds >= Goal && Tick - _pieces[^1].Tick > 110)
        {
            _held = -1;
            Enter(Phase.Feast);
            _parade = Tour();
            Emit(new("feast", "village"));
        }
        // Lamps go up one by one while it gets dark.
        if (_phase == Phase.Feast && before == Phase.Feast && Since == 330) Emit(new("lamps", "village"));
        Clock();
        bool march = _phase == Phase.Feast && Since is >= MarchStart and < MarchEnd;
        if (march) Head = Along((Since - MarchStart) * .066f - 5, 0);
        for (int i = 0; i < _people.Count; i++)
            if (march) _people[i].March(Along((Since - MarchStart) * .066f - i * 1.05f, i));
            else _people[i].Step(_random, _pieces, _phase == Phase.Feast, i, _people.Count, Tick);
        StepCamera(input);
    }

    private void Enter(Phase phase)
    {
        (_phase, _phaseTick) = (phase, Tick);
        if (phase == Phase.Free)
        {
            _hand = [.. Enum.GetValues<Kind>().Select(k => new Card(k))];
            _lands = Hill.Lands;
        }
    }

    private static readonly float[] Hours = [17.6f, 19.4f, 7.2f, 11.5f, 16.4f];

    private void Clock()
    {
        float want = _phase switch
        {
            Phase.Title => 7.4f,
            Phase.Build => 8 + 9.2f * Min(1, Marigolds / (float)Goal),
            Phase.Feast => 18.08f,
            _ => Hours[_hourStep]
        };
        // The day never runs backward on its own way to the next hour.
        float gap = want - _hour;
        if (_phase == Phase.Free && gap < -.01f) gap += 24;
        _hour += Math.Clamp(gap * .012f, -.02f, .02f);
        if (_hour >= 24) (_hour, _lastHour) = (_hour - 24, _lastHour - 24);
    }

    private void Play(PlayerCommand input, bool confirm)
    {
        if ((input.Pressed & PlayerButtons.Reload) != 0) Rotate();
        if ((input.Pressed & PlayerButtons.Prone) != 0) Undo();
        if ((input.Pressed & PlayerButtons.Interact) != 0) NextHour();
        if (Bare || BookOpen)
        {
            // Any click brings the cards back.
            if ((input.Pressed & PlayerButtons.Fire) != 0) (_pressed, _dragging, _pressedAt) = (true, false, _pointer);
            if (_pressed && Vector2.Distance(_pointer, _pressedAt) > DragStart) _dragging = true;
            if ((input.Released & PlayerButtons.Fire) != 0 && _pressed)
            {
                if (!_dragging) (Bare, BookOpen) = (false, false);
                (_pressed, _dragging) = (false, false);
            }
            (_spot, Refusal, Chance) = (null, null, null);
            return;
        }
        if (Asking)
        {
            _held = -1;
            if ((input.Released & PlayerButtons.Fire) != 0 || confirm)
                for (int i = 0; i < Fames.Length; i++)
                    if (Panel.Choice(i).Contains(_pointer)) Settle(i);
            (_spot, _pressed, _dragging) = (null, false, false);
            return;
        }
        if (_phase == Phase.Feast)
        {
            // The feast needs nothing from the player but a look around.
            if ((input.Released & PlayerButtons.Fire) != 0 && !_dragging && Since > MarchEnd + 60 && Panel.Continue.Contains(_pointer) || confirm && Since > MarchEnd + 60)
            {
                Enter(Phase.Free);
                _hourStep = 0;
                Emit(new("free", "village"));
            }
        }
        else if (confirm) Pick((_held + 1) % _hand.Length);

        if ((input.Pressed & PlayerButtons.Fire) != 0)
        {
            (_pressedAt, _dragged, _dragging, _pressed) = (_pointer, default, false, true);
            _finger = !_wasOver;
            // A finger can carry a piece straight from its card.
            if (_finger && Card(_pointer) is >= 0 and var card) Pick(card, keep: true);
        }
        if (_pressed && Vector2.Distance(_pointer, _pressedAt) > DragStart) _dragging = true;
        bool cancelled = (input.Held & PlayerButtons.Aim) != 0;
        if ((input.Pressed & PlayerButtons.Aim) != 0) _pressedAt = _pointer;
        // A right click without a drag puts the card back.
        if ((input.Released & PlayerButtons.Aim) != 0 && !_finger && _held >= 0 && Vector2.Distance(_pointer, _pressedAt) < DragStart) Pick(-1);
        if (cancelled) _pressed = false;
        if ((input.Released & PlayerButtons.Fire) != 0 && _pressed)
        {
            _pressed = false;
            if (!_dragging && Click()) { }
            else if (_held >= 0 && (!_dragging || _finger) && !Panel.Any(_pointer, _hand.Length)) Put();
            _dragging = false;
        }
        Aim();
    }

    private int Card(Vector2 at)
    {
        for (int i = 0; i < _hand.Length; i++)
            if (Panel.Card(i, _hand.Length).Contains(at)) return i;
        return -1;
    }

    /// <summary>Buttons and cards. Returns true when the click meant one of them.</summary>
    private bool Click()
    {
        if (_phase == Phase.Feast) return true;
        int card = Card(_pointer);
        if (card >= 0)
        {
            if (!_finger || card != _held) Pick(card);
            return true;
        }
        if (Panel.Undo.Contains(_pointer)) Undo();
        else if (Panel.Turn.Contains(_pointer)) Rotate();
        else if (Panel.Hour.Contains(_pointer)) NextHour();
        else if (Panel.Book.Contains(_pointer))
        {
            (BookOpen, _held) = (true, -1);
            Emit(new("picked", "book"));
        }
        else if (Panel.Eye.Contains(_pointer)) (Bare, BareTick, _held) = (true, Tick, -1);
        else return false;
        return true;
    }

    private void Pick(int card, bool keep = false)
    {
        if (card == _held && !keep) card = -1;
        if (card == _held) return;
        _held = card;
        Emit(new(card < 0 ? "dropped" : "picked", "hand"));
    }

    private void Rotate()
    {
        if (_held < 0) return;
        _turn = (_turn + 1) % 8;
        Emit(new("turned", "hand"));
    }

    private void NextHour()
    {
        if (_phase != Phase.Free) return;
        _hourStep = (_hourStep + 1) % Hours.Length;
        Emit(new("hour", "sky"));
    }

    private void Aim()
    {
        (_spot, Refusal, Chance) = (null, null, null);
        if (_held < 0 || !_over || Panel.Any(_pointer, _hand.Length) || _dragging && !_finger) return;
        // A finger hides what is under it, so the piece floats a little above.
        var (from, way) = Ray(_finger ? _pointer + new Vector2(0, .14f) : _pointer);
        if (Hill.Cast(from, way) is not { } at) return;
        _spot = at;
        Refusal = Rules.Refuse(_hand[_held].Kind, at, _lands, _pieces);
        var kind = _hand[_held].Kind;
        var (points, why) = Rules.Judge(kind, at, _pieces);
        if (Fame >= 0 && Fames[Fame].Kind == kind) points++;
        if (Refusal == null) Chance = Finds.Look(kind, at, _turn, _pieces, _known);
        if (Chance is { } chance)
        {
            // Only the first of its kind counts more.
            if ((_known >> (int)chance.Find & 1) == 0) (points, why) = (points + 1, Finds.Name(chance.Find));
        }
        Promise = (Math.Min(points, 6), why);
    }

    private void Put()
    {
        Aim();
        if (_spot is not { } at) return;
        if (Refusal != null)
        {
            Emit(new("rejected", "hand", Refusal));
            Said = (Refusal, Tick);
            return;
        }
        var kind = _hand[_held].Kind;
        var piece = Place(kind, at, _turn, Promise.Marigolds);
        Said = (Promise.Why, Tick);
        Emit(new("built", kind.ToString().ToLowerInvariant(), Promise.Why));
        if (piece is { New: true, Find: { } first }) Tell(Finds.Picture(first), "New find", $"{Finds.Name(first)}, {Found} of {Finds.Count}");
        if (piece.Ditch != null) Emit(new("flooded", $"piece-{piece.Id}"));
        if (_phase == Phase.Build)
        {
            Deal(_held);
            int lands = Marigolds >= Prices[2] ? 3 : Marigolds >= Prices[1] ? 2 : 1;
            if (lands > _lands)
            {
                (_lands, LandTick) = (lands, Tick);
                Emit(new("land", "mist"));
                if (_lands == Hill.Lands && Fame < 0) Choosing = true;
            }
            _held = -1;
        }
        Keep();
    }

    /// <summary>The used card and the plain ones make way for the next. Gold cards stay, and a gift takes the first free slot.</summary>
    private void Deal(int used)
    {
        var next = new Card[3];
        Dealt = new bool[3];
        bool gift = _gifts < Gifts.Length && Souls >= Gifts[_gifts].People;
        for (int i = 0; i < 3; i++)
        {
            if (_hand[i].Gold && i != used)
            {
                next[i] = _hand[i];
                continue;
            }
            next[i] = gift ? new(Gifts[_gifts++].Gift, true) : new(_deck[_drawn++ % _deck.Length]);
            if (gift)
            {
                Emit(new("gift", "hand", next[i].Kind.ToString().ToLowerInvariant()));
                Tell(next[i].Kind, $"{Souls} people live here", $"{Rules.Name(next[i].Kind)} is yours. The gold card waits for its place");
            }
            (gift, Dealt[i]) = (false, true);
        }
        (Cleared, Used, _hand, DealTick) = (_hand, used, next, Tick);
    }

    private void Tell(Kind kind, string head, string detail) =>
        _told.Add(new(kind, head, detail, _told.Count > 0 && _told[^1].Tick > Tick ? _told[^1].Tick + 120 : Tick + 45));

    /// <summary>Choose what the village is known for. Its piece earns more from now on, and one comes as a gift.</summary>
    private void Settle(int fame)
    {
        (Fame, Choosing) = (fame, false);
        int slot = Math.Max(0, Array.FindIndex(_hand, c => !c.Gold));
        (Cleared, Used) = (_hand, -1);
        _hand = [.. _hand];
        _hand[slot] = new(Fames[fame].Kind, true);
        (DealTick, Dealt) = (Tick, [slot == 0, slot == 1, slot == 2]);
        Tell(Fames[fame].Kind, $"A village {Fames[fame].Feast}", $"{Rules.Name(Fames[fame].Kind)} earns one marigold more from now on");
        Emit(new("settled", "village", Fames[fame].Name));
        Keep();
    }

    // The way of the lamps: from the old tree past the doors and back, as far as the evening allows.
    private Vector2[] Tour()
    {
        List<Vector2> way = [Roads.Seat];
        Piece? last = null;
        float length = 0;
        foreach (var piece in _pieces.Where(p => p.Kind is Kind.House or Kind.Pagoda or Kind.Stupa).OrderBy(p => Vector2.Distance(p.At, Hill.Heart)))
        {
            var part = Roads.Between(last, piece);
            for (int i = 1; i < part.Length; i++) length += Vector2.Distance(part[i - 1], part[i]);
            if (length > 44) break;
            way.AddRange(part);
            last = piece;
        }
        if (last != null) way.AddRange(Roads.Between(last, null));
        return [.. way];
    }

    private Vector2 Along(float distance, int index)
    {
        // Whoever has to wait for the line to move stands beside the seat.
        if (distance <= 0) return Hill.Heart + new Vector2(Sin(.25f - index * .13f), Cos(.25f - index * .13f)) * 5.1f;
        for (int i = 1; i < _parade.Length; i++)
        {
            float step = Vector2.Distance(_parade[i - 1], _parade[i]);
            if (distance <= step) return Vector2.Lerp(_parade[i - 1], _parade[i], distance / Max(step, .001f));
            distance -= step;
        }
        float a = Tau * index / Math.Max(1, _people.Count);
        return Hill.Heart + new Vector2(Sin(a), Cos(a)) * 5.4f;
    }

    private Piece Place(Kind kind, Vector2 at, int turn, int marigolds, bool old = false)
    {
        int id = _nextId++, known = _known;
        var find = Finds.Look(kind, at, turn, _pieces, _known);
        if (find is { } seen) _known |= 1 << (int)seen.Find;
        var piece = new Piece
        {
            Kind = kind, Id = id, At = at, Turn = turn, Tick = old ? Tick - 600 : Tick, Floor = Rules.Ground(at, Rules.Reach(kind)).High - .06f,
            Marigolds = marigolds, People = Rules.People(kind, id), Ditch = kind == Kind.Field ? Roads.Ditch(at) : null,
            Find = find?.Find, With = find?.With, New = known != _known, KnownBefore = known, GiftsBefore = _gifts,
            HandBefore = _hand, DrawnBefore = _drawn, LandsBefore = _lands
        };
        _pieces.Add(piece);
        Roads.Join(_pieces);
        for (int i = 0; i < piece.People; i++) _people.Add(new() { Home = piece, Seed = id * 7 + i * 3 });
        return piece;
    }

    private void Undo()
    {
        if (_phase is not (Phase.Build or Phase.Free) || _pieces.Count == 0) return;
        var last = _pieces[^1];
        _pieces.RemoveAt(_pieces.Count - 1);
        _people.RemoveAll(p => p.Home == last);
        Roads.Join(_pieces);
        // Without the last land there is nothing to be known for yet.
        if (_phase == Phase.Build && last.LandsBefore < _lands && _lands == Hill.Lands) Fame = -1;
        if (_phase == Phase.Build) (_hand, _drawn, _lands, _gifts) = (last.HandBefore, last.DrawnBefore, last.LandsBefore, last.GiftsBefore);
        _known = last.KnownBefore;
        (Choosing, DealTick) = (_phase == Phase.Build && _lands == Hill.Lands && Fame < 0, -9999);
        _told.RemoveAll(n => n.Tick + News.Length > Tick);
        _held = -1;
        Said = ("Taken back", Tick);
        Emit(new("undone", $"piece-{last.Id}"));
        Keep();
    }

    /// <summary>Keep the village on this machine. Nothing is sent anywhere.</summary>
    private void Keep()
    {
        if (!Profile.Enabled) return;
        try
        {
            Profile.Save(new()
            {
                ["pieces"] = new JsonArray([.. _pieces.Select(p => (JsonNode)new JsonArray((int)p.Kind, p.At.X, p.At.Y, p.Turn, p.Marigolds))]),
                ["drawn"] = _drawn, ["gifts"] = _gifts, ["fame"] = Fame, ["hand"] = new JsonArray([.. (_phase == Phase.Free ? _hand[..3] : _hand).Select(c => (JsonNode)((int)c.Kind + (c.Gold ? 100 : 0)))])
            });
        }
        catch (Exception)
        {
            // A full browser store or disk must not stop the game.
            Emit(new("rejected", "profile", "not-saved"));
        }
    }

    private void Restore()
    {
        if (Profile.Current?.Data is not { } data || data["pieces"] is not JsonArray saved) return;
        try
        {
            foreach (var item in saved)
            {
                var kind = (Kind)(int)item![0]!;
                if (!Enum.IsDefined(kind)) continue;
                Place(kind, new((float)item[1]!, (float)item[2]!), (int)item[3]! & 7, (int)item[4]!, old: true);
            }
            _drawn = Math.Max(3, (int)data["drawn"]!);
            _hand = [.. ((JsonArray)data["hand"]!).Select(k => new Card((Kind)Math.Clamp((int)k! % 100, 0, 7), (int)k! >= 100))];
            _gifts = Math.Clamp((int)data["gifts"]!, 0, Gifts.Length);
            Fame = Math.Clamp((int)data["fame"]!, -1, Fames.Length - 1);
            _lands = Marigolds >= Prices[2] ? 3 : Marigolds >= Prices[1] ? 2 : 1;
            Choosing = _lands == Hill.Lands && Fame < 0;
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or NullReferenceException or ArgumentException or InvalidCastException)
        {
            // A village that cannot be read starts anew.
            _pieces.Clear();
            _people.Clear();
            (_hand, _drawn, _lands, _known, _gifts, Fame) = ([.. _deck[..3].Select(k => new Card(k))], 3, 1, 0, 0, -1);
        }
    }

    private static double Q(double n) => Math.Round(n, 2);

    public override JsonObject State => new()
    {
        ["village"] = new JsonObject
        {
            ["phase"] = _phase.ToString().ToLowerInvariant(), ["marigolds"] = Marigolds, ["people"] = Souls, ["lands"] = _lands, ["finds"] = Found, ["knownFor"] = Fame < 0 ? null : Fames[Fame].Name.ToLowerInvariant(), ["pieces"] = _pieces.Count, ["hour"] = Q(_hour)
        },
        ["hand"] = new JsonObject
        {
            ["cards"] = new JsonArray([.. _hand.Select(c => (JsonNode)c.Kind.ToString().ToLowerInvariant())]), ["held"] = _held, ["turn"] = _turn,
            ["x"] = _spot is { } s ? Q(s.X) : null, ["z"] = _spot is { } t ? Q(t.Y) : null, ["refused"] = Refusal
        },
        ["pieces"] = new JsonArray([.. _pieces.Select(p => (JsonNode)new JsonObject
        {
            ["kind"] = p.Kind.ToString().ToLowerInvariant(), ["x"] = Q(p.At.X), ["z"] = Q(p.At.Y), ["marigolds"] = p.Marigolds, ["watered"] = p.Ditch != null
        })]),
        // Only while somebody dreams, so the village's own state stays as it was.
        ["dream"] = _raid is not { } raid ? null : new JsonObject
        {
            ["down"] = raid.Down, ["buildings"] = raid.Buildings, ["shots"] = raid.Shots, ["paused"] = raid.Paused, ["broken"] = raid.Wrecks.Sum(w => w.Breakable - w.Standing),
            ["at"] = new JsonArray(Q(raid.Feet.X), Q(raid.Feet.Y), Q(raid.Feet.Z)), ["facing"] = Q(raid.Yaw)
        },
        ["walkers"] = new JsonArray([.. _people.Select(p => (JsonNode)new JsonArray(Q(p.At.X), Q(p.At.Y)))])
    };

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect, TickAt(blend) / 60);
}
