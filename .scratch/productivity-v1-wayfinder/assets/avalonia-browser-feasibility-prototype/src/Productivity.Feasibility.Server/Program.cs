using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.StaticFiles;
using Productivity.Feasibility.Server;

if (args.Length != 1)
{
    throw new InvalidOperationException("Pass the published browser wwwroot as the sole argument.");
}

var assetRoot = Path.GetFullPath(args[0]);
if (!File.Exists(Path.Combine(assetRoot, "index.html")))
{
    throw new DirectoryNotFoundException($"Published browser assets not found at {assetRoot}.");
}

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://0.0.0.0:5099");
builder.Services.AddSignalR();

var app = builder.Build();
var files = new PhysicalFileProvider(assetRoot);
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".dat"] = "application/octet-stream";

app.Use(async (context, next) =>
{
    context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
    context.Response.Headers["Cross-Origin-Embedder-Policy"] = "require-corp";
    await next();
});

app.MapGet("/probe-assets.json", () =>
{
    var assets = Directory.EnumerateFiles(assetRoot, "*", SearchOption.AllDirectories)
        .Where(path => !path.EndsWith(".br", StringComparison.OrdinalIgnoreCase))
        .Where(path => !path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        .Select(path => "/" + Path.GetRelativePath(assetRoot, path).Replace(Path.DirectorySeparatorChar, '/'))
        .Order(StringComparer.Ordinal)
        .Prepend("/")
        .ToArray();
    return Results.Json(assets);
});
app.MapHub<ProbeHub>("/probeHub");
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = files,
    ContentTypeProvider = contentTypes
});
app.MapFallback(async context => await context.Response.SendFileAsync(Path.Combine(assetRoot, "index.html")));

await app.RunAsync();
