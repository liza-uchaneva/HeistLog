namespace HeistLog.Infrastructure.Storage;

// Bound from "Storage:S3" (env: Storage__S3__ServiceUrl, …).
public class StorageOptions
{
    public string ServiceUrl { get; set; } = "";
    public string Bucket { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    // Public address of the bucket, e.g. https://pub-xxxx.r2.dev or http://localhost:9000/heistlog-images.
    public string PublicBaseUrl { get; set; } = "";
    // R2 uses "auto"; MinIO accepts anything (us-east-1 by convention).
    public string Region { get; set; } = "auto";
}
