using OmniAppium.ConfigUtilityServices.Models;
using System.IO.Abstractions;

namespace OmniAppium.ConfigUtilityServices.Validators;

/// <summary>
/// Validates machine-specific OCR configuration.
/// </summary>
public sealed class OcrEnvironmentConfigValidator
{
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Initializes the validator using the real file system.
    /// </summary>
    public OcrEnvironmentConfigValidator()
        : this(new FileSystem())
    {
    }

    /// <summary>
    /// Initializes the validator using the specified file system.
    /// </summary>
    public OcrEnvironmentConfigValidator(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
    }

    /// <summary>
    /// Validates Python executable and bridge script paths.
    /// </summary>
    public (bool IsValid, string ErrorMessage) Validate(
        OcrEnvironmentConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (config.Python is null)
        {
            return (
                false,
                "OCR environment Python configuration is required.");
        }

        var executableResult = ValidateExistingAbsoluteFile(
            config.Python.Executable,
            "Python Executable");

        if (!executableResult.IsValid)
        {
            return executableResult;
        }

        return ValidateExistingAbsoluteFile(
            config.Python.BridgeScript,
            "Python BridgeScript");
    }

    private (bool IsValid, string ErrorMessage)
        ValidateExistingAbsoluteFile(
            string? path,
            string settingName)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return (
                false,
                $"OCR environment {settingName} must not be empty.");
        }

        if (!_fileSystem.Path.IsPathFullyQualified(path))
        {
            return (
                false,
                $"OCR environment {settingName} must be an absolute path.");
        }

        if (!_fileSystem.File.Exists(path))
        {
            return (
                false,
                $"OCR environment {settingName} file does not exist: '{path}'.");
        }

        return (true, string.Empty);
    }
}