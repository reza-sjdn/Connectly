using Connectly.Application.Common.Dtos;
using Connectly.Domain.Entities.Chats.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Connectly.Api.Services;

/// <summary>Turns a stored attachment into an HTTP response, shared by private chat and group chat.</summary>
public static class AttachmentResponse
{
    /// <param name="download">
    /// true = "Save to Downloads" (Content-Disposition: attachment). Photos, songs and videos are otherwise sent inline
    /// so the client can show / play them; every other file is always sent as a download.
    /// </param>
    public static IActionResult Create(HttpResponse response, AttachmentContent file, bool download)
    {
        // The type was decided by the server when the file was uploaded (magic bytes), not by the uploader.
        response.Headers["X-Content-Type-Options"] = "nosniff";
        // Nothing in here may be shown to anyone else from a shared/browser cache; the URL itself is not a credential.
        response.Headers["Cache-Control"] = "private, no-store";
        // Even if a file were ever opened directly, it could not run script.
        response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";

        var inline = !download && file.Kind is MessageKind.Image or MessageKind.Audio or MessageKind.Video or MessageKind.Voice;
        return new FileStreamResult(file.Content, file.ContentType)
        {
            EnableRangeProcessing = true,                       // audio seeking
            FileDownloadName = inline ? null : file.FileName    // sets Content-Disposition: attachment; filename*=UTF-8''…
        };
    }
}
