using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Tinderbox : Example
{
    protected override void Verify()
    {
        // The flame runs down the trail, the store blows up, and nothing of it moves once the wreck burns.
        var (_, frames) = Replay(963);
        Check.Equal("150:lit 363:exploded 962:burning", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        JsonNode StoreAt(int tick) => State(frames, tick)["store"]!;
        Check.That((int)StoreAt(362)["loose"]! == 0 && (int)StoreAt(362)["landings"]! == 0, StoreAt(362));
        Check.That((int)State(frames, 362)["trail"]!["sparks"]! > 30, "sparks");
        var wreck = StoreAt(963);
        Check.That((int)wreck["loose"]! > 40 && (int)wreck["standing"]! < 10 && (int)wreck["landings"]! is >= 8 and < 48, wreck);
        Check.That(!(bool)wreck["moving"]! && (bool)wreck["burning"]!, wreck);
    }
}
