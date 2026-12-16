
using OmniAppium.ConfigUtilityServices.Services;
using OmniAppium.ConfigUtilityServices.Validators;

namespace OmniAppium.ConfigUtilityServices.Models;

/// <summary>
/// Represents machine-specific OCR configuration.
/// </summary>
public sealed class OcrEnvironmentConfig : IValidatable
{
    /// <summary>
    /// Gets the machine-specific Python OCR settings.
    /// </summary>
    public required PythonOcrEnvironmentConfig Python { get; init; }

    /// <inheritdoc />
    public (bool IsValid, string ErrorMessage) Validate()
    {
        return new OcrEnvironmentConfigValidator().Validate(this);
    }
}