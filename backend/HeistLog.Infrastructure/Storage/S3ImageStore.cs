using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using HeistLog.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace HeistLog.Infrastructure.Storage;

// IImageStore over any S3-compatible service (Cloudflare R2, MinIO, Spaces, S3).
public sealed class S3ImageStore : IImageStore, IDisposable
{
    private readonly AmazonS3Client _client;
    private readonly StorageOptions _options;
    private readonly bool _https;

    public S3ImageStore(IOptions<StorageOptions> options)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.ServiceUrl) || string.IsNullOrWhiteSpace(_options.Bucket))
            throw new InvalidOperationException("Storage:S3:ServiceUrl and Storage:S3:Bucket must be configured.");
        _https = _options.ServiceUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        _client = new AmazonS3Client(
            new BasicAWSCredentials(_options.AccessKey, _options.SecretKey),
            new AmazonS3Config
            {
                ServiceURL = _options.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = _options.Region,
                // R2 rejects the checksums newer SDKs send by default.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            });
    }

    public async Task SaveAsync(string key, Stream content, string contentType, CancellationToken ct = default)
    {
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _options.Bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            // Keys never repeat (each upload gets a new name), so caches may keep them forever.
            Headers = { CacheControl = "public, max-age=31536000, immutable" },
            DisablePayloadSigning = _https,
            AutoCloseStream = false,
        }, ct);
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _client.DeleteObjectAsync(new DeleteObjectRequest { BucketName = _options.Bucket, Key = key }, ct);
    }

    public async Task DeletePrefixAsync(string prefix, CancellationToken ct = default)
    {
        string? token = null;
        do
        {
            var page = await _client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = _options.Bucket,
                Prefix = prefix,
                ContinuationToken = token,
            }, ct);
            var keys = page.S3Objects?.Select(o => new KeyVersion { Key = o.Key }).ToList() ?? [];
            if (keys.Count > 0)
                await _client.DeleteObjectsAsync(new DeleteObjectsRequest { BucketName = _options.Bucket, Objects = keys }, ct);
            token = page.IsTruncated == true ? page.NextContinuationToken : null;
        } while (token != null);
    }

    public string PublicUrl(string key) => $"{_options.PublicBaseUrl.TrimEnd('/')}/{key}";

    public void Dispose() => _client.Dispose();
}
