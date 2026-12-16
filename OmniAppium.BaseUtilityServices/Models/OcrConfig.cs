
using OmniAppium.ConfigUtilityServices.Services;
using OmniAppium.ConfigUtilityServices.Validators;

namespace OmniAppium.ConfigUtilityServices.Models;

/// <summary>
/// Represents shared OCR provider and execution settings.
/// </summary>
public sealed class OcrConfig : IValidatable
{
    /// <summary>
    /// Gets the OCR provider to use.
    /// </summary>
    public required string Provider { get; init; }

    /// <summary>
    /// Gets the provider-specific Python settings.
    /// </summary>
    public required PythonOcrConfig Python { get; init; }

    /// <inheritdoc />
    public (bool IsValid, string ErrorMessage) Validate()
    {
        return new OcrConfigValidator().Validate(this);
    }
}
