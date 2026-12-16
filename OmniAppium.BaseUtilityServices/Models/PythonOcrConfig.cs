namespace OmniAppium.ConfigUtilityServices.Models;

/// <summary>
/// Represents shared Python OCR execution settings.
/// </summary>
public sealed class PythonOcrConfig
{
    /// <summary>
    /// Gets the maximum execution time, in seconds,
    /// allowed for one OCR process.
    /// </summary>
    public required int TimeoutSeconds { get; init; }
}
