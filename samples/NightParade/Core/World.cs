using System.Numerics;
using System.Text.Json.Nodes;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The open island: hours, places, people, contracts, and what the world remembers.</summary>
public sealed partial class ProjectGame
{
    /// <summary>What the world remembers, by name. All of it is saved.</summary>
    internal readonly SortedDictionary<string, string> Facts = new(StringComparer.Ordinal);
    internal string Fact(string name) => Facts.GetValueOrDefault(name, "");
    /// <summary>The time of day in hours. An hour lasts two and a half minutes.</summary>
    internal float Hour = 22.2f;
    /// <summary>How many great hunts have ended. Each moves the season of the whole island on by one.</summary>
    internal int Season => Skies.Year.Now(this);
    /// <summary>What the sky does. Skies decides.</summary>
    internal string Weather = "clear";
    internal Hunt? Running { get; private set; }
    /// <summary>The place where the hunter is, or null between two of them.</summary>
    internal Place? Here { get; private set; }
    internal Handle? Offer { get; private set; }
    /// <summary>Who walks behind you on the mill road.</summary>
    internal readonly Yokai.Walker Walker = new();
    /// <summary>The monk by the road below the ridge.</summary>
    internal readonly Yokai.Mikoshi Mikoshi = new();
    /// <summary>Who washes beans beside the road to the mill.</summary>
    internal readonly Yokai.Beans Beans = new();
    /// <summary>The last place that was new, and when. Only the words on the picture look at it.</summary>
    internal Place? Arrived { get; private set; }
    internal long ArrivedAt { get; private set; }
    /// <summary>Whether something kneels and waits for its ending.</summary>
    internal bool Choosing => Chapter == Chapter.Judge && Since > 90 || Running?.Asks(this) == true || Sites.All.Asks(this);
    internal Soul[] Souls = [];
    private IEnumerator<Func<bool>>? _story;
    private int _stage, _left;

    private void Remember(JsonObject? saved)
    {
        Facts.Clear();
        if (saved?["facts"] is JsonObject facts) foreach (var (name, value) in facts) Facts[name] = (string)value!;
        Hour = (float)((double?)saved?["hour"] ?? 22.2);
        (Running, _story, Here, Offer, Arrived) = (null, null, null, null, null);
        Souls = Soul.All();
    }
    private JsonObject Remembered() { var all = new JsonObject(); foreach (var (name, value) in Facts) all[name] = value; return all; }

    /// <summary>For the players of whole games: which ending this one chooses by its character, three times out of four. None chooses by chance.</summary>
    internal Verdict Leans;
    internal Verdict Wishes(Mantis.Core.SeededRandom random) { var any = (Verdict)(1 + (int)(random.Value() * 2.999f)); return Leans != Verdict.None && random.Chance(.75f) ? Leans : any; }

    /// <summary>The foe that everybody watches: the closest one that means harm.</summary>
    private void Choose() => Rival = Foes.Where(f => f.Here && (f.Hostile || f == Ape && Chapter is not Chapter.Free)).MinBy(f => Far(f.Feet, Hunter.Feet));

    private JsonObject Spot() => Spot(Coast.Skiff.Of(this).Aboard ? Coast.Skiff.Landing : Coast.Mine.Of(this).Aboard ? Coast.Mine.Of(this).Back(this) : Coast.Ferry.Of(this).Aboard ? Coast.Ferry.Of(this).Back : Hunter.Feet);
    private JsonObject Spot(Vector3 at) => new() { ["chapter"] = (int)Chapter.Free, ["x"] = (double)at.X, ["z"] = (double)at.Z, ["y"] = (double)at.Y, ["yaw"] = Hunter.Yaw, ["contract"] = Running?.Id };

