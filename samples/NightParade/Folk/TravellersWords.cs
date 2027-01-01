namespace MantisProject.Folk;

internal static partial class Travellers
{
    /// <summary>What they say, by Tale: briefs/travellers-words.md. Each is one whole string, since the voices are found by it.</summary>
    internal static class Words
    {
        private static readonly Dictionary<string, string> All = new()
        {
            ["tazu.1"] = "“Do not stand in the middle,” says Tazu. “With this on my back I can stop, but I cannot start again.”",
            ["tazu.4"] = "“Salt is heavy until noon,” says Tazu. “After that it is only wet.”",
            ["tazu.2"] = "“My brother went up to the pass with the lord’s men,” says Tazu. “He was sixteen, and he had our father’s small knife in his sleeve.”",
            ["tazu.3"] = "“At the pans I buy one sack on the left and one on the right,” says Tazu. “And I never say which is better.”",
            ["tazu.5"] = "“He said that he would carry me when I was tired,” says Tazu. “So I have not been tired.”",
            ["tazu.looks"] = "“They say that the pass is open,” says Tazu. “I stood down there for a while and looked up.”",
            ["tazu.takes"] = "She turns it over once. “It was bigger,” says Tazu.",
            ["tazu.no"] = "“No,” says Tazu, before you have asked anything.",
            ["tazu.lives.1"] = "“He carries too much,” says Tazu. “I do not turn round, or he will take the other one as well.”",
            ["tazu.lives.2"] = "“Yesterday I was tired,” says Tazu.",
            ["jiro.1"] = "“We were up there for one night,” says Jiro. “It was a long one.”",
            ["jiro.2"] = "“She says that I used to be taller,” says Jiro.",
            ["jiro.3"] = "“I do not know what to call her,” says Jiro. “She ties my headband, and then she looks away.”",
            ["jiro.used"] = "“There was a man with nothing in his hands,” says Jiro. “I told her. She said, drink something.”",
            ["jiro.takes"] = "“We looked for that everywhere,” says Jiro. He holds it out to her, with the handle first.",
            ["kinu.1"] = "“That sleeve,” says Kinu. It takes her a while to look at your face.",
            ["kinu.sews"] = "“If you breathe, breathe out,” says Kinu.",
            ["kinu.mended"] = "“The thread will outlive the cloth,” says Kinu. “I only had red.”",
            ["kinu.leaves"] = "“Now you have a needle in it,” says Kinu.",
            ["kinu.2"] = "“I am thirty-four,” says Kinu. “I have stopped counting. It was always right.”",
            ["kinu.3"] = "“In Tokowa I sell needles, never mirrors,” says Kinu. “They turn them to the wall as soon as I have gone.”",
            ["kinu.4"] = "“At home nobody tears anything,” says Kinu. “I have to walk a long way for a hole.”",
            ["kinu.old"] = "“I can no longer thread the small ones,” says Kinu. “You do it. You have young eyes.”",
            ["kinu.missed"] = "One sleeve is only pinned on. Eleven pins, all the same distance apart.",
            ["count.1"] = "“Two thousand nine hundred and,” says the priest, and looks at you.",
            ["count.2"] = "“Eleven,” says the widow. “It was eleven.”",
            ["count.3"] = "“Seven,” says the priest. They turn round, both at once.",
            ["count.again"] = "“We did not hear that,” says the priest. “Four, five, six.”",
            ["quiet.1"] = "“Three thousand two hundred and six,” says Ine. “One for each day since he went out.”",
            ["quiet.2"] = "“It is always one step further,” says Ine. “So I do not have to hurry.”",
            ["quiet.3"] = "“She counts so that she thinks of him,” says Doan. “I count so that I think of nothing.”",
            ["quiet.4"] = "“Cough before you go in up there,” says Doan. “They whisper, and they are easily frightened.”",
            ["matahachi.calls"] = "“Left!” somebody calls behind you. “No, the other left!”",
            ["matahachi.1"] = "“Can you run and listen?” asks Matahachi. “Most people can do one of them.”",
            ["matahachi.ape.killed"] = "“They have killed the one on the ridge,” says Matahachi. “Ten men, and it was as big as a temple.”",
            ["matahachi.ape.bound"] = "“They have it in a chest,” says Matahachi. “Somebody sits on the lid, day and night.”",
            ["matahachi.ape.settled"] = "“Somebody has married it,” says Matahachi. “The headman wept. Three barrels.”",
            ["matahachi.mill.killed"] = "“Somebody has drunk the mill pond dry,” says Matahachi. “Standing up.”",
            ["matahachi.mill.bound"] = "“The mill pond is on paper now,” says Matahachi. “If you hold it at a slant, it drips.”",
            ["matahachi.mill.settled"] = "“At the mill they bow to the pond,” says Matahachi. “The pond bowed first.”",
            ["matahachi.none"] = "“Nothing has happened,” says Matahachi. “I run it round all the same.”",
            ["matahachi.no"] = "“You?” says Matahachi, and looks. “No. That one was taller.”",
            ["matahachi.missed"] = "“Nowhere,” says Matahachi. “I have always just been there.”",
            ["matahachi.3"] = "“At four I stop where I am,” says Matahachi. “I have a cousin who stopped at six.”",
            ["matahachi.sled"] = "“You found the sled?” asks Matahachi. “He sits in Tokowa and tells it. By now there are wolves in it.”",
            ["matahachi.behind"] = "“I will tell them that you nearly kept up!” he calls.",
            ["sakubei.1"] = "He comes towards you with his back. “I can hear you,” says Sakubei. “Go round.”",
            ["sakubei.2"] = "“Somebody has to look where we come from,” says Sakubei.",
            ["sakubei.3"] = "“Up at the steps one of us plants the same field every day,” says Sakubei. “He does not greet. He is always nearly finished.”",
            ["sakubei.turned"] = "“Not this way,” says Sakubei. His feet feel for the road behind him.",
            ["sakubei.beside.1"] = "“Now they will have to look for two,” says Sakubei, and laughs.",
            ["sakubei.beside.2"] = "“You lift your heels too much,” says Sakubei. “They notice that.”",
            ["sakubei.hoe"] = "The furrow stops halfway. The hoe has been standing there since noon.",
            ["sakubei.door"] = "All the prints lead away from this door. Not one leads to it.",
            ["oyuki.killed.1"] = "“I am going to put out the fire,” says Oyuki. “Nobody has done it.”",
            ["oyuki.killed.2"] = "“I did not put it out yesterday either,” says Oyuki.",
            ["oyuki.killed.4"] = "“Up there nobody told me when to sleep,” says Oyuki. “Now I lie awake and wait for it.”",
            ["oyuki.bound.1"] = "“Walk on this side,” says Oyuki. “No, with the paper towards me.”",
            ["oyuki.bound.2"] = "“I keep the fire small,” says Oyuki. “It would not like it if everything smelled of smoke.”",
            ["oyuki.bound.4"] = "“Is it dark in there?” asks Oyuki. “You do not have to know.”",
            ["oyuki.settled.1"] = "“One night a year,” says Oyuki. “Nobody said anything about breakfast.”",
            ["oyuki.settled.2"] = "“It does not like red beans,” says Oyuki. “It eats them because I carried them.”",
            ["oyuki.settled.4"] = "“Up there I am the small one,” says Oyuki. “I had missed that.”",
            ["oyuki.true"] = "“Step where it is trodden,” says Oyuki. “I have gone up here longer than the road has.”",
            // The second page: what is only true today. briefs/words-roads-2.md.
            ["matahachi.met.tazu"] = "“The salt goes ahead of you,” says Matahachi. “I said good day to both sacks.”",
            ["matahachi.met.jiro"] = "“There goes a boy behind the salt,” says Matahachi. “He looks at me as if I were fast.”",
            ["matahachi.met.doan"] = "“I ran past the two who count,” says Matahachi. “They have counted me as well.”",
            ["matahachi.met.kinu"] = "“The needle woman is on her way,” says Matahachi. “She looked at my sleeve, so I ran faster.”",
            ["kinu.met"] = "“The runner came by with a hole under his arm,” says Kinu. “I called, but he had already gone.”",
            ["kinu.nobody"] = "“Nobody today,” says Kinu. “I have talked to the drawers.”",
            ["sakubei.last"] = "“I am the last one,” says Sakubei. “I can see that nobody is behind me.”",
            ["sakubei.wrong"] = "“You are going where I am looking,” says Sakubei. “I would not.”",
            ["tazu.sits"] = "“I have put it down,” says Tazu. “Now I have to think of a reason to get up.”",
            ["tazu.spring"] = "“The spring used to knock,” says Tazu. “I always put the salt down when it did.”",
            ["tazu.knocks"] = "“It knocks again,” says Tazu. “I had put the salt down before I knew why.”",
            ["oyuki.hurries"] = "“I have to be up there before it gets dark,” says Oyuki. “It does not light the lamp when it is alone.”",
            ["oyuki.suma"] = "Two rice cakes, still warm. One has a maple leaf under it.",
            ["oyuki.headman"] = "The account book. She has put a blade of grass between the pages.",
            ["oyuki.den"] = "A branch of red maple. She has broken it off where nobody will miss it.",
            // The board in Momiji is seen by whoever comes through. One tells it to somebody who has not been there, once for each paper.
            ["matahachi.board"] = "“The headman has hung up a paper,” says Matahachi. “With two nails. He wants it to stay.”",
            ["tazu.board"] = "“The headman has written something up again,” says Tazu. “When he wants something, he writes small.”",
            ["kinu.board"] = "“There is a paper on the board in Momiji,” says Kinu. “Nobody stands in front of it.”",
            // Those who only pass by, see Passing.
            ["woodman.1"] = "“Forty bundles for the monks,” says Gosuke. “They are never warm, they talk too much.”",
            ["woodman.2"] = "“Uphill it is wood,” says Gosuke. “Downhill it is only a frame.”",
            ["palmer.1"] = "“This is my fourth pair of sandals,” says Yoen. “The road is still the first one.”",
            ["palmer.2"] = "“I ring so that nobody is startled by me,” says Yoen. “It startles everybody.”",
            ["goatgirl.1"] = "“She came out of the sea, with the ship,” says Hana. “She eats rope.”",
            ["goatgirl.2"] = "“I do not lead her,” says Hana. “I only hold the end.”",
            ["oilman.1"] = "“If I stumble, the whole road burns,” says Heiji. “So I do not hurry.”",
            ["oilman.2"] = "“Everybody pays for light,” says Heiji. “Nobody wants to carry it.”",
            ["midwife.1"] = "“It comes when it comes,” says Tose, “and always when it is dark.”",
            ["midwife.2"] = "“I have pulled half this coast into the world,” says Tose. “They still do not greet me.”",
            ["burner.1"] = "“Your dog does not like my coat,” says Gensuke. “It is right.”",
            ["burner.2"] = "“I set the basket before the gate,” says Gensuke. “In the morning it is empty. I do not ask.”",
            ["burner.thaw"] = "“The basket stays full now,” says Gensuke. “I carry it up all the same.”",
            ["passing.none"] = "“I have seen nobody, and you have not seen me.”",
            ["passing.ape.killed"] = "“The red litter stands in the street, and nobody has to sit in it.”",
            ["passing.ape.bound"] = "“They say the ape is in there. I will walk on the other side.”",
            ["passing.ape.settled"] = "“They say you let it go. We have put the bar on the door again.”",
            ["passing.mill.killed"] = "“The wheel goes all night again. I had forgotten how loud it is.”",
            ["passing.mill.bound"] = "“One can wash in the mill pond again. I let others go first.”",
            ["passing.mill.settled"] = "“I bow to the mill pond now when I pass. One never knows.”",
            ["passing.satori.killed"] = "“I thought of you just now, and nobody answered. That is better.”",
            ["passing.satori.bound"] = "“Does it still hear what I think, in there?”",
            ["passing.satori.settled"] = "“I think only of rice when I pass that fire. It must be tired of rice.”",
            ["passing.tengu.killed"] = "“The monks are so quiet now that one hears the leaves.”",
            ["passing.tengu.bound"] = "“The wind has turned since you were up there.”",
            ["passing.tengu.settled"] = "“One hears the monks down here. They are quarrelling about the soup.”",
            ["passing.sarugami.killed"] = "“This year nobody carries a chest to the orchard.”",
            ["passing.sarugami.bound"] = "“The apes in the orchard sit there and wait for somebody.”",
            ["passing.lord.killed"] = "“The gate in the pass is open. Nobody wants to be the first.”",
            ["passing.lord.bound"] = "“They say there is a whole castle in your scroll. Is it heavy?”",
            ["passing.roots.killed"] = "“That branch had blossom in the snow. Now it is bare.”",
            ["passing.roots.bound"] = "“Last night I dreamt of chestnuts.”",
            ["passing.roots.settled"] = "“Somebody has filled the old grave. It took forty years.”",
            ["passing.water.killed"] = "“The water in Yunomori is hot again. I put one foot in first.”",
            ["passing.water.settled"] = "“It snowed in Yunomori, and it was not cold.”",
            ["suma.missed"] = "“It is still hot,” says Granny Suma. She does not mean her own cup.",
        };
        public static string Of(string key) => All[key];
        public static bool Knows(string key) => All.ContainsKey(key);
        public static bool Has(string id) => All.ContainsKey(id + ".1");
        /// <summary>The next one of a row that has not been said, and then its last one again and again. A row is a name with .1, .2 and so on.</summary>
        public static string Next(ProjectGame w, string row)
        {
            int k = int.TryParse(w.Fact("said." + row), out int was) ? was + 1 : 1; if (!All.ContainsKey($"{row}.{k}")) k--; w.Facts["said." + row] = $"{k}"; return All[$"{row}.{k}"];
        }
        /// <summary>What somebody says at this meeting. There is one line at each.</summary>
        public static string For(ProjectGame w, string id)
        {
            if (Travellers.Of(id).Plain) return Word(w, id); if ((Today(w, id) ?? Tale.Omens.Says(w, id)) is { } news) return news; switch (id)
            {
                case "tazu":
                    if (Home(w)) return Next(w, "tazu.lives"); if (w.Fact("tazu.sack") != "") return Of("tazu.no"); if (Dead(w) && w.Fact("said.tazu.looks") == "" && w.Fact("met.tazu") != "") { w.Facts["said.tazu.looks"] = "1"; return Of("tazu.looks"); } return Next(w, "tazu");
                case "jiro": if (w.Fact("castle.knife") == "" && w.Fact("said.jiro") == "1" && w.Fact("said.jiro.used") == "") { w.Facts["said.jiro.used"] = "1"; return Of("jiro.used"); } return Next(w, "jiro");
                case "oyuki":
                    string end = w.Fact("hunt.ape") is "killed" or "bound" ? w.Fact("hunt.ape") : "settled", row = "oyuki." + end; if (w.Fact("said." + row) == "2") { w.Facts["said." + row] = "3"; return Of("oyuki.true"); } return Next(w, row);
                case "matahachi":
                    int k = int.TryParse(w.Fact("said.matahachi"), out int was) ? was + 1 : 1; w.Facts["said.matahachi"] = $"{k}"; string ape = w.Fact("hunt.ape"), mill = w.Fact("hunt.mill"); bool pond = mill is "killed" or "bound" or "settled"; if (w.Fact("said.matahachi.mill") != mill && pond && k > 2) { w.Facts["said.matahachi.mill"] = mill; return Of("matahachi.mill." + mill); }
                    if (w.Fact("sled.box") != "" && w.Fact("said.matahachi.sled") == "" && k > 1) { w.Facts["said.matahachi.sled"] = "1"; return Of("matahachi.sled"); }
                    return k == 1 ? Of("matahachi.1") : k == 2 && ape is "killed" or "bound" or "settled" && w.Fact("said.matahachi.ape") == "" ? Ape(w, ape) : k == 3 ? Of("matahachi.3") : Of("matahachi.none");
                case "doan" or "ine": return Next(w, "quiet");
                default: return Next(w, id);
            }
        }
        /// <summary>What somebody knows that is only true today. Each of these once a day at most, and never before somebody has said good day.</summary>
        private static string? Today(ProjectGame w, string id)
        {
            string? Once(string key, string now = "1") { if (w.Fact("today." + key) == now) return null; w.Facts["today." + key] = now; return Of(key); }
            bool known = w.Fact("said." + id) != "";
            if (All.TryGetValue(id + ".board", out string? board) && Tale.Town.New(w) is { } paper) { w.Facts["told.board"] = paper; Tale.Heard.Mind(w, "momiji", id switch { "tazu" => "“When he wants something, he writes small.”\nTazu, of the headman", "kinu" => "“Nobody stands in front of it.”\nKinu, of a paper on the board", _ => "“With two nails.”\nMatahachi, of a paper on the board" }); return board; }
            switch (id)
            {
                case "tazu" when !Home(w) && w.Fact("tazu.sack") == "":
                    if (Travellers.Of(w, "tazu").Sits && Travellers.Of("tazu").Breathes(w.Hour) && w.Fact("said.tazu.sits") == "") { w.Facts["said.tazu.sits"] = "1"; return Of("tazu.sits"); }
                    if (known && w.Fact("nozuchi.spout") == "runs" && w.Fact("said.tazu.knocks") == "") { w.Facts["said.tazu.knocks"] = "1"; return Of("tazu.knocks"); }
                    if (w.Fact("said.tazu") == "3" && w.Fact("nozuchi.spout") is not ("" or "runs") && w.Fact("said.tazu.spring") == "") { w.Facts["said.tazu.spring"] = "1"; return Of("tazu.spring"); } return null;
                case "matahachi": return known && Met(w, id) is { } who ? Once("matahachi.met." + (who == "ine" ? "doan" : who == "tazu" && Home(w) ? "jiro" : who)) : null;
                case "kinu": return !known || w.Fact("today.kinu") != "" ? null : (w.Facts["today.kinu"] = "1") is var _ && Met(w, id) == "matahachi" ? Of("kinu.met") : w.Hour > 11 && Met(w, id) == null ? Of("kinu.nobody") : null;
                case "sakubei":
                    var way = Travellers.Of(w, id).Ahead; if (w.Hour > 17 && Exact.Dot(w.Hunter.Ahead, way) > .5f && Once("sakubei.wrong") is { } wrong) return wrong;
                    return w.Hour > 17.9f && !All_(w) ? Once("sakubei.last") : null;
                case "oyuki": return w.Hour >= Travellers.Of(id).Hurries && !Travellers.Of(w, id).Back && w.Fact("hunt.ape") is not ("killed" or "bound") ? Once("oyuki.hurries") : null;
                default: return null;
            }
        }
        private static bool All_(ProjectGame w) => Travellers.All.Any(g => g.Id != "sakubei" && !g.Plain && Away(w, g.Id));
        private static string Ape(ProjectGame w, string end) { w.Facts["said.matahachi.ape"] = end; return Of("matahachi.ape." + end); }
        /// <summary>The boy lay under a mat when the ice had gone.</summary>
        public static bool Dead(ProjectGame w) => w.Fact("castle.end") == "thaw" && w.Fact("castle.spear") == "";
    }
}
