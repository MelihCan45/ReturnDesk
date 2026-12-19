using System.Text.RegularExpressions;
using ReturnDesk.Application.Interfaces;

namespace ReturnDesk.Infrastructure.Storage;

// Saves uploaded evidence photos to a private folder on disk (not under wwwroot).
// Files get random names, so the original file name is never used as a path.
public sealed class LocalPhotoStorage : IPhotoStorage
{
    public const long MaxPhotoBytes = 5 * 1024 * 1024;

    public long MaxBytes => MaxPhotoBytes;

    private static readonly Regex NamePattern = new("^[0-9a-f]{32}\\.(jpg|png)$", RegexOptions.Compiled);
    private static readonly byte[] JpegSignature = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private readonly string _root;

    public LocalPhotoStorage(string root)
    {
        _root = Path.GetFullPath(root);
        Directory.CreateDirectory(_root);
    }

    public static bool IsValidName(string name) => NamePattern.IsMatch(name);

    public string ContentTypeFor(string name) =>
        name.EndsWith(".png", StringComparison.Ordinal) ? "image/png" : "image/jpeg";

    public async Task<string> SaveAsync(Stream content, CancellationToken ct = default)
    {
        // Read at most MaxBytes + 1 so an oversized upload is detected without loading all of it
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxPhotoBytes)
                throw new PhotoValidationException("Photo must be 5 MB or smaller.");
        }

        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
            throw new PhotoValidationException("The uploaded file is empty.");

        // Check the real file content, not the extension or Content-Type sent by the client
        var extension = StartsWith(bytes, JpegSignature) ? "jpg"
            : StartsWith(bytes, PngSignature) ? "png"
            : throw new PhotoValidationException("Only JPEG and PNG images are allowed.");

        var name = $"{Guid.NewGuid():N}.{extension}";
        await File.WriteAllBytesAsync(Path.Combine(_root, name), bytes, ct);
        return name;
    }

    public bool Exists(string name) => IsValidName(name) && File.Exists(Path.Combine(_root, name));

    public Stream? OpenRead(string name) =>
        Exists(name) ? File.OpenRead(Path.Combine(_root, name)) : null;

    private static bool StartsWith(byte[] data, byte[] signature) =>
        data.Length >= signature.Length && data.AsSpan(0, signature.Length).SequenceEqual(signature);
}