    /// <summary>Stand somewhere on the island, and go on with the contract that was open there.</summary>
    private void Roam(JsonObject from)
    {
        Foes.Clear(); Ape.Go(Mood.Gone); Rival = null; Fire = false; Coast.Skiff.Of(this).Reset(); Coast.Knocks.Of(this).Quits(); Coast.Mine.Of(this).Reset(); Coast.Ferry.Of(this).Reset(); Dog.Rides = null; Dog.Treads = null; Hunter.Deck = null;
        double yaw = (double)from["yaw"]!;
        Hunter.Place(new((float)(double)from["x"]!, 0, (float)(double)from["z"]!), new(0, 0, -1)); Hunter.Yaw = Hunter.YawBefore = yaw;
        // On a floor, in a hut or upstairs, one comes back to that floor and not to the earth below it.
        if (from["y"] is { } high && (float)(double)high > Hunter.Feet.Y + .15f) Hunter.Feet = Hunter.FeetBefore = Hunter.Feet with { Y = Ground.Floor(Hunter.Feet with { Y = (float)(double)high + .1f }) };
        Dog.Place(Hunter.Feet + Scale(Hunter.Ahead, -2), Fact("dog.with") != "" && Fact("roads.first") != "" ? Dogs.Away : Dogs.Heel);
        if (Drill.On) Foes.Add(new Straw(this) { Feet = Ground.On(Hunter.Feet + Scale(Hunter.Ahead, Drill.Beast ? -3 : Drill.Far)) });
        if (Drill.Beast) { Foes.Add(Ape); Ape.Place(Hunter.Feet + Scale(Hunter.Ahead, Drill.Sleeps ? 6 : 9), Scale(Hunter.Ahead, -1), Drill.Sleeps ? Mood.Rest : Mood.Stalk); }
        Running = (string?)from["contract"] is { } id ? MantisProject.Hunt.Of(id) : null; _story = null;
        if (Running != null) Open(Fact("hunt." + Running.Id)); if (Lost == 2) Once("Somebody has put a second coat round you. It smells of smoke.", 240);
    }

    /// <summary>Above the valley, looking toward the town and the mountain behind it.</summary>
    private static JsonObject Ridge() { var ridge = Isle.Of("ridge").At; return new() { ["chapter"] = (int)Chapter.Free, ["x"] = (double)ridge.X, ["z"] = (double)ridge.Z, ["yaw"] = 1.75 }; }

    /// <summary>From the page of the first hunt to the ridge, where the island lies open in the first light.</summary>
    private void GoOut()
    {
        Hour = 5.9f; Verdict = Verdict.None;
        _check = Ridge();
        Set((JsonObject)_check.DeepClone());
        if (Profile.Enabled) Save();
    }

    private void Wander()
    {
        if (Since == 5 && (Staged ?? Show.Stage)?.StartsWith("guidepost:map") == true) { Unroll(); Leafed = Tale.Leaves.Map; }
        if (Since == 5 && (Staged ?? Show.Stage)?.StartsWith("read:") == true) { Unroll(); Leafed = (Staged ?? Show.Stage)![5] - '0'; if (Leafed == Tale.Leaves.Parade && (Staged ?? Show.Stage)!.Split('@')[0].Split(":new") is [_, var newest]) (Fresh, FreshTicks) = (newest is ['-', .. var id] ? id : "mill", Tale.Pages.Lifts); }
        Mountain.Hermit.Step(this);
        Sites.All.Tick(this); Skies.Year.Tick(this); Skies.Moon.Tick(this); Skies.Wonders.Tick(this); Skies.Thaw.Tick(this);
        Pass.Wolves.Step(this); Pass.Tunnel.Step(this); Blade.Truce.Step(this); Hour += 1 / 9000f; if (Hour >= 24) Hour -= 24;
        foreach (var soul in Souls) if (Far(Isle.Middle, Hunter.Feet) < 2000) soul.Tick(this);
        Island.Wayside.Tick(this); Coast.Neighbours.Of(this).Tick(this);
        Tale.Parting.Walk(this);
        Tale.Remains.Tick(this);
        Tale.Count.Tick(this);
        Tale.Tablet.Tick(this);
        Tale.Bride.Tick(this); Tale.Wake.Walk(this); Tale.Upstairs.Evening(this); Tale.WayBack.Tick(this); Homes.Kitchen.Tick(this); Homes.Three.Tick(this); Pass.Cold.Tick(this); Blade.WarmBreath.Tick(this); Blade.HalfSecond.Tick(this); Pass.Breath.Tick(this);
        Hounds.Cats.Of(this).Tick(this); Hounds.Vixen.Of(this).Tick(this); Hounds.Company.Of(this).Tick(this); Hounds.Tarn.Of(this).Tick(this); Hounds.Kuzuha.Of(this).Tick(this); Hounds.Coldfire.Of(this).Tick(this); Hounds.Whiteout.Of(this).Tick(this); Hounds.Roadside.Of(this).Tick(this); Hounds.Snowed.Of(this).Tick(this); Prints.Of(this).Tick(this); Yielding.Of(this).Tick(this);
        White.Tokowa.Tick(this);
        if (Since % 10 == 0)
        {
            var here = Isle.Places.FirstOrDefault(p => Far(p.At, Hunter.Feet) < p.Radius);
            if (here != null && here != Here && Facts.TryAdd("seen." + here.Id, "1")) { (Arrived, ArrivedAt) = (here, Tick); Cue("bell", Hunter.Eyes, .2f); }
            Here = here;
        }
        if (!Tale.Quiet.Here(this)) { Walker.Tick(this); Mikoshi.Tick(this); Beans.Tick(this); Yokai.Silk.Of(this).Tick(this); } else Tale.Quiet.Tick(this);
        Noticed?.Clear(); Offer = Reach() ?? (Rival != null || Tale.Quiet.Here(this) ? null : Walker.Offer(this));
        Follow();
        if (Since % 1800 == 1799 && Rival == null && Running == null) _check = Spot();
    }

