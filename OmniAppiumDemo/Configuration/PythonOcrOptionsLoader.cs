using LoggerFactoryUtilityServices;
using OCRUtilityServices.Paddle.Python;
using OmniAppium.ConfigUtilityServices.Models;
using OmniAppium.ConfigUtilityServices.Services;
using TransversalUtilityServices;

namespace OmniAppiumDemo.Configuration;

/// <summary>Loads and validates Python OCR process options from the shared and machine-specific configuration files.</summary>
public static class PythonOcrOptionsLoader
{
    /// <summary>Loads both configuration files before creating process options.</summary>
    public static PythonOcrProcessOptions Load(
        string ocrConfigPath,
        string ocrEnvironmentConfigPath,
        ILoggerFactoryBaseUtilityService loggerFactoryService,
        ITransversalService transversalService)
    {
        OcrConfig ocrConfig = null!;

        var ocrConfigService =
            new ConfigService<OcrConfig>(loggerFactoryService)
            {
                TransversalService = transversalService
            };

        ocrConfigService.ValidateConfig(
            ocrConfigPath,
            ref ocrConfig);

        ArgumentNullException.ThrowIfNull(ocrConfig);

        OcrEnvironmentConfig environmentConfig = null!;

        var environmentConfigService =
            new ConfigService<OcrEnvironmentConfig>(
                loggerFactoryService)
            {
                TransversalService = transversalService
            };

        environmentConfigService.ValidateConfig(
            ocrEnvironmentConfigPath,
            ref environmentConfig);

        ArgumentNullException.ThrowIfNull(environmentConfig);

        return new PythonOcrProcessOptions(
            environmentConfig.Python.Executable,
            environmentConfig.Python.BridgeScript,
            TimeSpan.FromSeconds(
                ocrConfig.Python.TimeoutSeconds))
        {
            EnableRegionRescan = ocrConfig.Python.EnableRegionRescan
        };
    }
}
