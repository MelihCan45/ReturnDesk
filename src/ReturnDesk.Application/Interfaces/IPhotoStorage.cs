namespace ReturnDesk.Application.Interfaces;

// Thrown when an uploaded photo is rejected (empty, too large, wrong format)
public sealed class PhotoValidationException : Exception
{
    public PhotoValidationException(string message) : base(message) { }
}

// Abstraction for evidence photo storage. The API depends on this interface,
// so the local-disk implementation can be swapped (e.g. cloud storage, test fake)
// without changing the endpoints (Dependency Inversion).
public interface IPhotoStorage
{
    long MaxBytes { get; }

    // Validates and stores the photo; returns the generated file name
    Task<string> SaveAsync(Stream content, CancellationToken ct = default);

    bool Exists(string name);

    // Returns null if the photo does not exist or the name is invalid
    Stream? OpenRead(string name);

    string ContentTypeFor(string name);
}