    /// <summary>For the player that plays the whole game: everything near it that a hand could reach after a few steps. Null for people.</summary>
    internal List<Handle>? Noticed;

    /// <summary>What the hands could do now: the handle nearest to the middle of the view.</summary>
    private Handle? Reach()
    {
        Handle? best = null; float near = .8f;
        void Try(Handle h)
        {
            if (Rival != null && !h.Fights) return; var to = h.At - Hunter.Eyes; float far = Length(to); if (Noticed != null && far < 9 && h.When?.Invoke(this) != false) Noticed.Add(h);
            if (far > h.Reach || h.When?.Invoke(this) == false) return;
            float straight = Dot(Unit(to), Hunter.Sight); straight += Tale.Goals.Asks(this, h.At) ? .1f : straight > .985f ? .09f : 0; // What the mark stands on comes before what hangs beside it, unless one looks straight at that.
            if (straight > near) (best, near) = (h, straight);
        }
        foreach (var h in Everything()) Try(h);
        return best;
    }
    /// <summary>All that lies near and could be done now, also what is not in reach yet.</summary>
    internal IEnumerable<Handle> Everything()
    {
        if (Chapter != Chapter.Free) { foreach (var h in Asides.Handles()) yield return h; yield break; }
        if (Here != null) foreach (var h in Here.Plan.Handles) yield return h;
        foreach (var h in Island.Wayside.Handles(this)) yield return h;
        foreach (var h in Tale.Parting.Hands(this)) yield return h; foreach (var h in Pass.Neighbours.Handles(this)) yield return h; foreach (var h in Sites.All.Handles(this)) yield return h;
        foreach (var h in Beams.Handles(this)) yield return h; foreach (var h in Coast.Skiff.Handles(this)) yield return h; foreach (var h in Coast.Knocks.Handles(this)) yield return h; foreach (var h in Coast.Ferry.Handles(this)) yield return h;
        foreach (var h in White.Neighbours.Handles(this)) yield return h;
        foreach (var h in Tale.Evening.Left(this)) yield return h;
        foreach (var h in Tale.Remains.Handles(this)) yield return h;
        foreach (var h in Tale.Count.Handles(this)) yield return h;
        foreach (var h in Tale.Tablet.Handles(this)) yield return h;
        foreach (var h in Tale.Bride.Handles(this)) yield return h; foreach (var h in Tale.Offering.Handles(this)) yield return h; foreach (var h in Tale.Byway.Handles(this)) yield return h; foreach (var h in Yokai.Beans.Handles(this)) yield return h; foreach (var h in Yokai.Silk.Handles(this)) yield return h;
        foreach (var h in Hounds.Kuzuha.Handles(this)) yield return h; foreach (var h in Hounds.Tarn.Handles(this)) yield return h; foreach (var h in Hounds.Sling.Handles(this)) yield return h; foreach (var h in Hounds.Coldfire.Handles(this)) yield return h; foreach (var h in Hounds.Whiteout.Handles(this)) yield return h; foreach (var h in Hounds.Roadside.Handles(this)) yield return h; foreach (var h in Hounds.Shoal.Handles(this)) yield return h;
        if (Here?.Id == "momiji") { foreach (var h in Tale.Town.Handles(this)) yield return h; foreach (var h in Hounds.Cats.Handles(this)) yield return h; }
        foreach (var h in Tale.Goals.Handles(this)) yield return h;
        if (Running != null) foreach (var h in Running.Handles(this)) yield return h;
        foreach (var soul in Souls)
            if (soul.Here && Far(soul.Feet, Hunter.Feet) < 3)
                yield return new("soul." + soul.Id, soul.Feet + new Vector3(0, 1.45f, 0), "Talk to " + (soul.Name.StartsWith("The ") ? "the " + soul.Name[4..] : soul.Name), w => { w.Speak(soul.Says(w), 300); w.Facts["met." + soul.Id] = "1"; }) { Reach = 2.8f };
    }

    // ---------------------------------------------------------------- contracts

