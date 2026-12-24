using Mantis.Game;

internal static class LocalBindings
{
    // Only the interactive player consults local settings. A bad or unavailable
    // file never prevents the player from launching with project defaults.
    public static CommandBindings Load(CommandGame game, string? bind, string? swap, int player = 0)
    {
        var defaults = game is PartyGame party ? party.BindingsFor(player) : game.Bindings;
        var bindings = defaults;
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        if (string.IsNullOrEmpty(root))
        {
            if (bind != null || swap != null) throw new IOException("No local settings directory is available.");
            return bindings;
        }
        string path = Path.Combine(root, "Mantis", "Bindings", CommandBindings.StorageKey(game.BindingId, player) + ".json");
        if (File.Exists(path) && bind != "reset")
        {
            try
            {
                if (new FileInfo(path).Length > CommandBindings.MaxLength)
                    throw new InvalidDataException("Bindings too large.");
                bindings = CommandBindings.Parse(File.ReadAllText(path), defaults);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
                or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"Using project controls. Could not read saved bindings. {ex.Message}");
            }
        }
        if (bind == null && swap == null) return bindings;
        if (bind == "reset")
        {
            if (swap != null) throw new ArgumentException("Use --bind reset by itself.");
            if (File.Exists(path)) File.Delete(path);
            return bindings;
        }

        // Resolve all changes in memory before replacing the settings in one operation.
        foreach (var (changes, exchange) in new[] { (bind, false), (swap, true) })
        {
            if (changes == null) continue;
            foreach (string change in changes.Split(','))
            {
                if (change.Split('=') is not [var from, var to])
                    throw new ArgumentException("Expected a pair of physical controls, such as Space=KeyJ.");
                if (exchange && !bindings.Map.ContainsKey(to)) throw new ArgumentException($"'{to}' has no binding.");
                bindings = bindings.Remap(from, to, exchange);
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, bindings.ToJson());
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
        return bindings;
    }
}
