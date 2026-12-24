using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class SaveTests
{
    private static JsonObject Profile(int score) => new() { ["score"] = score };

    [Fact]
    public void MemoryBridgePreservesBothGenerationsAndCopiesCallerData()
    {
        var store = new SaveStore(1);
        Assert.Null(store.Load("p1"));
        Assert.Null(store.Export("p1"));
        var data = Profile(5);
        store.Save("p1", data);
        data["score"] = 9;
        store.Save("p1", data);
        data.Clear();
        var image = store.Export("p1")!;
        // Change a single digit while keeping the JSON well-formed. Only the checksum can detect it.
        int digit = image.Current!.AsSpan(SHA256.HashSizeInBytes).LastIndexOf((byte)'9');
        Assert.True(digit >= 0);
        image.Current![SHA256.HashSizeInBytes + digit] = (byte)'8';
        Assert.Equal(9, store.Load("p1")!.Data["score"]!.GetValue<int>());

        var restarted = new SaveStore(1);
        restarted.Import("p1", image);
        image.Previous![0] ^= 1;
        Assert.Throws<InvalidOperationException>(() => restarted.Import("p1", image));
        var recovered = restarted.Load("p1")!;
        Assert.True(recovered.Recovered);
        Assert.Equal(5, recovered.Data["score"]!.GetValue<int>());
        recovered.Data.Clear();
        restarted.Save("p1", Profile(10));
        Assert.False(restarted.Load("p1")!.Recovered);
        var refreshed = restarted.Export("p1")!;
        Assert.Equal(store.Export("p1")!.Previous, refreshed.Previous);
    }

    [Fact]
    public void MigrationIsOrderedAndOnlyExplicitSavingCommitsTheNewSchema()
    {
        var original = new SaveStore(1);
        original.Save("progress", Profile(42));
        var image = original.Export("progress")!;
        var next = new SaveStore(3, new Dictionary<int, Func<JsonObject, JsonObject>>
        {
            [1] = data => new() { ["xp"] = data["score"]!.GetValue<int>() },
            [2] = data => { data["level"] = data["xp"]!.GetValue<int>() / 10; return data; }
        });
        next.Import("progress", image);
        var result = next.Load("progress")!;
        Assert.Equal(1, result.StoredVersion);
        Assert.Equal(4, result.Data["level"]!.GetValue<int>());
        Assert.Equal(image.Current, next.Export("progress")!.Current);
        next.Save("progress", result.Data);
        Assert.Equal(3, next.Load("progress")!.StoredVersion);

        var older = new SaveStore(1);
        older.Import("progress", next.Export("progress")!);
        Assert.Throws<NotSupportedException>(() => older.Load("progress"));
        Assert.Throws<NotSupportedException>(() => older.Save("progress", Profile(0)));
        Assert.Equal(next.Export("progress")!.Current, older.Export("progress")!.Current);
    }

    [Fact]
    public void MissingOrFailingMigrationsLeaveTheSlotUntouched()
    {
        var old = new SaveStore(1);
        old.Save("a", Profile(20));
        var image = old.Export("a")!;
        var gap = new SaveStore(2);
        gap.Import("a", image);
        Assert.Throws<NotSupportedException>(() => gap.Load("a"));
        Assert.Throws<NotSupportedException>(() => gap.Save("a", new()));
        var broken = new SaveStore(2, new Dictionary<int, Func<JsonObject, JsonObject>>
        {
            [1] = data => { data.Clear(); throw new InvalidDataException("unknown player"); }
        });
        broken.Import("a", image);
        Assert.Throws<InvalidDataException>(() => broken.Load("a"));
        Assert.Throws<InvalidDataException>(() => broken.Save("a", new()));
        Assert.Equal(image.Current, broken.Export("a")!.Current);
        Assert.Throws<ArgumentOutOfRangeException>(() => new SaveStore(0));
    }

    [Fact]
    public void IntactNewerEnvelopeCannotFallBackToAnOlderSave()
    {
        var store = new SaveStore(1);
        store.Save("a", Profile(13));
        var good = store.Export("a")!.Current!;
        var future = Encoding.UTF8.GetBytes("""{"format":"mantis.save/2","slot":"a","version":1,"data":{}}""");
        var reader = new SaveStore(1);
        reader.Import("a", new([.. SHA256.HashData(future), .. future], good));
        Assert.Throws<NotSupportedException>(() => reader.Load("a"));
        Assert.Throws<NotSupportedException>(() => reader.Save("a", new()));
    }

    [Fact]
    public void RejectsWrongSlotAndNeverSilentlyOverwritesDamagedProfiles()
    {
        var store = new SaveStore(1);
        store.Save("first", Profile(10));
        store.Import("other", store.Export("first")!);
        store.Import("damaged", new([1, 2], [3]));
        foreach (string slot in new[] { "other", "damaged" })
        {
            Assert.Throws<InvalidDataException>(() => store.Load(slot));
            Assert.Throws<InvalidDataException>(() => store.Save(slot, new()));
        }
        Assert.Throws<InvalidDataException>(() =>
            store.Save("first", new JsonObject { ["huge"] = new string('x', SaveStore.MaxBytes) }));
        var nested = new JsonObject();
        for (int i = 0; i < 64; i++) nested = new() { ["nested"] = nested };
        Assert.Throws<InvalidOperationException>(() => store.Save("first", nested));
        Assert.Equal(10, store.Load("first")!.Data["score"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("../escape")]
    [InlineData("/etc/profile")]
    [InlineData(@"C:\save")]
    [InlineData("foo.bar")]
    [InlineData("Save")]
    [InlineData("hello world")]
    [InlineData("players-é")]
    public void UnsafeNamesNeverReachStorage(string slot)
    {
        var store = new SaveStore(1);
        Assert.Throws<ArgumentException>(() => store.Load(slot));
        Assert.Throws<ArgumentException>(() => store.Save(slot, new()));
        Assert.Throws<ArgumentException>(() => store.Import(slot, new(null, null)));
        Assert.Throws<ArgumentException>(() => store.Export(slot));
        Assert.Throws<ArgumentException>(() => store.Save(new string('x', 65), new()));
    }

    [Fact]
    public void RestartRecoversFromDamagedOrMissingPrimaryWithoutRotatingOverTheLastGoodCopy()
    {
        var folder = Directory.CreateTempSubdirectory("mantis-saves-");
        try
        {
            SaveStore Restart() => new(1, directory: folder.FullName);
            const string slot = "player-1_main";
            var writer = Restart();
            writer.Save(slot, Profile(1));
            writer.Save(slot, Profile(2));
            writer.Save(slot, Profile(3));
            Assert.Equal(3, Restart().Load(slot)!.Data["score"]!.GetValue<int>());
            var path = Directory.GetFiles(folder.FullName, "*.sav").Single();
            string backup = path + ".bak";
            byte[] intact = File.ReadAllBytes(backup);
            File.WriteAllBytes(path + ".interrupted.tmp", [0, 1, 2]);
            File.WriteAllBytes(path, [0, 1, 2]);
            var recovered = Restart().Load(slot)!;
            Assert.True(recovered.Recovered);
            Assert.Equal(2, recovered.Data["score"]!.GetValue<int>());
            Restart().Save(slot, Profile(4));
            Assert.Equal(intact, File.ReadAllBytes(backup));
            Assert.Equal(4, Restart().Load(slot)!.Data["score"]!.GetValue<int>());
            File.Delete(path);
            Assert.True(Restart().Load(slot)!.Recovered);
            Restart().Save(slot, Profile(5));
            using (var lease = File.Open(path + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Throws<IOException>(() => Restart().Save(slot, Profile(6)));
            Assert.Equal(5, Restart().Load(slot)!.Data["score"]!.GetValue<int>());
            File.WriteAllBytes(path, new byte[SaveStore.MaxBytes + 1]);
            Assert.True(Restart().Load(slot)!.Recovered);
            File.WriteAllBytes(backup, []);
            Assert.Throws<InvalidDataException>(() => Restart().Load(slot));
            Assert.Throws<InvalidDataException>(() => Restart().Save(slot, new()));
            Assert.Equal(SaveStore.MaxBytes + 1, new FileInfo(path).Length);
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public void AProfileWithoutAReadableCopyStartsEmptyAndKeepsTheDamagedFiles()
    {
        var folder = Directory.CreateTempSubdirectory("mantis-saves-");
        try
        {
            // A power cut during the first save can leave a file of zeros and no backup.
            string path = Path.Combine(folder.FullName, "mantis-hero.sav");
            File.WriteAllBytes(path, new byte[200]);
            GameProfile Start()
            {
                var profile = new GameProfile("hero", 1);
                profile.OpenFiles(folder.FullName);
                return profile;
            }
            var game = Start();
            Assert.True(game.Damaged);
            Assert.Null(game.Current);
            Assert.True(game.Save(Profile(1)));
            Assert.Equal(new byte[200], File.ReadAllBytes(path + ".damaged"));
            Assert.Equal((false, 1), (Start().Damaged, (int)Start().Current!.Data["score"]!));

            Start().Save(Profile(2));
            File.WriteAllBytes(path, [1]);
            File.WriteAllBytes(path + ".bak", [2]);
            Assert.True(Start().Damaged);
            Assert.Equal([1, 2], [.. File.ReadAllBytes(path + ".damaged"), .. File.ReadAllBytes(path + ".bak.damaged")]);
            Assert.Null(Start().Current);

            // A save of a newer version is not damaged. It stays, and an older game does not start over it.
            new SaveStore(2, new Dictionary<int, Func<JsonObject, JsonObject>> { [1] = d => d }, folder.FullName).Save("hero", Profile(3));
            byte[] newer = File.ReadAllBytes(path);
            Assert.Throws<NotSupportedException>(() => Start());
            Assert.Equal(newer, File.ReadAllBytes(path));
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public void ABrowserProfileWithoutAReadableCopyStartsEmpty()
    {
        var storage = new Dictionary<string, string> { ["mantis.profile.hero"] = "damaged!", ["mantis.profile.hero.bak"] = "AAAA" };
        var game = Browser(storage);
        Assert.True(game.Damaged);
        Assert.Null(game.Current);
        Assert.Equal("damaged!", storage["mantis.profile.hero"]);
        game.Save(Profile(1));
        game.Save(Profile(2));
        var next = Browser(storage);
        Assert.Equal((false, 2), (next.Damaged, (int)next.Current!.Data["score"]!));
        storage["mantis.profile.hero"] = "damaged!";
        Assert.Equal(1, (int)Browser(storage).Current!.Data["score"]!);
    }

    [Fact]
    public void ALargeProfileFitsIntoABrowser()
    {
        // About five million characters are all a site may store. Two plain copies of this take more.
        var storage = new Dictionary<string, string>();
        var cells = new JsonArray();
        var random = new Random(4);
        for (int i = 0; i < 90_000; i++) cells.Add(new JsonObject { ["x"] = random.Next(500), ["kind"] = "wall" });
        var game = Browser(storage);
        game.Save(new() { ["cells"] = cells, ["score"] = 1 });
        game.Save(new() { ["cells"] = cells.DeepClone(), ["score"] = 2 });
        Assert.InRange(storage.Sum(pair => pair.Key.Length + pair.Value.Length), 1, 2_000_000);
        Assert.Equal(90_000, Browser(storage).Current!.Data["cells"]!.AsArray().Count);
        // One lost character is noticed, as in a small profile.
        string whole = storage["mantis.profile.hero"];
        storage["mantis.profile.hero"] = whole[..^40];
        var older = Browser(storage).Current!;
        Assert.Equal((true, 1), (older.Recovered, (int)older.Data["score"]!));
    }

    [Fact]
    public void ABackgroundSaveNeverWaitsForTheDiskAndTheNewestOneWins()
    {
        var folder = Directory.CreateTempSubdirectory("mantis-saves-");
        try
        {
            var game = new GameProfile("hero", 1);
            Assert.False(game.SaveInBackground(Profile(1)));
            game.OpenFiles(folder.FullName);
            string path = Path.Combine(folder.FullName, "mantis-hero.sav");
            var data = Profile(1);
            for (int i = 1; i <= 50; i++)
            {
                data["score"] = i;
                Assert.True(game.SaveInBackground(data));
            }
            data["score"] = 99; // The game goes on with its own object.
            Assert.Equal(50, (int)game.Current!.Data["score"]!);
            // A save in the foreground comes after those that still wait.
            Assert.True(game.Save(Profile(51)));
            Assert.Equal(51, Stored());
            game.SaveInBackground(Profile(52));
            game.Close();
            Assert.Equal(52, Stored());

            game.OpenFiles(folder.FullName);
            using (File.Open(path + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                game.SaveInBackground(Profile(53));
                Assert.True(SpinWait.SpinUntil(() => game.SaveError is IOException, TimeSpan.FromSeconds(30)));
            }
            game.SaveInBackground(Profile(54));
            Assert.True(SpinWait.SpinUntil(() => game.SaveError == null, TimeSpan.FromSeconds(30)));
            Assert.Equal(54, Stored());

            int Stored() => (int)new SaveStore(1, directory: folder.FullName).Load("hero")!.Data["score"]!;
        }
        finally { folder.Delete(recursive: true); }
    }

    private static GameProfile Browser(Dictionary<string, string> storage)
    {
        var profile = new GameProfile("hero", 1);
        profile.OpenBrowser(key => storage.GetValueOrDefault(key), (key, value) => storage[key] = value);
        return profile;
    }
}
