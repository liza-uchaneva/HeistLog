namespace HeistLog.Api.Controllers;

/// <summary>Shared checks for person/place picture uploads.</summary>
public static class ImageUploadRules
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    // Request-level cap a little above MaxBytes (multipart overhead), so a slightly-too-big
    // file still reaches Validate and gets the friendly message; far bigger ones get 413.
    public const long RequestLimitBytes = MaxBytes + 512 * 1024;

    /// <summary>Returns an error message, or null when the file is acceptable. Sets the lowercased extension.</summary>
    public static string? Validate(IFormFile? image, out string extension)
    {
        extension = "";
        if (image == null || image.Length == 0) return "Image file is required.";
        if (image.Length > MaxBytes) return "Image must be 5 MB or smaller.";
        extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".gif" or ".webp")) return "Unsupported image format.";
        return null;
    }
}
