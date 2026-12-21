namespace API.DTOs;

/// <summary>
/// A temporary storage URL with an optional object path for upload registration.
/// </summary>
/// <remarks>
/// Returned by profile upload and document-view endpoints. Upload responses include StoragePath, which
/// the client submits when registering the uploaded PDF; download responses contain only Url.
/// </remarks>
public record SignedUrl(string Url, string? StoragePath = null);
