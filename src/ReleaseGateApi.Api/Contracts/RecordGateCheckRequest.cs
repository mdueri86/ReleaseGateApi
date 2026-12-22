using System.ComponentModel.DataAnnotations;
using ReleaseGateApi.Domain.Enums;

namespace ReleaseGateApi.Api.Contracts;

public sealed class RecordGateCheckRequest
{
    [Required]
    [EnumDataType(typeof(GateName))]
    public GateName? GateName { get; set; }

    [Required]
    public bool? Passed { get; set; }

    [MaxLength(500)]
    public string? Details { get; set; }
}
