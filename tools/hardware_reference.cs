// Collect fixed native frames, record a human decision and compare without a GPU.
// Usage: dotnet run tools/hardware_reference.cs -- {capture,import,review,compare} ...
// Run with no arguments for the full usage. See docs/hardware-references.md.
#:project Support/Mantis.Tools.csproj
#:property PublishAot=false
using Mantis.Tools;

return HardwareReference.Main(args.SkipWhile(a => a == "--").ToArray(), Console.Out, Console.Error);
