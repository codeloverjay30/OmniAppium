using FluentAssertions;
using OmniAppium.ConfigUtilityServices.Models;
using OmniAppium.ConfigUtilityServices.Validators;
using System.IO.Abstractions.TestingHelpers;
using Xunit;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class OcrEnvironmentConfigTests
{
    private const string MockExecutablePath =
        @"C:\OCR\python.exe";

    private const string MockBridgeScriptPath =
        @"C:\OCR\bridge.py";

    private readonly MockFileSystem _fileSystem;

    private readonly OcrEnvironmentConfigValidator _sut;

    public OcrEnvironmentConfigTests()
    {
        _fileSystem = new MockFileSystem();

        _fileSystem.AddFile(
            MockExecutablePath,
            new MockFileData(string.Empty));

        _fileSystem.AddFile(
            MockBridgeScriptPath,
            new MockFileData(string.Empty));

        _sut = new OcrEnvironmentConfigValidator(
            _fileSystem);
    }

    [Fact]
    public void Validate_ExistingAbsolutePaths_ReturnsValid()
    {
        // Arrange
        var config = CreateConfig(
            MockExecutablePath,
            MockBridgeScriptPath);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_EmptyExecutable_ReturnsInvalid(
        string? executable)
    {
        // Arrange
        var config = CreateConfig(
            executable!,
            MockBridgeScriptPath);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("Executable")
            .And.Contain("must not be empty");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_EmptyBridgeScript_ReturnsInvalid(
        string? bridgeScript)
    {
        // Arrange
        var config = CreateConfig(
            MockExecutablePath,
            bridgeScript!);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("BridgeScript")
            .And.Contain("must not be empty");
    }

    [Fact]
    public void Validate_MissingExecutable_ReturnsInvalid()
    {
        // Arrange
        _fileSystem.RemoveFile(MockExecutablePath);

        var config = CreateConfig(
            MockExecutablePath,
            MockBridgeScriptPath);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("Executable")
            .And.Contain("does not exist");
    }

    [Fact]
    public void Validate_MissingBridgeScript_ReturnsInvalid()
    {
        // Arrange
        _fileSystem.RemoveFile(MockBridgeScriptPath);

        var config = CreateConfig(
            MockExecutablePath,
            MockBridgeScriptPath);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("BridgeScript")
            .And.Contain("does not exist");
    }

    [Theory]
    [InlineData("python.exe")]
    [InlineData(@".\python.exe")]
    [InlineData(@"C:python.exe")]
    [InlineData(@"\OCR\python.exe")]
    public void Validate_NonFullyQualifiedExecutable_ReturnsInvalid(
        string executable)
    {
        // Arrange
        var config = CreateConfig(
            executable,
            MockBridgeScriptPath);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("Executable")
            .And.Contain("absolute path");
    }

    [Theory]
    [InlineData("bridge.py")]
    [InlineData(@".\bridge.py")]
    [InlineData(@"C:bridge.py")]
    [InlineData(@"\OCR\bridge.py")]
    public void Validate_NonFullyQualifiedBridgeScript_ReturnsInvalid(
        string bridgeScript)
    {
        // Arrange
        var config = CreateConfig(
            MockExecutablePath,
            bridgeScript);

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("BridgeScript")
            .And.Contain("absolute path");
    }

    [Fact]
    public void Validate_NullPythonConfig_ReturnsInvalid()
    {
        // Arrange
        var config = new OcrEnvironmentConfig
        {
            Python = null!
        };

        // Act
        var result = _sut.Validate(config);

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("Python configuration is required");
    }

    [Fact]
    public void Validate_NullConfig_ThrowsArgumentNullException()
    {
        // Arrange
        OcrEnvironmentConfig config = null!;

        // Act
        Action act = () => _sut.Validate(config);

        // Assert
        act.Should()
            .Throw<ArgumentNullException>()
            .WithParameterName("config");
    }

    [Fact]
    public void Constructor_NullFileSystem_ThrowsArgumentNullException()
    {
        // Arrange & Act
        Action act = () =>
            new OcrEnvironmentConfigValidator(null!);

        // Assert
        act.Should()
            .Throw<ArgumentNullException>()
            .WithParameterName("fileSystem");
    }

    private static OcrEnvironmentConfig CreateConfig(
        string executable,
        string bridgeScript)
    {
        return new OcrEnvironmentConfig
        {
            Python = new PythonOcrEnvironmentConfig
            {
                Executable = executable,
                BridgeScript = bridgeScript
            }
        };
    }
}