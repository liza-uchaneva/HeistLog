namespace HeistLog.Application.Interfaces;

// Where pictures live: S3-compatible object storage (Cloudflare R2 in production, MinIO locally
// and in tests). Keys look like "uploads/<gameId>/<entityId>-<8 hex><ext>".
public interface IImageStore
{
    Task SaveAsync(string key, Stream content, string contentType, CancellationToken ct = default);
    // A missing key is not an error.
    Task DeleteAsync(string key, CancellationToken ct = default);
    // Deletes every object whose key starts with prefix (e.g. a deleted game's pictures).
    Task DeletePrefixAsync(string prefix, CancellationToken ct = default);
    // The URL browsers load the picture from.
    string PublicUrl(string key);
}
