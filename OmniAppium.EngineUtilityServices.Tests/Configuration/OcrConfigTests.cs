using FluentAssertions;
using OmniAppium.ConfigUtilityServices.Models;
using Xunit;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class OcrConfigTests
{
    [Theory]
    [InlineData("Python")]
    [InlineData("python")]
    [InlineData("PYTHON")]
    public void Validate_SupportedProvider_ReturnsValid(
        string provider)
    {
        // Arrange
        var config = CreateConfig(provider, 180);

        // Act
        var result = config.Validate();

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Unsupported")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_InvalidProvider_ReturnsInvalid(
        string? provider)
    {
        // Arrange
        var config = CreateConfig(provider!, 180);

        // Act
        var result = config.Validate();

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Provider");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(180)]
    [InlineData(int.MaxValue)]
    public void Validate_PositiveTimeout_ReturnsValid(
        int timeoutSeconds)
    {
        // Arrange
        var config = CreateConfig(
            "Python",
            timeoutSeconds);

        // Act
        var result = config.Validate();

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Validate_NonPositiveTimeout_ReturnsInvalid(
        int timeoutSeconds)
    {
        // Arrange
        var config = CreateConfig(
            "Python",
            timeoutSeconds);

        // Act
        var result = config.Validate();

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("TimeoutSeconds")
            .And.Contain("greater than zero");
    }

    [Fact]
    public void Validate_NullPythonConfig_ReturnsInvalid()
    {
        // Arrange
        var config = new OcrConfig
        {
            Provider = "Python",
            Python = null!
        };

        // Act
        var result = config.Validate();

        // Assert
        result.IsValid.Should().BeFalse();

        result.ErrorMessage.Should()
            .Contain("Python configuration is required");
    }

    private static OcrConfig CreateConfig(
        string provider,
        int timeoutSeconds)
    {
        return new OcrConfig
        {
            Provider = provider,
            Python = new PythonOcrConfig
            {
                TimeoutSeconds = timeoutSeconds
            }
        };
    }
}