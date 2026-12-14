namespace Connectly.Application.Common.Interfaces;

public interface IFileStorage
{
    /// <returns>Public relative URL of the stored file, e.g. /media/posts/abc.jpg</returns>
    Task<string> SaveAsync(Stream content, string fileName, string folder, CancellationToken ct = default);
    Task DeleteAsync(string relativeUrl, CancellationToken ct = default);

    // ---- private storage: files that must NOT be reachable by URL (chat attachments) ----

    /// <returns>An opaque key such as "chat/3f2a…". It is stored in the database; the file is only readable through <see cref="OpenPrivateRead"/>.</returns>
    Task<string> SavePrivateAsync(Stream content, string folder, CancellationToken ct = default);

    /// <exception cref="FileNotFoundException">The key is unknown or the file is gone.</exception>
    Stream OpenPrivateRead(string key);

    Task DeletePrivateAsync(string key, CancellationToken ct = default);
}
