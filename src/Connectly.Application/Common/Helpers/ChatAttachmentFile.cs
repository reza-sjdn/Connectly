using System.Globalization;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace Connectly.Application.Common.Helpers;

/// <summary>What was stored for an attachment (the values that go onto the message row).</summary>
public sealed record StoredAttachment(
    MessageKind Kind, string Key, string FileName, string ContentType, long Size,
    int? Width, int? Height, int? DurationSeconds, string? Waveform = null);

/// <summary>Shared by the private-chat and group-chat "send attachment" commands.</summary>
public interface IAttachmentCommand
{
    FileUpload File { get; }
    string? Caption { get; }
    int? Width { get; }
    int? Height { get; }
    int? DurationSeconds { get; }
    /// <summary>Send an image or a song as a plain file (no preview / no player), like "Send as file" in Telegram.</summary>
    bool AsFile { get; }
    /// <summary>A voice message recorded in the browser (needs DurationSeconds; may carry a Waveform).</summary>
    bool AsVoice { get; }
    /// <summary>Voice messages only: base64 of up to 128 loudness bytes (0-255), drawn as the bars of the bubble.</summary>
    string? Waveform { get; }
    /// <summary>The message this one replies to (Telegram-style reply), or null.</summary>
    Guid? ReplyToMessageId { get; }
}

public static class ChatAttachmentFile
{
    public const long MaxBytes = 50L * 1024 * 1024;
    /// <summary>Request-size limit for the upload endpoints: the file plus a little room for the multipart envelope.</summary>
    public const long RequestLimitBytes = MaxBytes + 1024 * 1024;
    public const int MaxFileNameLength = 255;
    public const int MaxVoiceSeconds = 3600;
    public const int MaxWaveformBytes = 128;