    private void Follow()
    {
        if (Running == null)
        {
            if (Since % 15 == 0 && MantisProject.Hunt.All.FirstOrDefault(h => Fact("hunt." + h.Id) == "" && Tale.Quiet.May(this, h) && h.Ready(this)) is { } next) { Running = next; string from = Fact("rest." + next.Id); Facts.Remove("rest." + next.Id); Open(from == "" ? next.Steps[0].Name : from); }
            return;
        }
        Running.Tick(this);
        // Whoever walks away from a fight has walked away. It lies down behind them and waits, and the hands are free for something else.
        if (Running == null) return; _left = Running.LetsGo && Running.Steps[_stage].Name != "signs" && Foes.Any(f => f.Here && f.Hostile) && (Far(Running.Where.At, Hunter.Feet) > Running.Where.Radius + 45 || Foes.All(f => !f.Here || Far(f.Feet, Hunter.Feet) > 75)) ? _left + 1 : 0; if (_left > 360) { _left = 0; Rest(Running.Steps[_stage].Name); return; }
        // A story goes on as long as what it waits for is already true, but not for ever in one tick.
        for (int i = 0; i < 16 && Running != null && _story != null; i++)
        {
            if (_story.Current is { } wait && !wait()) return;
            // What a story waits for can also end it, for example when somebody walks away in the middle.
            if (Running == null || _story == null) return;
            if (_story.MoveNext()) continue;
            if (Running == null) return;
            if (_stage + 1 < Running.Steps.Length) Open(Running.Steps[_stage + 1].Name); else { Running.Clear(this); Running = null; _story = null; Dog.Returns(); }
        }
    }

    protected override string Moment => "The evening before";
    protected override string Losing => "This morning would be gone";
    /// <summary>Keep the evening before the last night. Whoever has gone back to it already has it.</summary>
    internal void KeepEvening() { if (Fact("eve.kept") != "") return; Facts["eve.kept"] = "1"; _check = Spot(); Remember(); }

    /// <summary>Begin a step of the contract that runs. A fall comes back to this moment.</summary>
    internal void Open(string step)
    {
        if (Running == null) return;
        Running.Clear(this);
        _stage = Math.Max(0, Array.FindIndex(Running.Steps, s => s.Name == step));
        Facts["hunt." + Running.Id] = Running.Steps[_stage].Name;
        _story = Running.Steps[_stage].Tell(this).GetEnumerator();
        _check = Spot();
        if (Profile.Enabled && Stage == Stage.Play) Save();
    }

    /// <summary>A contract makes room for another and lies down until it is ready again. Then it goes on with this step.</summary>
    internal void Rest(string step)
    {
        if (Running == null) return;
        Facts.Remove("hunt." + Running.Id); Facts["rest." + Running.Id] = step;
        Running.Clear(this); Running = null; _story = null; Dog.Returns(); _check = Spot();
        if (Profile.Enabled) Save();
    }

