namespace OmniAppium.ConfigUtilityServices.Models;

/// <summary>
/// Represents machine-specific Python executable and bridge paths.
/// </summary>
public sealed class PythonOcrEnvironmentConfig
{
    /// <summary>
    /// Gets the absolute path to the Python executable.
    /// </summary>
    public required string Executable { get; init; }

    /// <summary>
    /// Gets the absolute path to the Python OCR bridge script.
    /// </summary>
    public required string BridgeScript { get; init; }
}
