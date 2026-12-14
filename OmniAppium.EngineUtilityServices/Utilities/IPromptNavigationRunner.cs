using OmniAppium.ConfigUtilityServices.Models;

namespace OmniAppium.EngineUtilityService.Utilities;

/// <summary>Executes an opted-in Gemini job using fresh observations and protected proposals.</summary>
public interface IPromptNavigationRunner
{
    Task RunAsync(GeminiJob job, int maxSteps, TimeSpan stepTimeout);
}
