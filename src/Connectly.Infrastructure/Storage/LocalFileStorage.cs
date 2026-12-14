using Connectly.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Connectly.Infrastructure.Storage;

public class StorageSettings
{
    public string RootPath { get; set; } = "uploads";   // physical folder
    public string RequestPath { get; set; } = "/media"; // public URL prefix

    /// <summary>Physical folder for files that are never served statically (chat attachments).</summary>
    public string PrivateRootPath { get; set; } = "private-uploads";
}

public class LocalFileStorage(IOptions<StorageSettings> options) : IFileStorage
{
    private readonly StorageSettings _s = options.Value;

    public async Task<string> SaveAsync(Stream content, string fileName, string folder, CancellationToken ct = default)
    {
        var safeFolder = Path.GetFileName(folder.TrimEnd('/', '\\'));          // no traversal
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var name = $"{Guid.NewGuid():N}{ext}";

        var dir = Path.Combine(Path.GetFullPath(_s.RootPath), safeFolder);
        Directory.CreateDirectory(dir);

        await using var fs = File.Create(Path.Combine(dir, name));
        await content.CopyToAsync(fs, ct);

        return $"{_s.RequestPath.TrimEnd('/')}/{safeFolder}/{name}";
    }

    public Task DeleteAsync(string relativeUrl, CancellationToken ct = default)
    {
        var relative = relativeUrl.Replace(_s.RequestPath, string.Empty).TrimStart('/');
        var root = Path.GetFullPath(_s.RootPath);
        var full = Path.GetFullPath(Path.Combine(root, relative));
        if (full.StartsWith(root, StringComparison.Ordinal) && File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    // ---------------- private storage ----------------

    public async Task<string> SavePrivateAsync(Stream content, string folder, CancellationToken ct = default)
    {
        var safeFolder = Path.GetFileName(folder.TrimEnd('/', '\\'));
        var name = Guid.NewGuid().ToString("N");   // no extension: the real name lives in the database

        var dir = Path.Combine(Path.GetFullPath(_s.PrivateRootPath), safeFolder);
        Directory.CreateDirectory(dir);

        await using var fs = File.Create(Path.Combine(dir, name));
        await content.CopyToAsync(fs, ct);

        return $"{safeFolder}/{name}";
    }

    public Stream OpenPrivateRead(string key)
    {
        var full = ResolvePrivate(key);
        if (!File.Exists(full)) throw new FileNotFoundException("Attachment file is missing.", key);
        return new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
    }

    public Task DeletePrivateAsync(string key, CancellationToken ct = default)
    {
        var full = ResolvePrivate(key);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    /// <summary>Maps a key to a path and refuses anything that would leave the private root.</summary>
    private string ResolvePrivate(string key)
    {
        var root = Path.GetFullPath(_s.PrivateRootPath);
        var full = Path.GetFullPath(Path.Combine(root, key));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new FileNotFoundException("Invalid attachment key.", key);
        return full;
    }
}
