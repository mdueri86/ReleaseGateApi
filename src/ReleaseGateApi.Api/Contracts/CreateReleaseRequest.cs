using System.ComponentModel.DataAnnotations;
using ReleaseGateApi.Api.Validation;

namespace ReleaseGateApi.Api.Contracts;

public sealed class CreateReleaseRequest
{
    [Required]
    [NotWhiteSpace]
    [MaxLength(100)]
    public string? ServiceName { get; set; }

    [Required]
    [NotWhiteSpace]
    [MaxLength(50)]
    public string? Version { get; set; }

    [Required]
    [RegularExpression("^[0-9a-fA-F]{7,40}$", ErrorMessage = "CommitSha must be 7 to 40 hexadecimal characters.")]
    public string? CommitSha { get; set; }
}
