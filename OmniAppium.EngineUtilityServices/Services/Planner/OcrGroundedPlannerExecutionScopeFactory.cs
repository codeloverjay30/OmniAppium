using AiUtility.ToolKits.Abstractions;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Services.OCR;
using OCRUtilityServices.Models;
using System.Globalization;
using OmniAppium.EngineUtilityServices.Models.Observation;

namespace OmniAppium.EngineUtilityServices.Services.Planner;

/// <summary>
/// Creates planner execution scopes by converting a fresh Android OCR result
/// into execution-owned grounded state.
/// </summary>
public sealed class OcrGroundedPlannerExecutionScopeFactory
    : IOcrGroundedPlannerExecutionScopeFactory
{
    private readonly IAndroidScreenOcrService _androidScreenOcrService;
    private readonly IOcrGroundedSnapshotFactory _snapshotFactory;
    private readonly IOcrGroundedSnapshotFreshnessGuard _freshnessGuard;
    private readonly IAiToolExecutionStateAccessor<
        OcrGroundedPlannerExecutionState> _executionStateAccessor;

    private long _snapshotSequence;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="OcrGroundedPlannerExecutionScopeFactory"/> class.
    /// </summary>
    /// <param name="androidScreenOcrService">
    /// Captures and recognizes the current Android screen.
    /// </param>
    /// <param name="snapshotFactory">
    /// Converts OCR results into grounded snapshots.
    /// </param>
    /// <param name="freshnessGuard">
    /// Tracks the snapshot representing the latest observable screen.
    /// </param>
    /// <param name="executionStateAccessor">
    /// Stores planner state in the current logical asynchronous flow.
    /// </param>
    public OcrGroundedPlannerExecutionScopeFactory(
        IAndroidScreenOcrService androidScreenOcrService,
        IOcrGroundedSnapshotFactory snapshotFactory,
        IOcrGroundedSnapshotFreshnessGuard freshnessGuard,
        IAiToolExecutionStateAccessor<
            OcrGroundedPlannerExecutionState> executionStateAccessor)
    {
        ArgumentNullException.ThrowIfNull(androidScreenOcrService);
        ArgumentNullException.ThrowIfNull(snapshotFactory);
        ArgumentNullException.ThrowIfNull(freshnessGuard);
        ArgumentNullException.ThrowIfNull(executionStateAccessor);

        _androidScreenOcrService = androidScreenOcrService;
        _snapshotFactory = snapshotFactory;
        _freshnessGuard = freshnessGuard;
        _executionStateAccessor = executionStateAccessor;
    }

    /// <inheritdoc/>
    public Task<IOcrGroundedPlannerExecutionScope> CreateAsync(
        IAndroidScreenObservation observation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(observation);

        cancellationToken.ThrowIfCancellationRequested();

        string snapshotId =
            CreateSnapshotId();

        OcrGroundedSnapshot snapshot =
            _snapshotFactory.Create(
                snapshotId,
                observation.OcrResult,
                observation.Provenance ?? throw new InvalidOperationException(
                    "The observation has no same-run OCR provenance; grounded snapshot creation is rejected."));

        _freshnessGuard.MarkCurrent(
            snapshot.SnapshotId);

        OcrGroundedPlannerExecutionState executionState =
            new(snapshot);

        IDisposable? executionStateLease = null;

        try
        {
            executionStateLease =
                _executionStateAccessor.Push(
                    executionState);

            IOcrGroundedPlannerExecutionScope scope =
                new OcrGroundedPlannerExecutionScope(
                    snapshot,
                    executionStateLease);

            return Task.FromResult(scope);
        }
        catch
        {
            executionStateLease?.Dispose();
            throw;
        }
    }


    /// <summary>
    /// Creates a concurrency-safe process-local snapshot identifier.
    /// </summary>
    /// <returns>
    /// A unique snapshot identifier for this factory instance.
    /// </returns>
    private string CreateSnapshotId()
    {
        long sequence =
            Interlocked.Increment(
                ref _snapshotSequence);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"ocr-snapshot-{sequence:D8}");
    }
}
