using System.ComponentModel.DataAnnotations;

namespace ReleaseGateApi.Api.Validation;

public sealed class NotWhiteSpaceAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string text && string.IsNullOrWhiteSpace(text))
        {
            return new ValidationResult($"{validationContext.DisplayName} is required.");
        }

        return ValidationResult.Success;
    }
}
