using System.Text.RegularExpressions;
using System.Xml.Linq;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>
/// The xbox-pc target: the Windows x64 build with the files that Microsoft's makepkg needs to pack it for the Xbox app
/// on PC and the Microsoft Store. It uses no Xbox services. Identity values come from Partner Center through
/// MantisXboxName, MantisXboxPublisher, MantisXboxPublisherName and MantisXboxStoreId in the project file.
/// </summary>
internal sealed partial record XboxPackage(string Name, string Publisher, string PublisherName, string? StoreId, bool Placeholder,
    string Version, string DisplayName, string Icon)
{
    public const string Target = "xbox-pc";
    /// <summary>The part of the export that players get. The script stays outside, so it is not packed.</summary>
    public const string Folder = "game";
    private const string Splash = "SplashScreenImage";
    private static readonly (string Attribute, int Size)[] Logos =
        [("StoreLogo", 100), ("Square150x150Logo", 150), ("Square44x44Logo", 44), ("Square480x480Logo", 480)];

    /// <summary>Check everything before the slow publish starts.</summary>
    public static XboxPackage Read(GameProject.ShipInfo info, string projectFile)
    {
        var doc = XDocument.Load(projectFile);
        string? Property(string name) => doc.Descendants(name).Select(e => e.Value.Trim()).LastOrDefault(v => v.Length > 0);
        string? name = Property("MantisXboxName"), publisher = Property("MantisXboxPublisher"), publisherName = Property("MantisXboxPublisherName");
        string? store = Property("MantisXboxStoreId");
        bool placeholder = name == null && publisher == null && publisherName == null;
        if (!placeholder && (name == null || publisher == null || publisherName == null))
            throw new ArgumentException("Set MantisXboxName, MantisXboxPublisher and MantisXboxPublisherName together, with the values from Partner Center.");
        // Without an identity the package still installs on a developer's own PC.
        name ??= info.BundleId;
        if (!IdentityName().IsMatch(name))
            throw new ArgumentException($"MantisXboxName '{name}' needs 3 to 50 letters, digits, '.' or '-'. Without it, MantisBundleId is used.");
        if (publisher != null && !publisher.StartsWith("CN=", StringComparison.Ordinal))
            throw new ArgumentException("MantisXboxPublisher starts with CN=, as Partner Center shows it.");
        if (store != null && !StoreIdText().IsMatch(store))
            throw new ArgumentException("MantisXboxStoreId is the 12-character Store ID from Partner Center.");
        if (info.Icon == null) throw new ArgumentException($"The {Target} target needs MantisIcon, a square PNG of 512 or 1024 pixels.");
        _ = ReadIcon(info.Icon);
        return new(name, publisher ?? "CN=Example", publisherName ?? "Example", store, placeholder, Quad(info.Version), info.Name, info.Icon);
    }

    // Four parts up to 65535. The Store reserves the last one.
    private static string Quad(string version)
    {
        var parts = version.Split('-', '+')[0].Split('.').Select(uint.Parse).ToList();
        while (parts.Count < 4) parts.Add(0);
        if (parts.Any(p => p > 65535) || parts[3] != 0 || parts.All(p => p == 0))
            throw new ArgumentException($"Version '{version}' does not work for {Target}. Use up to three numbers of at most 65535, not all 0. The Store reserves the fourth.");
        return string.Join('.', parts);
    }

    /// <summary>Add the configuration and the logos to the game's folder, and the script beside it.</summary>
    public void Write(string target, string executable)
    {
        string game = Path.Combine(target, Folder);
        var icon = ReadIcon(Icon);
        const string logos = "logos";
        Directory.CreateDirectory(Path.Combine(game, logos));
        foreach (var (attribute, size) in Logos)
            File.WriteAllBytes(Path.Combine(game, logos, attribute + ".png"), AssetPrep.Png(size, size, Shrink(icon.Pixels, icon.Width, size)));
        // makepkg refuses a package without a splash screen, though the documentation calls it optional on PC.
        File.WriteAllBytes(Path.Combine(game, logos, Splash + ".png"), AssetPrep.Png(1920, 1080, SplashScreen(Shrink(icon.Pixels, icon.Width, 480), 480)));
        var config = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("Game", new XAttribute("configVersion", 1),
            new XElement("Identity", new XAttribute("Name", Name), new XAttribute("Publisher", Publisher), new XAttribute("Version", Version)),
            StoreId == null ? null : new XElement("StoreId", StoreId),
            new XElement("Resources", new XElement("Resource", new XAttribute("Language", "en-us"))),
            new XElement("ExecutableList", new XElement("Executable", new XAttribute("Name", executable),
                new XAttribute("TargetDeviceFamily", "PC"), new XAttribute("Id", "Game"))),
            new XElement("ShellVisuals", new XAttribute("DefaultDisplayName", DisplayName), new XAttribute("PublisherDisplayName", PublisherName),
                new XAttribute("Description", DisplayName), new XAttribute("BackgroundColor", "#000000"),
                Logos.Select(l => new XAttribute(l.Attribute, $@"{logos}\{l.Attribute}.png")),
                new XAttribute(Splash, $@"{logos}\{Splash}.png")),
            // wgpu_native.dll needs the Visual C++ runtime.
            new XElement("DesktopRegistration",
                new XElement("DependencyList", new XElement("KnownDependency", new XAttribute("Name", "VC14"))),
                new XElement("ProcessorArchitecture", "x64"))));
        config.Save(Path.Combine(game, "MicrosoftGame.config"));
        File.WriteAllText(Path.Combine(target, "package.cmd"), Script.ReplaceLineEndings("\r\n"));
    }

    private static Atlas ReadIcon(string path)
    {
        Atlas? icon = null;
        if (!path.EndsWith(".icns", StringComparison.OrdinalIgnoreCase))
            try
            {
                using var stream = File.OpenRead(path);
                icon = Assets.ReadPng(stream);
            }
            catch (InvalidDataException) { }
        if (icon is not { Width: 512 or 1024 } || icon.Width != icon.Height)
            throw new ArgumentException($"The {Target} target needs MantisIcon to be a square, 8-bit PNG of 512 or 1024 pixels.");
        return icon;
    }

    // The icon in the middle of a black picture of 1920 × 1080 pixels.
    private static byte[] SplashScreen(byte[] icon, int size)
    {
        const int width = 1920, height = 1080;
        var result = new byte[width * height * 4];
        for (int i = 3; i < result.Length; i += 4) result[i] = 255;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int from = (y * size + x) * 4, to = (((height - size) / 2 + y) * width + (width - size) / 2 + x) * 4;
                for (int c = 0; c < 3; c++) result[to + c] = (byte)(icon[from + c] * icon[from + 3] / 255);
            }
        return result;
    }

    /// <summary>Average the area under each target pixel, weighted by alpha so transparent edges keep their color.</summary>
    internal static byte[] Shrink(byte[] rgba, int from, int to)
    {
        var result = new byte[to * to * 4];
        double scale = (double)from / to;
        Span<double> sum = stackalloc double[3];
        for (int y = 0; y < to; y++)
            for (int x = 0; x < to; x++)
            {
                double top = y * scale, bottom = Math.Min(top + scale, from), left = x * scale, right = Math.Min(left + scale, from);
                double alpha = 0;
                sum.Clear();
                for (int v = (int)top; v < bottom; v++)
                    for (int u = (int)left; u < right; u++)
                    {
                        int at = (v * from + u) * 4;
                        double weight = (Math.Min(v + 1, bottom) - Math.Max(v, top)) * (Math.Min(u + 1, right) - Math.Max(u, left)) * rgba[at + 3];
                        alpha += weight;
                        for (int c = 0; c < 3; c++) sum[c] += weight * rgba[at + c];
                    }
                int target = (y * to + x) * 4;
                for (int c = 0; c < 3 && alpha > 0; c++) result[target + c] = (byte)Math.Clamp(Math.Round(sum[c] / alpha), 0, 255);
                result[target + 3] = (byte)Math.Clamp(Math.Round(alpha / (scale * scale)), 0, 255);
            }
        return result;
    }

    // No blocks in parentheses, because the GDK's default path contains some.
    private const string Script = """
        @echo off
        rem Pack the game folder into an .msixvc package for the Xbox app on PC and the Microsoft Store.
        rem Needs the public Microsoft Game Development Kit (GDK). Output goes to the package folder.
        setlocal
        cd /d "%~dp0"
        set "MAKEPKG=%GameDK%\bin\makepkg.exe"
        if exist "%MAKEPKG%" goto pack
        set "MAKEPKG=makepkg.exe"
        where /q makepkg.exe
        if not errorlevel 1 goto pack
        echo makepkg.exe was not found. Install the Microsoft Game Development Kit, then open a new terminal.
        exit /b 1
        :pack
        if not exist package mkdir package
        "%MAKEPKG%" genmap /f package\layout.xml /d game
        if errorlevel 1 exit /b 1
        "%MAKEPKG%" pack /f package\layout.xml /d game /pd package /pc
        if errorlevel 1 exit /b 1
        echo Install it on this PC with: wdapp install package\NAME.msixvc

        """;

    [GeneratedRegex(@"\A[A-Za-z0-9.-]{3,50}\z")]
    private static partial Regex IdentityName();

    [GeneratedRegex(@"\A[0-9B-DF-HJ-NP-TV-XZb-df-hj-np-tv-xz]{12}\z")]
    private static partial Regex StoreIdText();
}
