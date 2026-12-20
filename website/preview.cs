// dotnet run website/preview.cs -- [port]
// Serve the actual static export. Look files up on every request so a new
// build can replace the HTML and its fingerprinted modules together.
#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.StaticFiles;

int port = args.Length == 0 ? 4173 : int.Parse(args.Single());
if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
string root = Path.Combine(Path.GetDirectoryName(Source())!, "build");
if (!File.Exists(Path.Combine(root, "index.html")))
    throw new DirectoryNotFoundException("Run bun run build in website/ before starting the preview.");

var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { WebRootPath = root, ContentRootPath = root });
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
var app = builder.Build();
var types = new FileExtensionContentTypeProvider();
types.Mappings[".wasm"] = "application/wasm";
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = types,
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-store"
});
app.Run($"http://127.0.0.1:{port}");

static string Source([CallerFilePath] string source = "") => source;
