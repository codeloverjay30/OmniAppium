
using OmniAppium.ConfigUtilityServices.Models;

namespace OmniAppium.ConfigUtilityServices.Validators;

/// <summary>
/// Validates shared OCR configuration.
/// </summary>
public sealed class OcrConfigValidator
{
    /// <summary>
    /// Validates the configured provider and Python execution timeout.
    /// </summary>
    public (bool IsValid, string ErrorMessage) Validate(OcrConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (!string.Equals(
            config.Provider,
            "Python",
            StringComparison.OrdinalIgnoreCase))
        {
            return (
                false,
                "OCR Provider must be 'Python'.");
        }

        if (config.Python is null)
        {
            return (
                false,
                "OCR Python configuration is required.");
        }

        if (config.Python.TimeoutSeconds <= 0)
        {
            return (
                false,
                "OCR Python TimeoutSeconds must be greater than zero.");
        }

        return (true, string.Empty);
    }
}