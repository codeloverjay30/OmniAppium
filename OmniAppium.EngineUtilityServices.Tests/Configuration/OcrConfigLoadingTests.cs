using FluentAssertions;
using LoggerFactoryUtilityServices;
using Microsoft.Extensions.Logging;
using OmniAppium.ConfigUtilityServices.Models;
using OmniAppium.ConfigUtilityServices.Services;
using System.Text.Json;
using TransversalUtilityServices;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class OcrConfigLoadingTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILoggerFactoryBaseUtilityService _loggerFactoryService;

    public OcrConfigLoadingTests()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "OmniAppium.OcrConfigTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_testDirectory);

        _loggerFactory = LoggerFactory.Create(_ => { });

        _loggerFactoryService =
            new LoggerFactoryBaseUtilityService(_loggerFactory);
    }

    private ConfigService<T> CreateConfigService<T>()
        where T : class
    {
        return new ConfigService<T>(_loggerFactoryService)
        {
            TransversalService = new DFSTransversalService()
        };
    }

    private string WriteConfig(string fileName, string content)
    {
        var path = Path.Combine(_testDirectory, fileName);

        File.WriteAllText(path, content);

        return path;
    }

    // CL-001
    [Fact]
    public void ValidateConfig_ValidOcrConfig_ShouldLoadConfiguration()
    {
        // Arrange
        var path = WriteConfig(
            "ocr.config.json5",
            """
            {
                "Provider": "Python",
                "Python": {
                    "TimeoutSeconds": 180
                }
            }
            """);

        var sut = CreateConfigService<OcrConfig>();
        OcrConfig config = null!;

        // Act
        sut.ValidateConfig(path, ref config);

        // Assert
        config.Should().NotBeNull();
        config.Provider.Should().Be("Python");
        config.Python.Should().NotBeNull();
        config.Python.TimeoutSeconds.Should().Be(180);
    }

    // CL-002 ~ CL-006
    [Theory]
    [InlineData("""
        {
            "Provider": "Unsupported",
            "Python": { "TimeoutSeconds": 180 }
        }
        """)]
    [InlineData("""
        {
            "Provider": "Python",
            "Python": { "TimeoutSeconds": 0 }
        }
        """)]
    [InlineData("""
        {
            "Provider": "Python"
        }
        """)]
    [InlineData("""
        {
            "Provider": "Python",
            "Python": { "TimeoutSeconds": 180 },
            "UnknownProperty": true
        }
        """)]
    [InlineData("""
        {
            "Provider": "Python",
            "Python":
        }
        """)]
    public void ValidateConfig_InvalidOcrConfig_ShouldRejectConfiguration(
        string json)
    {
        // Arrange
        var path = WriteConfig("ocr.config.json5", json);
        var sut = CreateConfigService<OcrConfig>();
        OcrConfig config = null!;

        // Act
        Action act = () => sut.ValidateConfig(path, ref config);

        // Assert
        act.Should().Throw<ArgumentException>();
        config.Should().BeNull();
    }

    // CL-007
    [Fact]
    public void ValidateConfig_MissingFile_ShouldRejectConfiguration()
    {
        // Arrange
        var path = Path.Combine(
            _testDirectory,
            "missing.config.json5");

        var sut = CreateConfigService<OcrConfig>();
        OcrConfig config = null!;

        // Act
        Action act = () => sut.ValidateConfig(path, ref config);

        // Assert
        act.Should().Throw<ArgumentException>();
        config.Should().BeNull();
    }

    // CL-008
    [Fact]
    public void ValidateConfig_CommentsAndTrailingCommas_ShouldLoadConfiguration()
    {
        // Arrange
        var path = WriteConfig(
            "ocr.config.json5",
            """
            {
                // OCR provider
                "Provider": "Python",
                "Python": {
                    /* Process timeout */
                    "TimeoutSeconds": 180,
                },
            }
            """);

        var sut = CreateConfigService<OcrConfig>();
        OcrConfig config = null!;

        // Act
        sut.ValidateConfig(path, ref config);

        // Assert
        config.Should().NotBeNull();
        config.Provider.Should().Be("Python");
        config.Python.TimeoutSeconds.Should().Be(180);
    }

    // CL-009
    [Fact]
    public void ValidateConfig_ValidEnvironmentConfig_ShouldLoadConfiguration()
    {
        // Arrange
        var executable = Path.Combine(
            _testDirectory, "python.exe");

        var bridgeScript = Path.Combine(
            _testDirectory, "bridge.py");

        File.WriteAllText(executable, string.Empty);
        File.WriteAllText(bridgeScript, string.Empty);

        var path = WriteEnvironmentConfig(
            executable,
            bridgeScript);

        var sut = CreateConfigService<OcrEnvironmentConfig>();
        OcrEnvironmentConfig config = null!;

        // Act
        sut.ValidateConfig(path, ref config);

        // Assert
        config.Should().NotBeNull();
        config.Python.Executable.Should().Be(executable);
        config.Python.BridgeScript.Should().Be(bridgeScript);
    }

    // CL-010 ~ CL-011
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void ValidateConfig_MissingEnvironmentFile_ShouldRejectConfiguration(
        bool executableExists,
        bool bridgeScriptExists)
    {
        // Arrange
        var executable = Path.Combine(
            _testDirectory, "python.exe");

        var bridgeScript = Path.Combine(
            _testDirectory, "bridge.py");

        if (executableExists)
        {
            File.WriteAllText(executable, string.Empty);
        }

        if (bridgeScriptExists)
        {
            File.WriteAllText(bridgeScript, string.Empty);
        }

        var path = WriteEnvironmentConfig(
            executable,
            bridgeScript);

        var sut = CreateConfigService<OcrEnvironmentConfig>();
        OcrEnvironmentConfig config = null!;

        // Act
        Action act = () => sut.ValidateConfig(path, ref config);

        // Assert
        act.Should().Throw<ArgumentException>();
        config.Should().BeNull();
    }

    // CL-012
    [Fact]
    public void ValidateConfig_RelativeExecutablePath_ShouldRejectConfiguration()
    {
        // Arrange
        var bridgeScript = Path.Combine(
            _testDirectory, "bridge.py");

        File.WriteAllText(bridgeScript, string.Empty);

        var path = WriteEnvironmentConfig(
            "python.exe",
            bridgeScript);

        var sut = CreateConfigService<OcrEnvironmentConfig>();
        OcrEnvironmentConfig config = null!;

        // Act
        Action act = () => sut.ValidateConfig(path, ref config);

        // Assert
        act.Should().Throw<ArgumentException>();
        config.Should().BeNull();
    }

    private string WriteEnvironmentConfig(
        string executable,
        string bridgeScript)
    {
        var config = new OcrEnvironmentConfig
        {
            Python = new PythonOcrEnvironmentConfig
            {
                Executable = executable,
                BridgeScript = bridgeScript
            }
        };

        return WriteConfig(
            "ocr.environment.config.json5",
            JsonSerializer.Serialize(config));
    }

    public void Dispose()
    {
        _loggerFactory.Dispose();

        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }
}