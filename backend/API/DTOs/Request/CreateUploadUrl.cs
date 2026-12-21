using System.ComponentModel.DataAnnotations;
using API.Models;

namespace API.DTOs.Request;

/// <summary>
/// The kind of student profile PDF for which an upload URL is requested.
/// </summary>
/// <remarks>
/// Bound from POST /api/v1/students/me/files/upload-url to start a résumé or transcript upload to private
/// storage.
/// </remarks>
public class CreateUploadUrl
{
    [Required, EnumDataType(typeof(AttachmentKind))]
    public AttachmentKind? Kind { get; set; }
}
