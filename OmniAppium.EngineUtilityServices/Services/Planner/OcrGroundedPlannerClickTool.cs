using AiUtility.GeminiKits.Attributes;
using AiUtility.ToolKits.Abstractions;
using OmniAppium.EngineUtilityServices.Services.Navigation;

namespace OmniAppium.EngineUtilityServices.Services.Planner;

/// <summary>
/// Exposes only trusted OCR-grounded clicks to the Gemini planner.
/// </summary>
public sealed class OcrGroundedPlannerClickTool
{
    private readonly IAiToolExecutionStateAccessor<OcrGroundedPlannerExecutionState> _state;
    private readonly TrustedPlannerClickExecutor _executor;
    private readonly ITrustedNavigationEvidenceCollector? _navigationCollector;

    /// <summary>
    /// Initializes the planner tool with its scoped state and trusted executor.
    /// </summary>
    public OcrGroundedPlannerClickTool(
        IAiToolExecutionStateAccessor<OcrGroundedPlannerExecutionState> state,
        TrustedPlannerClickExecutor executor)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
    }

    /// <summary>
    /// Initializes a navigation-aware planner tool with trusted evidence collection.
    /// </summary>
    public OcrGroundedPlannerClickTool(
        IAiToolExecutionStateAccessor<OcrGroundedPlannerExecutionState> state,
        TrustedPlannerClickExecutor executor,
        ITrustedNavigationEvidenceCollector navigationCollector)
        : this(state, executor)
    {
        _navigationCollector = navigationCollector
            ?? throw new ArgumentNullException(nameof(navigationCollector));
    }

    /// <summary>
    /// Creates a tool whose execution and verification are supplied by the host collector.
    /// </summary>
    public OcrGroundedPlannerClickTool(
        IAiToolExecutionStateAccessor<OcrGroundedPlannerExecutionState> state,
        ITrustedNavigationEvidenceCollector navigationCollector)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        // The collector always owns execution in this construction path.
        _executor = null!;
        _navigationCollector = navigationCollector ?? throw new ArgumentNullException(nameof(navigationCollector));
    }

    /// <summary>
    /// Executes the current planner target using independently signed approval.
    /// </summary>
    [GeminiTool(Description = "Clicks an OCR-grounded target from the current planner snapshot.")]
    public async Task<PlannerClickResult> Click(string targetId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        cancellationToken.ThrowIfCancellationRequested();
        OcrGroundedPlannerExecutionState state = _state.Current;
        // Never fall back to a second direct click after collector failure.
        if (_navigationCollector is not null)
        {
            var evidence = await _navigationCollector.ExecuteAsync(state.Snapshot, targetId, cancellationToken);
            return new PlannerClickResult(1, "DispatchCompleted", evidence.ExpectedDestinationVerified);
        }

        await _executor.ClickAsync(state.Snapshot, targetId, cancellationToken);
        return new PlannerClickResult(1, "DispatchCompleted", null);
    }
}
/// <summary>The outcome of a completed OCR-grounded click.</summary>
/// <param name="DispatchAttempts">The number of click dispatch attempts.</param>
/// <param name="ClickStatus">The dispatch outcome.</param>
/// <param name="DestinationVerified">The verification outcome, or null when verification was not run.</param>
public sealed record PlannerClickResult(int DispatchAttempts, string ClickStatus, bool? DestinationVerified);