    /// <summary>
    /// How often one has fallen in this contract. From the second time on the world helps, in every fight in its own way, and nobody says that it was made easier. What a foe has lost by then it has lost for good: ask <see cref="Kept"/>.
    /// </summary>
    internal int Lost => Running != null && int.TryParse(Fact("fell." + Running.Id), out int n) ? n : 0;
    /// <summary>What was left of the foe when one fell the last time, and a little of it has come back. Everything before the second fall.</summary>
    internal float Kept(float whole) => Lost >= 2 && Running != null && float.TryParse(Fact("left." + Running.Id), System.Globalization.CultureInfo.InvariantCulture, out float left) ? MathF.Min(whole, left + .06f * whole) : whole;
    private void Fell()
    {
        if (Chapter != Chapter.Free || Running == null) return; Facts["fell." + Running.Id] = (Lost + 1).ToString(); if (Rival is { Hostile: true } foe) Facts["left." + Running.Id] = foe.Health.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A contract ends. What was done stays known on the whole island.</summary>
    internal void Finish(Verdict verdict)
    {
        if (Running == null) return;
        Facts["hunt." + Running.Id] = verdict.ToString().ToLowerInvariant(); Facts.Remove("fell." + Running.Id); Facts.Remove("left." + Running.Id); if (verdict != Verdict.None) (Fresh, FreshTicks) = (Running.Id, 0);
        Running.Clear(this); Running = null; _story = null; Dog.Returns(); _check = Spot();
        if (Profile.Enabled) Save();
    }

    // ---------------------------------------------------------------- the studio

    /// <summary>Begin at a stage like those of <see cref="Show.Stage"/>, for tests that play one contract.</summary>
    internal string? Staged;
    private JsonObject? Studio()
    {
        if ((Staged ?? Show.Stage) is not { } stage) return null;
        var parts = stage.Split('@'); if (parts.Length > 1) Hour = Show.Number(parts[1]);
        // at:0,0,90@16@shore.end=hung,shore.board=1: with what has happened before.
        if (parts.Length > 2) foreach (string fact in parts[2].Split(',')) if (fact.Split('=') is [var name, var value]) Facts[name] = value;
        var words = parts[0].Split(':');
        Vector3 at; double yaw = 0; string? contract = null;
        switch (words[0])
        {
            // The street of Momiji by day, where two old men sit in the teahouse.
            case "men": at = Tale.Wake.On(11, -.4f); var shop = Tale.Parting.Of(this).Tokuji.Seat - at; yaw = Math.Atan2(-shop.X, -shop.Z); break;
            // The morning on which two old men go home.
            case "hunt" when words[1] == "roads": at = Tale.Wake.On(8, 0); var maple = Tale.Parting.Middle - at; yaw = Math.Atan2(-maple.X, -maple.Z); contract = "roads"; (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["oyuki.home"], Facts["roads.sat"]) = ("settled", "Hihi", "none", "none", "suma", "1");
                // hunt:roads:hill, snow, forty, down or end: further along the road with Tokuji.
                if (words.Length > 2) { (Facts["hunt.roads"], Facts["roads.first"], Facts["roads.lost"]) = (words[2] == "end" ? "down" : words[2], words[2] is "rain" or "marsh" or "shed" ? "genpachi" : "tokuji", words[2] is "rain" or "marsh" or "shed" ? "tokuji" : "genpachi"); (at, maple) = Tale.Parting.From(words[2]); yaw = Math.Atan2(at.X - maple.X, at.Z - maple.Z); } break;
            // hunt:bath:yard, pool, knock, fire or ice: the evening in Yunomori. Its hour is 17.6, or 6.7 for the ice.
            case "hunt" when words[1] == "bath": (at, var bath) = Tale.Evening.From(words.Length > 2 ? words[2] : "yard"); yaw = Math.Atan2(at.X - bath.X, at.Z - bath.Z); contract = "bath"; (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["hunt.mill"], Facts["hunt.night"], Facts["hunt.roads"], Facts["roads.first"], Facts["roads.lost"], Facts["roads.end"], Facts["roads.count"]) = ("settled", "Hihi", "none", "none", "settled", "none", "none", "tokuji", "genpachi", "yunomori", "more");
                if (words.Length > 2) { Facts["hunt.bath"] = words[2]; if (words[2] is "ice" or "fire") Facts["water.first"] = words.Length > 3 ? words[3] : "silent"; if (words.Length > 3 && words[3] == "cup") Facts["water.cup"] = "ice"; } break;
            // marsh:day on the dike, marsh:ranks between the armies, marsh:fight:north or south with one of them awake, marsh:gong with both gongs hung up, marsh:home after both were struck.
            case "marsh": at = Blade.Marsh.Middle + (words[1] == "road" ? new Vector3(44, 0, 0) : words[1] == "gong" ? new Vector3(-6, 0, Blade.Marsh.Behind - 2) : new Vector3(8, 0, words[1] == "fight" && words.Length > 2 && words[2] == "south" ? 1 : 0)); yaw = words[1] == "fight" ? words.Length > 2 && words[2] == "south" ? Math.PI : 0 : words[1] == "gong" ? Math.PI : Math.PI / 2;
                if (words[1] is "gong" or "home") foreach (string side in new[] { "north", "south" }) { (Facts["marsh.gong." + side], Facts["marsh.frame." + side]) = ("used", "1"); if (words[1] == "home") (Facts["marsh." + side], Facts["marsh.end"]) = ("called", "called"); } break;
            // hunt:seat:rain, calm, night, pier or light: the evening in Amagaura. Its hour is 17.8, or 19.3 for the pier and 4.9 for the light.
            case "hunt" when words[1] == "seat": string seat = words.Length > 2 ? words[2] : "rain"; (at, var fire) = Tale.Seat.From(seat); yaw = Math.Atan2(at.X - fire.X, at.Z - fire.Z); contract = "seat"; (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["hunt.mill"], Facts["hunt.night"], Facts["hunt.roads"], Facts["roads.first"], Facts["roads.lost"], Facts["roads.end"]) = ("settled", "Hihi", "none", "none", "settled", "none", "none", "genpachi", "tokuji", "amagaura");
                if (words.Length > 2) { Facts["hunt.seat"] = seat == "pier" ? "night" : seat; if (seat != "rain") Facts["coast.seat"] = words.Length > 3 ? words[3] : "sat"; if (seat is "night" or "pier" or "light") Facts["coast.clap"] = "still"; } break;
            // hunt:parade:row behind the last row of the parade, hunt:parade:in in the middle of it, side and front beside and before it. A fourth word is what one has done: asked.
            case "hunt" when words[1] == "parade": if (words.Contains("killed")) Facts["hunt.mill"] = Facts["hunt.lantern"] = "killed"; if (words.Contains("bound") || words.Contains("large") || words.Contains("ape")) Facts["hunt.mill"] = Facts["hunt.tengu"] = Facts["hunt.ape"] = "bound"; if (words.Contains("large")) Facts["round.part"] = "4"; if (words.Contains("abbot")) Facts["hunt.tengu"] = "bound"; if (words.Contains("ape")) Facts["round.part"] = "6"; if (words.Contains("owed")) Facts["studio.owed"] = "1"; if (words.Contains("wet")) Facts["hunt.parade"] = "wet"; if (words.Contains("breath")) Facts["hunt.parade"] = "breath"; if (words.Contains("taken")) Facts["gate.seal"] = "taken"; if (words.Contains("dolls")) Facts["hunt.parade"] = "dolls"; if (words.Contains("lead")) Facts["hunt.parade"] = "front"; if (words.Contains("street")) Facts["hunt.parade"] = "street"; if (words.Contains("dark")) Facts["hunt.parade"] = "dark"; if (words.Contains("light")) Facts["studio.light"] = "1"; if (words.Contains("friends")) (Facts["ground"], Facts["hunt.mill"], Facts["otama"], Facts["seal.given"]) = ("1", "settled", "told", "board"); if (words[2..].Contains("gate") || words.Contains("place")) Facts["hunt.parade"] = "gate"; if (words.Contains("coat")) Facts["dolls.coat"] = "hand"; if (words.Contains("towel")) Facts["water.towel"] = "mine"; if (words.Contains("ladle")) Facts["coast.ladle"] = "open"; if (words.Contains("whole")) Facts["coast.ladle"] = "whole"; (at, var row) = Tale.Parade.From(words.Length > 2 ? words[2] : "row"); yaw = Math.Atan2(at.X - row.X, at.Z - row.Z); contract = "parade"; (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["name"], Facts["hermit.stroke"], Facts["roads.lost"]) = (Facts.GetValueOrDefault("hunt.ape") == "bound" ? "bound" : "settled", "Hihi", "none", "none", Tale.Wake.People[0].Name, "1", "tokuji"); break;
            // tablet:taken before the headman, tablet:hung before the board, tablet:second on the next morning.
            // quiet:litter in the evening, :head who sits in it, :mine from inside, :out the children by night, :morning the day after.
            case "quiet": (at, yaw) = Tale.Quiet.Stage(this, words[1]); if (words[1] is "litter" or "head" or "mine") contract = "again"; break;
            case "tablet": at = words[1] == "taken" ? Tale.Wake.On(36.3f, -1.3f) : Tale.Wake.On(13.3f, 3.0f); var read = (words[1] == "taken" ? Tale.Town.Head : Tale.Town.Board()) - at; yaw = Math.Atan2(-read.X, -read.Z); (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["hunt.mill"], Facts["otama"], Facts["gate.seal"]) = ("settled", "Hihi", "none", "none", "settled", "named", "taken");
                if (words[1] != "taken") (Facts["seal.given"], Facts["seal.nights"]) = ("board", words[1] == "second" ? "1" : "0"); break;
            // left:gate, bath or shed: what is left of the man who walked alone. left:bath:torn has the torn cape, left:bath:hung has it on the cane.
            case "left": at = words[1] == "gate" ? Pass.ShutGate.On(1.0f, 9.4f) : words[1] == "bath" ? Pass.BathYard.Stand(-5.4f, -6.7f) : Coast.Amagaura.In(2.6f, 0, 3.9f); var rest = (words[1] == "gate" ? Tale.Remains.Stood : words[1] == "bath" ? Pass.Bathers.Peg : Tale.Remains.Hung) - at; yaw = Math.Atan2(-rest.X, -rest.Z);
                (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.wake"], Facts["hunt.home"], Facts["hunt.mill"], Facts["hunt.night"], Facts["hunt.roads"], Facts["hunt.bath"], Facts["hunt.seat"], Facts["left.lies"]) = ("settled", "Hihi", "none", "none", "settled", "none", "none", "none", "none", "1");
                (Facts["roads.first"], Facts["roads.lost"]) = words[1] == "shed" ? ("tokuji", "genpachi") : ("genpachi", "tokuji"); if (words[1] == "bath") { Facts["left.cape"] = words.Length > 2 ? words[2] == "torn" ? "torn" : "hung" : "whole"; Facts["left.how"] = words.Length > 2 && words[^1] == "torn" ? "torn" : "whole"; } break;
            // The first hunt from its beginning.
            case "litter": Hour = 22.2f; return null;
            case "stems": at = new(-251.4f, 0, -429.3f); break;
            case "ape": Hour = 22.2f; return Great.Ape.Stage(words[1], words.Length > 2 ? int.Parse(words[2]) : 0);
            case "place": var place = Isle.Of(words[1]); at = place.At + new Vector3(0, 0, place.Radius * 1.05f); break;
            case "at": var p = words[1].Split(','); at = new(Show.Number(p[0]), 0, Show.Number(p[1])); yaw = -Show.Number(p[2]) * Math.PI / 180; if (words.Length > 2 && words[2] == "eel") Facts["trap.eel"] = "mine"; else if (words.Length > 2) foreach (string fact in words[2].Split('+')) if (fact.Split('=') is [var name, var value]) Facts[name] = value; break;
            // room:NAME stands in a corner of a room and looks through it, room:NAME:FACTS with facts as for "at". The names are in Homestead.Named.
            case "room": var inside = Homes.Homestead.Named(words[1]); at = inside.On(inside.Room.X * .72f, inside.Rise, inside.Room.Z * .70f); var across = inside.On(-inside.Room.X * .5f, inside.Rise, -inside.Room.Z * .6f) - at; yaw = Math.Atan2(-across.X, -across.Z); if (words.Length > 2) foreach (string fact in words[2].Split('+')) if (fact.Split('=') is [var key, var worth]) Facts[key] = worth; break;
            case "hunt" when MantisProject.Hunt.Of(words[1]) is { } hunt: at = hunt.Where.At + new Vector3(0, 0, hunt.Where.Radius * .8f); contract = hunt.Id; if (hunt is Tale.Upstairs) { Facts["sandals"] = "1"; at = words.Length > 2 && words[2] != "stair" ? Homes.Loft.Middle : Tale.Wake.On(20, 0); Facts["hunt.mill"] = "settled"; Facts["hunt.wake"] = Facts["hunt.home"] = "none"; Facts["hunt.ape"] = "bound"; } if (hunt is Yokai.Otama && words is [_, _, "morning"]) { Facts["otama.face"] = "1"; Facts["trap.eel"] = "mine"; } if (hunt is Yokai.Otama && words.Length > 3) { at = Homes.Loft.Pillow with { Y = Homes.Loft.Middle.Y }; var out_ = Homes.Loft.Window - at; yaw = Math.Atan2(-out_.X, -out_.Z); } if (hunt is Pass.ColdWater && words is [_, _, "after", ..]) { (Facts["water.end"], Facts["water.name"], Facts["water.sign.comb"]) = (words.Length > 3 ? words[3] : "settled", "tsurara", "1"); at = Pass.BathYard.Stand(-2.6f, -4.9f); var to = Pass.BathYard.Stand(-6, -9) - at; yaw = Math.Atan2(-to.X, -to.Z); } if (hunt is Tale.Basket) { at = Tale.Basket.Starts; (Facts["hunt.wake"], Facts["hunt.home"]) = ("none", "none"); } if (hunt is Tale.Wake or Tale.Homecoming or Tale.Basket) (Facts["hunt.ape"], Facts["ape.name"]) = ("settled", "Hihi"); if (hunt is Tale.Homecoming) Facts["hunt.wake"] = "none"; Facts["hunt." + hunt.Id] = words.Length > 2 ? words[2] : hunt.Steps[0].Name; break;
            case "foxgate": at = Isle.Of("foxgate").At + new Vector3(0, 0, 14); Facts["fox.end"] = words[1]; break;
            // skiff:lent at the end of the pier, skiff:out in the boat at the end of its rope, skiff:wet with water in it. A third word is the ladle one has: skiff:out:whole, skiff:out:open.
            case "skiff": at = Coast.Skiff.Landing; var bay = Coast.Amagaura.On(0, 0, 9) - at; yaw = Math.Atan2(-bay.X, -bay.Z); Facts["coast.boat"] = words[1]; Facts["coast.lent"] = "1"; if (words.Length > 2) Facts["coast.ladle"] = words[2]; break;
            // ferry:here at the landing in the west, ferry:far at the other one, ferry:mid on the way there, ferry:deep on the way back after dark, ferry:gone when he has stopped.
            case "ferry": bool over = words[1] == "far"; at = Coast.Ferry.Landing(over); var lake = Coast.Landings.West.On(0, 0, 30) - at; if (over) { lake = Coast.Landings.East.On(0, 0, 30) - at; Facts["ferry.at"] = "east"; } yaw = Math.Atan2(-lake.X, -lake.Z); if (words[1] == "gone") Facts["ferry"] = "gone"; Facts["ferry.stage"] = words[1]; Facts["mon"] = "20"; break;
            // hermit:door before the hut, hermit:post at the years, hermit:cut when the last is made, hermit:tidy when one comes back, hermit:pegs, hermit:rope and hermit:fire.
            case "hermit": (at, var there) = Mountain.Hermit.From(words[1]); yaw = Math.Atan2(at.X - there.X, at.Z - there.Z); if (words[1] is "cut" or "tidy") Facts["hermit.stroke"] = "1"; if (words[1] == "tidy") Facts["hermit.tidy"] = "1"; break;
            case "whiteout": at = Hounds.WhiteoutGuide.Start; yaw = Hounds.WhiteoutGuide.Yaw; Hounds.WhiteoutGuide.Facts(this, words[1]); break;
            case "coldfire": at = Hounds.ColdfireGuide.Start; yaw = Hounds.ColdfireGuide.Yaw; Hounds.ColdfireGuide.Facts(this, words[1]); break;
            case "vixen": at = Hounds.KuzuhaGuide.Start; yaw = Hounds.KuzuhaGuide.Yaw; Facts["fox"] = "met"; break;
            case "mikoshi": at = Yokai.MikoshiGuide.Start; yaw = Yokai.MikoshiGuide.Yaw; break;
            case "beans": at = Yokai.BeansGuide.Start; yaw = Yokai.BeansGuide.Yaw; break;
            // silk:met on the step of the silk house, silk:six with threads on the boot, silk:pulls, silk:torn, silk:room, silk:loft, silk:free, and silk:opened or silk:cut afterwards.
            case "silk": (at, yaw) = Yokai.Silk.Stage(this, words[1]); break;
            // prints:rain shows wet earth with the prints of several who went there, prints:dry the same without the rain.
            case "prints": (at, yaw) = PrintsPicture.Stage(this, words[1]); break;
            case "walker": at = Yokai.WalkerGuide.Start; break;
            // The way home from the pond at night, by somebody who kept the sandals and fed the otter.
            case "back": string how = words.Length > 1 ? words[1] : "settled"; at = Yokai.Walker.At(138); var home = Yokai.Walker.At(134) - at; yaw = Math.Atan2(-home.X, -home.Z); (Facts["hunt.ape"], Facts["ape.name"], Facts["hunt.mill"], Facts["hunt.wake"], Facts["hunt.home"], Facts["hunt.suzu"]) = ("bound", "Hihi", how, "none", "none", "none"); (Facts["sandals"], Facts["otter"], Facts["walker"]) = ("1", "fed", "let"); break;
            case "show": at = default; break;
            // read:LEAF opens the scroll, with a few things in it.
            case "read": at = Isle.Of("momiji").At + new Vector3(30, 0, 60); foreach (string id in new[] { "litter", "den", "ridge", "lanterns", "momiji", "mill" }) Facts["seen." + id] = "1"; (Facts["hunt.ape"], Facts["ape.name"]) = ("bound", "Hihi"); if (words[1] == "1") (Facts["mill.terms"], Facts["asked.genzo"], Facts["asked.tadasuke"], Facts["asked.kichi"], Facts["asked.gonta"]) = ("quiet", "1", "1", "1", "1");  else if (words[1] == "0") { contract = "mill"; (Facts["hunt.mill"], Facts["mill.sign.steps"], Facts["mill.sign.gift"], Facts["mill.sign.wheel"], Facts["mill.name"]) = ("signs", "1", "1", "1", "kappa"); } else if (words[1] != "1") Facts["hunt.mill"] = "settled"; break;
            case "drill": at = new(5.5f, 0, 9); yaw = .5; break;
            case var id when Sites.All.Of(id)?.Stage is { } own: (at, yaw) = own(this, words); break;
            default: throw new ArgumentException($"NIGHT_STAGE={stage} is not a stage.");
        }
        return new() { ["chapter"] = (int)Chapter.Free, ["x"] = (double)at.X, ["z"] = (double)at.Z, ["y"] = (double)at.Y, ["yaw"] = Math.Round(yaw, 4), ["contract"] = contract };
    }
}
