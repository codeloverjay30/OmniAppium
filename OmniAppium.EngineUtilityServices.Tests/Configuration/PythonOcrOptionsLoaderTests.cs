using FluentAssertions;
using LoggerFactoryUtilityServices;
using Microsoft.Extensions.Logging;
using Moq;
using OCRUtilityServices.Paddle.Python;
using OmniAppium.ConfigUtilityServices.Models;
using OmniAppiumDemo.Configuration;
using System.Text.Json;
using TransversalUtilityServices;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class PythonOcrOptionsLoaderTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "OmniAppium.PythonOcrOptionsLoaderTests", Guid.NewGuid().ToString("N"));
    private readonly ILoggerFactory _loggerFactory = LoggerFactory.Create(_ => { });
    private readonly ILoggerFactoryBaseUtilityService _loggerFactoryService;
    private readonly Mock<ILogger> _log = new();

    public PythonOcrOptionsLoaderTests()
    {
        Directory.CreateDirectory(_directory);
        var provider = new Mock<ILoggerProvider>();
        provider.Setup(x => x.CreateLogger(It.IsAny<string>())).Returns(_log.Object);
        _loggerFactory.AddProvider(provider.Object);
        _loggerFactoryService = new LoggerFactoryBaseUtilityService(_loggerFactory);
    }

    private void AssertStartupError(string detail)
    {
        _log.Verify(x => x.Log(LogLevel.Error, It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(), It.Is<Exception?>(e => e != null && e.Message.Contains(detail)),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Load_ValidConfigs_ShouldMapPathsAndTimeout(bool enableRegionRescan)
    {
        // Arrange
        var (config, environment, executable, bridge) = CreateConfigs(47, enableRegionRescan);

        // Act
        var actual = Load(config, environment);

        // Assert
        actual.PythonExecutable.Should().Be(executable);
        actual.ScriptPath.Should().Be(bridge);
        actual.Timeout.Should().Be(TimeSpan.FromSeconds(47));
        actual.EnableRegionRescan.Should().Be(enableRegionRescan);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Load_MissingConfig_ShouldRejectConfiguration(bool missingSharedConfig)
    {
        // Arrange
        var (config, environment, _, _) = CreateConfigs(47);
        File.Delete(missingSharedConfig ? config : environment);

        // Act
        Action act = () => Load(config, environment);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("configuration is not valid.");
        AssertStartupError(missingSharedConfig ? config : environment);
    }

    [Fact]
    public void Load_InvalidTimeout_ShouldRejectConfiguration()
    {
        // Arrange
        var (config, environment, _, _) = CreateConfigs(0);

        // Act
        Action act = () => Load(config, environment);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("configuration is not valid.");
        AssertStartupError("TimeoutSeconds");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Load_MissingPythonFile_ShouldRejectConfiguration(bool missingExecutable)
    {
        // Arrange
        var (config, environment, executable, bridge) = CreateConfigs(47);
        File.Delete(missingExecutable ? executable : bridge);

        // Act
        Action act = () => Load(config, environment);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("configuration is not valid.");
        AssertStartupError(missingExecutable ? executable : bridge);
    }

    private PythonOcrProcessOptions Load(string config, string environment)
    {
        return PythonOcrOptionsLoader.Load(
            config, environment, _loggerFactoryService, new DFSTransversalService());
    }

    private (string Config, string Environment, string Executable, string Bridge) CreateConfigs(int timeout, bool enableRegionRescan = false)
    {
        var executable = Path.Combine(_directory, "python.exe");
        var bridge = Path.Combine(_directory, "bridge.py");
        File.WriteAllText(executable, string.Empty);
        File.WriteAllText(bridge, string.Empty);

        var config = Path.Combine(_directory, "ocr.config.json5");
        File.WriteAllText(config, JsonSerializer.Serialize(new OcrConfig
        {
            Provider = "Python",
            Python = new PythonOcrConfig { TimeoutSeconds = timeout, EnableRegionRescan = enableRegionRescan }
        }));

        var environment = Path.Combine(_directory, "ocr.environment.config.json5");
        File.WriteAllText(environment, JsonSerializer.Serialize(new OcrEnvironmentConfig
        {
            Python = new PythonOcrEnvironmentConfig
            {
                Executable = executable,
                BridgeScript = bridge
            }
        }));

        return (config, environment, executable, bridge);
    }

    public void Dispose()
    {
        _loggerFactory.Dispose();
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
