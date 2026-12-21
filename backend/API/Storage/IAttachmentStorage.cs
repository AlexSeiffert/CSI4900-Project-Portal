namespace API.Storage;

/// <summary>
/// Creates private file URLs using the caller's Supabase storage permissions.
/// </summary>
public interface IAttachmentStorage
{
    /// <summary>
    /// Creates a signed upload URL for a private PDF storage path.
    /// </summary>
    /// <param name="storagePath">The object path inside the private inquiry-attachments bucket.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The signed upload URL for the requested object path.</returns>
    /// <exception cref="API.Exceptions.ServiceException">Storage configuration or the caller's bearer token is missing, or storage refuses the request.</exception>
    /// <exception cref="System.Net.Http.HttpRequestException">The storage service cannot be reached.</exception>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<string> CreateUploadUrl(string storagePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a signed view URL for an object the caller may read.
    /// </summary>
    /// <param name="storagePath">The object path inside the private inquiry-attachments bucket.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The signed download URL, valid for five minutes.</returns>
    /// <exception cref="API.Exceptions.ServiceException">Storage configuration or the caller's bearer token is missing, or storage refuses the request.</exception>
    /// <exception cref="System.Net.Http.HttpRequestException">The storage service cannot be reached.</exception>
    /// <exception cref="System.OperationCanceledException">The operation is cancelled.</exception>
    Task<string> CreateDownloadUrl(string storagePath, CancellationToken cancellationToken = default);
}
