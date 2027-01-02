using System.Numerics;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// Lines on the screen that somebody really says. A recording belongs to the exact text of its line, so whoever changes a line makes it silent until
/// it is recorded again, and no mouth ever says something else than what one reads. Art/sound/voices tells how they are made.
/// </summary>
internal static class Voices
{
    /// <summary>The family of a line: say_x and the number of its text, the same as in Art/sound/voices/script.py.</summary>
    internal static string Family(string text) { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return $"say_x{h:x8}"; }

    /// <summary>The vixen speaks with the voice of the one whose face she wears. When it is the bearer's, her line has another recording.</summary>
    internal static string Worn(ProjectGame w, string text) => Hounds.Coldfire.Of(w).Says(text) && Hounds.Coldfire.Face(w) == "jinbei" ? "jinbei: " + text : Passer(w, text) is { } id ? id + ": " + text : text;
    /// <summary>What the people on the roads know of the hunter is said by whoever is met first. Each of the six has it in their own voice.</summary>
    private static string? Passer(ProjectGame w, string text) { if (!text.StartsWith('“') || !text.EndsWith('”')) return null; foreach (var a in Folk.Travellers.Out(w)) if (a.Way.Plain && a.There && a.Text == text) return a.Way.Id; return null; }

    private static readonly (string Name, string Id)[] Names = [("Oyuki", "oyuki"), ("oldest bride", "oyuki"), ("Granny Suma", "suma"), ("headman", "tadasuke"), ("Chiyo", "chiyo"), ("Otama", "otama"), ("woman with the jug", "otama"), ("Kichi", "kichi"), ("Jinbei", "jinbei"), ("smith", "genzo"), ("Tokuji", "tokuji"), ("always this hot", "tokuji"), ("Genpachi", "genpachi"), ("old man with the net", "genpachi"), ("the tea seller", "shichi"), ("says the miller", "miller")];

