using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OCRUtilityServices.Paddle.Python;
using OCRUtilityServices.Services;
using OmniAppiumDemo.DependencyInjection;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Xunit;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class ProductionOcrDependencyInjectionTests
{
    private static PythonOcrProcessOptions CreateOptions()
    {
        return new PythonOcrProcessOptions(
            @"C:\OCR\python.exe",
            @"C:\OCR\bridge.py",
            TimeSpan.FromSeconds(180));
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();

        services.AddLogging();

        return services;
    }

    [Fact]
    public void AddProductionOcrServices_ShouldResolvePythonOcr()
    {
        // Arrange
        var services = CreateServices();
        var options = CreateOptions();

        services.AddProductionOcrServices(options);

        using var provider = services.BuildServiceProvider();

        // Act
        var actual = provider.GetRequiredService<IOCRUtilityService>();

        // Assert
        actual.Should().BeOfType<PythonOcrUtilityService>();
    }

    [Fact]
    public void AddProductionOcrServices_ShouldResolveProvenanceAwarePythonOcr()
    {
        // Arrange
        var services = CreateServices();

        services.AddProductionOcrServices(CreateOptions());

        using var provider = services.BuildServiceProvider();

        // Act
        var actual = provider
            .GetRequiredService<IProvenanceAwareOcrUtilityService>();

        // Assert
        actual.Should().BeOfType<PythonOcrUtilityService>();
    }

    [Fact]
    public void AddProductionOcrServices_ShouldShareSameOcrInstance()
    {
        // Arrange
        var services = CreateServices();

        services.AddProductionOcrServices(CreateOptions());

        using var provider = services.BuildServiceProvider();

        // Act
        var ocr = provider.GetRequiredService<IOCRUtilityService>();

        var provenanceAwareOcr = provider
            .GetRequiredService<IProvenanceAwareOcrUtilityService>();

        var concreteOcr = provider
            .GetRequiredService<PythonOcrUtilityService>();

        // Assert
        ocr.Should().BeSameAs(concreteOcr);
        provenanceAwareOcr.Should().BeSameAs(concreteOcr);
    }

    [Fact]
    public void AddProductionOcrServices_ShouldRegisterProvidedOptions()
    {
        // Arrange
        var services = CreateServices();
        var expected = CreateOptions();

        services.AddProductionOcrServices(expected);

        using var provider = services.BuildServiceProvider();

        // Act
        var actual = provider
            .GetRequiredService<PythonOcrProcessOptions>();

        // Assert
        actual.Should().BeSameAs(expected);
    }

    [Fact]
    public void AddProductionOcrServices_ShouldResolvePythonProcessRunner()
    {
        // Arrange
        var services = CreateServices();

        services.AddProductionOcrServices(CreateOptions());

        using var provider = services.BuildServiceProvider();

        // Act
        var actual = provider
            .GetRequiredService<IPythonOcrProcessRunner>();

        // Assert
        actual.Should().BeOfType<PythonOcrProcessRunner>();
    }

    [Fact]
    public void AddProductionOcrServices_ShouldResolveWithMockFileSystem()
    {
        // Arrange
        var services = CreateServices();
        var options = CreateOptions();
        var fileSystem = new MockFileSystem();

        fileSystem.AddFile(
            @"C:\OCR\python.exe",
            new MockFileData(string.Empty));

        fileSystem.AddFile(
            @"C:\OCR\bridge.py",
            new MockFileData(string.Empty));

        services.AddProductionOcrServices(options);

        // Replace the effective filesystem registration for this test.
        services.AddSingleton<IFileSystem>(fileSystem);

        using var provider = services.BuildServiceProvider();

        // Act
        var actualFileSystem = provider
            .GetRequiredService<IFileSystem>();

        var ocr = provider
            .GetRequiredService<IOCRUtilityService>();

        // Assert
        actualFileSystem.Should().BeSameAs(fileSystem);
        ocr.Should().BeOfType<PythonOcrUtilityService>();
    }
}