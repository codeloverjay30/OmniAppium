using Microsoft.Extensions.DependencyInjection;
using OCRUtilityServices.Paddle.Python;
using OCRUtilityServices.Services;

namespace OmniAppiumDemo.DependencyInjection;

/// <summary>
/// Registers OCR infrastructure used by the production workflow.
/// </summary>
public static class ProductionOcrServiceCollectionExtensions
{
    public static IServiceCollection AddProductionOcrServices(
        this IServiceCollection services,
        PythonOcrProcessOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.AddOcrUtilityServices();
        services.UseIssue59PythonOcr(options);
        services.AddAndroidOcrServices();

        return services;
    }
}