    /// <summary>Whose mouth it comes from. Without anybody near it is somebody close by whom one does not see.</summary>
    internal static Vector3? Mouth(ProjectGame w, string text)
    {
        // The few words that the hunter ever says aloud are in his own ears, not in front of him.
        if (text is "“Hello?”" or "“Genpachi.”" or "“Thaw.”" or "“Nobody.”" || Tale.Count.Own(text) || Great.Promise.Reads(text) || text.StartsWith('“') && text.EndsWith(",” you say.")) return null;
        if (Tale.Front.Voice(w, text) is { } late) return late;
        if (Tale.Count.Voice(w, text) is { } shutter) return shutter;
        Vector3 Head(Vector3 feet, bool sits = false) => feet + new Vector3(0, sits ? .95f : 1.45f, 0);
        string id = (w.Running is Tale.Wake ? Tale.Wake.Teller(text) : null) ?? Names.FirstOrDefault(n => text.Contains(n.Name)).Id ?? "";
        IEnumerable<(string Id, Vector3 At)> people = w.Souls.Where(s => s.Here).Select(s => (s.Id, Head(s.Feet)));
        if (Tale.WayBack.Caller(w, text) is { } mother) return mother;
        if (w.Asides.Voice(text) is { } tree) return tree;
        if (Tale.Seat.Voice(w, text) is { } fisher) return fisher;
        if (Tale.Evening.Voice(w, text) is { } bather) return bather;
        if (Tale.Remains.Voice(w, text) is { } widow) return widow;
        if (Pass.ColdWater.Voice(w, text) is { } guest) return guest;
        if (Sites.All.Mouth(w, text) is { } shut) return shut;
        if (Yokai.PaidInLeaves.Voice(w, text) is { } round) return round;
        if (Coast.Knocks.Voice(w, text) is { } drowned) return drowned;
        if (Coast.Ferry.Voice(w, text) is { } poles) return poles;
        if (Island.Driftwood.Voice(w, text) is { } sorts) return sorts;
        if (White.TeaHut.Mouth(w, text) is { } host) return host;
        if (Pass.Castle.Mouth(w, text) is { } still) return still;
        if (Island.Graves.Voice(w, text) is { } digs) return digs;
        if (Island.Terraces.Voice(w, text) is { } plants) return plants;
        if (Island.Hushed.Voice(w, text) is { } stem) return stem;
        if (White.Neighbours.Voice(w, text) is { } ageless) return ageless;
        if (Great.Fireside.Voice(w) is { } thought) return thought;
        // The first words of the game come through the wall of the litter, from the one who carries its front corner.
        if (w.Hunter.Seated && (text.Contains("says a bearer") || text.Contains("asks somebody in front"))) return w.Hunter.Eyes + Scale(w.Hunter.Ahead, .9f) + Scale(Right(w.Hunter.Ahead), .8f) + new Vector3(0, .35f, 0);
        // She who has been with it longest stands next to it when it kneels.
        if (w.Chapter is Chapter.Judge or Chapter.Page && text.Contains("oldest bride")) return Head(Ground.On(w.Knelt + Scale(w.KneltTo, .3f) - Scale(Right(w.KneltTo), 1.9f)));
        // What speaks between the trees before one has seen it is nearer than one would like, and one learns only the direction.
        if (w.Rival == null && (text.Contains("between the trees") || text.Contains("in the dark. It does"))) { var to = w.Ape.Head - w.Hunter.Eyes; return w.Hunter.Eyes + Scale(to, MathF.Min(1, 13 / MathF.Max(1, Length(to)))); }
        if (w.Running is Tale.Basket && Tale.Basket.Of(w) is var road) { if (text.Contains("it says")) return road.Thief.Feet + new Vector3(0, .3f, 0); if (road.Girl is { } carrier) return Head(carrier.Feet, carrier.Sits) - new Vector3(0, .1f, 0); }
        if (w.Running is Tale.Wake) { var n = Tale.Wake.Of(w); people = n.Guests.Select(g => (g.Id, Head(g.Feet, g.Sits))); if (n.Chiyo is { } c) people = people.Append(("chiyo", Head(c.Feet, c.Sits))); }
        if (w.Running is Tale.Homecoming && Tale.Homecoming.Behind(w, text) is { } door) return door;
        if (w.Running is Tale.Upstairs && Tale.Upstairs.Of(w).Girl is { } girl) return Head(girl.Feet) - new Vector3(0, .25f, 0);
        if (w.Running is Tale.Homecoming) { var n = Tale.Homecoming.Of(w); people = new[] { n.Old, n.Other }.OfType<Tale.Wake.Guest>().Select(g => (g.Id, Head(g.Feet))); }
        // It calls from where the water splashes, and it is not there.
        if (text.Contains("calls the girl's voice") && w.Foes.OfType<Yokai.Kappa>().FirstOrDefault()?.Calls is { } false_) return false_ + new Vector3(0, .3f, 0);
        if (Hounds.Coldfire.Of(w).Says(text)) return Head(Hounds.Coldfire.Her, true);
        // Two small ones by day: he who counts behind you, at the height of your shoulder, and he who is no longer higher than your ankle.
        if (text.Contains("behind you. “Two hundred") || text.Contains("“Eight bowls. I have")) return w.Beans.Feet + new Vector3(0, 1.05f, 0);
        if (text.Contains("beside your foot")) return w.Mikoshi.Feet + new Vector3(0, .25f, 0);
        // The woman with the lantern on the pass, who walks ahead. She does not raise her voice, and yet it is always as if she stood five steps away.
        if (Hounds.Kuzuha.Of(w) is var ahead && ahead.Says(text)) { var to = Head(ahead.Feet) - w.Hunter.Eyes; return w.Hunter.Eyes + Scale(to, MathF.Min(1, 4.5f / MathF.Max(1, Length(to)))); }
        // The lady behind her paper, and the girls in her loft.
        if (Yokai.Silk.Of(w).Says(w, text) is { } silk) return silk;
        // The bearer who hides says it out of the cedar.
        if (text.Contains("says the tree")) return Head(Great.Asides.Stands);
        // At the pond there are two who speak, and what stands in the water says "it".
        if (w.Fact("hunt.mill") is "dusk" or "fight" && w.Foes.OfType<Yokai.Kappa>().FirstOrDefault() is { } wet) return w.Fact("hunt.mill") == "dusk" && !text.Contains("it says") && Yokai.MillersDaughter.Bride(w) is { } bride ? Head(bride) - new Vector3(0, .15f, 0) : wet.Head;
        // What Otama says in her sleep she says where her head is.
        if (w.Fact("hunt.otama") != "" && Yokai.Otama.Of(w) is var o) { if (o.Neck is { } neck && o.Goes is not Yokai.Otama.Goes.Done) return neck.Head; if (text.Contains("he reads") && o.Head is { } headman) return Head(headman.Feet); if (o.She is { } she) return Head(she.Feet); }
        if (text.Contains("beside your foot")) return w.Mikoshi.Feet + new Vector3(0, .15f, 0);
        if (w.Beans.Mood is Yokai.BeanMood.Counts or Yokai.BeanMood.Seen) return w.Beans.Feet + new Vector3(0, .4f, 0);
        if (w.Walker.Here) return Head(w.Walker.Feet) - new Vector3(0, .5f, 0);
        if (id == "" && w.Rival is { } foe) return foe is Ape ape ? ape.Head : Head(foe.Feet) - new Vector3(0, .4f, 0);
        if (w.Running is Tale.Parting || Tale.Parting.Of(w).Sit) people = people.Concat(Tale.Parting.Of(w).Men.Where(m => !m.Gone).Select(m => (m.Id, Head(m.Body.Feet, m.Body.Sits))));
        // Where two stand together the one speaks whose name follows the words. Names inside the words are only talked about.
        string told = System.Text.RegularExpressions.Regex.Replace(text, "“[^”]*”", ""); bool Named(string who) => who.Length > 1 && told.Contains(char.ToUpperInvariant(who[0]) + who[1..], StringComparison.Ordinal);
        if (id == "") id = people.Select(p => p.Id).FirstOrDefault(Named) ?? "";
        // The people of Amagaura are not among the souls of the towns.
        if ((id == "" || !people.Any(p => p.Id == id)) && Far(w.Hunter.Feet, Isle.Of("amagaura").At) < 90 && Coast.Neighbours.Of(w).All.FirstOrDefault(o => o.Here && (o.Id == id || Named(o.Id))) is { } shore) return Head(shore.Feet, shore.At?.Sits == true);
        var near = people.Where(p => id == "" || p.Id == id).OrderBy(p => Far(p.At, w.Hunter.Feet)).Take(1).ToArray(); return near.Length > 0 && Far(near[0].At, w.Hunter.Feet) < 30 ? near[0].At : null;
    }
}
