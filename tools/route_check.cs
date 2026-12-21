// Record a showcase route on one device and find the first frame or pass a later revision changed.
// Usage: dotnet run tools/route_check.cs -- {record,compare} ...
// Run with no arguments for the full usage. See docs/route-checks.md.
#:project Support/Mantis.Tools.csproj
#:property PublishAot=false
using Mantis.Tools;

return RouteCheck.Main(args.SkipWhile(a => a == "--").ToArray(), Console.Out, Console.Error);