    /// <summary>
    /// Decides what the file really is from its first bytes (and, for MP4-style audio containers, the extension).
    /// The content type sent by the browser is never trusted, so a renamed .exe or .html cannot pass as an image or song.
    /// Unknown content is simply a generic file.
    /// </summary>
    public static (MessageKind Kind, string ContentType) Classify(ReadOnlySpan<byte> h, string fileName)
    {
        // ---- images ----
        if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return (MessageKind.Image, "image/jpeg");
        if (h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            return (MessageKind.Image, "image/png");
        if (h.Length >= 6 && h[0] == 'G' && h[1] == 'I' && h[2] == 'F' && h[3] == '8' && (h[4] == '7' || h[4] == '9') && h[5] == 'a')
            return (MessageKind.Image, "image/gif");
        if (h.Length >= 12 && Ascii(h, 0, "RIFF") && Ascii(h, 8, "WEBP")) return (MessageKind.Image, "image/webp");

        // ---- audio ----
        if (h.Length >= 3 && Ascii(h, 0, "ID3")) return (MessageKind.Audio, "audio/mpeg");                 // MP3 with ID3 tag
        if (h.Length >= 2 && h[0] == 0xFF && (h[1] & 0xE0) == 0xE0)
        {
            if ((h[1] & 0xF6) == 0xF0) return (MessageKind.Audio, "audio/aac");                            // AAC (ADTS)
            if (((h[1] >> 1) & 0x03) != 0) return (MessageKind.Audio, "audio/mpeg");                       // MP3 frame
        }
        if (h.Length >= 4 && Ascii(h, 0, "OggS")) return (MessageKind.Audio, "audio/ogg");               // Ogg Vorbis / Opus
        if (h.Length >= 4 && Ascii(h, 0, "fLaC")) return (MessageKind.Audio, "audio/flac");
        if (h.Length >= 12 && Ascii(h, 0, "RIFF") && Ascii(h, 8, "WAVE")) return (MessageKind.Audio, "audio/wav");
        if (h.Length >= 12 && Ascii(h, 4, "ftyp"))
        {
            // .m4a / .aac / .m4b share the MP4 container with video, so the extension has to break the tie.
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (ext is ".m4a" or ".m4b" or ".aac") return (MessageKind.Audio, "audio/mp4");
            if (Ascii(h, 8, "qt  ")) return (MessageKind.Video, "video/quicktime");   // .mov
            return (MessageKind.Video, "video/mp4");                                  // .mp4 / .m4v
        }

        // ---- video ----
        if (h.Length >= 4 && h[0] == 0x1A && h[1] == 0x45 && h[2] == 0xDF && h[3] == 0xA3) return (MessageKind.Video, "video/webm");   // WebM / Matroska

        return (MessageKind.File, "application/octet-stream");
    }

    /// <summary>
    /// A browser recording is audio-only WebM (Chrome, Edge), Ogg Opus (Firefox) or MP4/AAC (Safari). WebM and MP4 share
    /// their container with video, so <see cref="Classify"/> calls them video; for a voice message they are audio.
    /// Returns null when the bytes are not a recognised audio recording (an image, an .exe, ... can never become a voice message).
    /// </summary>
    public static (string ContentType, string Extension)? ClassifyVoice(ReadOnlySpan<byte> h, string fileName)
    {
        var (kind, contentType) = Classify(h, fileName);
        return (kind, contentType) switch
        {
            (MessageKind.Video, "video/webm") => ("audio/webm", ".webm"),
            (MessageKind.Video, "video/mp4") or (MessageKind.Audio, "audio/mp4") => ("audio/mp4", ".m4a"),
            (MessageKind.Audio, "audio/ogg") => ("audio/ogg", ".ogg"),
            (MessageKind.Audio, "audio/mpeg") => ("audio/mpeg", ".mp3"),
            (MessageKind.Audio, "audio/wav") => ("audio/wav", ".wav"),
            _ => null
        };
    }

    /// <summary>
    /// Removes any path, control characters, characters Windows does not allow and invisible "format" characters
    /// (such as the right-to-left override that makes "evil\u202Egnp.exe" look like "evilexe.png").
    /// </summary>
    public static string SanitizeFileName(string? raw)
    {
        var name = Path.GetFileName((raw ?? string.Empty).Replace('\\', '/'));
        var chars = name.Where(c =>
                !char.IsControl(c) &&
                char.GetUnicodeCategory(c) != UnicodeCategory.Format &&
                "\"<>|:*?".IndexOf(c) < 0)
            .ToArray();
        name = new string(chars).Trim().TrimEnd('.');
        if (name.Length == 0) return "file";

        if (name.Length > MaxFileNameLength)
        {
            var ext = Path.GetExtension(name);
            if (ext.Length > 20) ext = ext[..20];
            name = name[..(MaxFileNameLength - ext.Length)] + ext;
        }
        return name;
    }

    /// <summary>Validates the bytes, saves them to private storage and returns what to write on the message row.</summary>
    public static async Task<StoredAttachment> StoreAsync(
        IAttachmentCommand command, string folder, IFileStorage storage, CancellationToken ct)
    {
        var file = command.File;
        var fileName = SanitizeFileName(file.FileName);

        var header = new byte[16];
        var read = 0;
        while (read < header.Length)
        {
            var n = await file.Content.ReadAsync(header.AsMemory(read), ct);
            if (n == 0) break;
            read += n;
        }
        if (read == 0) throw new ValidationException([new ValidationFailure("File", "The file is empty.")]);
        if (file.Content.CanSeek) file.Content.Position = 0;
        else throw new InvalidOperationException("Upload stream must be seekable.");

        var (kind, contentType) = Classify(header.AsSpan(0, read), fileName);
        string? waveform = null;

        if (command.AsVoice)
        {
            // Checked before anything is written to disk.
            var voice = ClassifyVoice(header.AsSpan(0, read), fileName)
                ?? throw new ValidationException([new ValidationFailure("File", "This is not a valid voice recording.")]);
            (kind, contentType) = (MessageKind.Voice, voice.ContentType);
            fileName = $"voice-{DateTime.UtcNow:yyyyMMdd-HHmmss}{voice.Extension}";   // the name is ours, the extension matches the bytes
            waveform = string.IsNullOrWhiteSpace(command.Waveform) ? null : command.Waveform.Trim();
        }
        else if (command.AsFile) (kind, contentType) = (MessageKind.File, "application/octet-stream");

        var key = await storage.SavePrivateAsync(file.Content, folder, ct);

        // Pixel size / length only make sense for the kind the server decided on; ignore them otherwise.
        var hasSize = kind is MessageKind.Image or MessageKind.Video;
        return new StoredAttachment(kind, key, fileName, contentType, file.Length,
            hasSize ? command.Width : null,
            hasSize ? command.Height : null,
            kind is MessageKind.Audio or MessageKind.Video or MessageKind.Voice ? command.DurationSeconds : null,
            waveform);
    }

    private static bool Ascii(ReadOnlySpan<byte> h, int offset, string text)
    {
        if (h.Length < offset + text.Length) return false;
        for (var i = 0; i < text.Length; i++)
            if (h[offset + i] != text[i]) return false;
        return true;
    }
}

/// <summary>The same rules for both "send attachment" commands.</summary>
public abstract class AttachmentCommandValidator<T> : AbstractValidator<T> where T : IAttachmentCommand
{
    protected AttachmentCommandValidator()
    {
        RuleFor(x => x.File.Length)
            .GreaterThan(0).WithMessage("The file is empty.")
            .LessThanOrEqualTo(ChatAttachmentFile.MaxBytes).WithMessage("The file must be 50 MB or smaller.");
        RuleFor(x => x.Caption).MaximumLength(2000);
        RuleFor(x => x.Width).InclusiveBetween(1, 20000).When(x => x.Width.HasValue);
        RuleFor(x => x.Height).InclusiveBetween(1, 20000).When(x => x.Height.HasValue);
        RuleFor(x => x.DurationSeconds).InclusiveBetween(0, 86400).When(x => x.DurationSeconds.HasValue);

        // Voice messages: the browser measures the length (a live MediaRecorder file has no reliable duration in its header).
        RuleFor(x => x.DurationSeconds)
            .NotNull().WithMessage("A voice message needs its length.")
            .InclusiveBetween(1, ChatAttachmentFile.MaxVoiceSeconds).WithMessage("A voice message must be between 1 second and 1 hour long.")
            .When(x => x.AsVoice);
        RuleFor(x => x.ReplyToMessageId).NotEqual(Guid.Empty).When(x => x.ReplyToMessageId.HasValue);
        RuleFor(x => x.Waveform)
            .Must(BeValidWaveform).WithMessage("The waveform is not valid.")
            .When(x => !string.IsNullOrEmpty(x.Waveform));
    }

    private static bool BeValidWaveform(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 4 * ((ChatAttachmentFile.MaxWaveformBytes + 2) / 3)) return false;
        Span<byte> buffer = stackalloc byte[ChatAttachmentFile.MaxWaveformBytes + 3];
        return Convert.TryFromBase64String(value, buffer, out var written) && written >= 1 && written <= ChatAttachmentFile.MaxWaveformBytes;
    }
}
