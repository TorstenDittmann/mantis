#!/usr/bin/env dotnet
// How many triangles each thing has that people own, and each house of Momiji.
// Usage: dotnet run -c Release --file samples/NightParade/Art/homes/count.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using MantisProject.Homes;

void Say(string name, Action<Maker> make) { var m = new Maker(); make(m); Console.WriteLine($"{m.Triangles,8:N0} {name}"); }
foreach (var (name, make) in ((string, Action<Maker>)[])[("table", m => Things.Table(m)), ("bench", m => Things.Bench(m)), ("flask", m => Things.Flask(m)), ("cup", m => Things.Cup(m)), ("bowl", m => Things.Bowl(m, Looks.Bowl, .05f, .05f)), ("rice", m => Things.Rice(m, true)), ("bones", Things.Bones), ("bier", Things.Bier), ("cask", m => Things.Cask(m, true)), ("tub", m => Things.Tub(m, .29f, .62f)), ("jar", m => Things.Jar(m, .6f)), ("seat", Things.Seat), ("sandal", m => Things.Sandal(m, .25f)), ("bale", Things.Bale), ("firewood", m => Things.Firewood(m, 1.9f, 1.25f, .38f)), ("persimmons", m => Things.Persimmons(m, .8f, 3)), ("broom", Things.Broom), ("chest", m => Things.Chest(m, .6f, .5f, .3f)), ("tray", m => Things.Tray(m, false)), ("comb", m => Things.Hairpiece(m, .1f)), ("teakettle", Things.TeaKettle), ("lantern", m => Dress.Lantern(m, default, .13f, Looks.Pane)), ("smithy", Street.Smithy)]) Say(name, make);
foreach (Trade trade in Enum.GetValues<Trade>())
{
    var h = new Townhouse(15, [Opening.Bars, Opening.Shop, Opening.Shop, Opening.Door, Opening.Bars]) { Tall = true, Trade = trade }; var (a, b, c, d) = (new Maker(), new Maker(), new Maker(), new Maker()); h.Build(a, b, c, d); int walls = a.Triangles; Dress.House(h, a, b); h.Coarse = true; var far = new Maker(); h.Build(far, new(), c, d); Console.WriteLine($"{walls,8:N0} house, with {a.Triangles - walls:N0} of large things and {b.Triangles:N0} of small ones, {far.Triangles:N0} from afar ({trade})");
}
