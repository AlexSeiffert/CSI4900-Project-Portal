using System.ComponentModel.DataAnnotations;

namespace API.DTOs.Request;

public class RespondToInquiry
{
    [Required]
    public bool? Accept { get; set; }
}
