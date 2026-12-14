using Microsoft.Extensions.Logging;
using OmniAppium.EngineUtilityServices.Models.Observation;
using OmniAppium.EngineUtilityServices.Services.Click;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Services.Navigation;
using OmniAppium.EngineUtilityServices.Services.Observation;
using OmniAppium.EngineUtilityServices.Services.Planner;
using OpenCvSharp;

namespace OmniAppiumDemo.DependencyInjection;

internal sealed class LocalGeminiNavigation(
    IAndroidScreenObservationService observations,
    IOcrGroundedSnapshotFactory snapshots,
    ClickService click,
    string source,
    string target,
    string destination,
    string evidenceDirectory,
    IAndroidScreenObservationService destinationObservations,
    bool readOnly,
    Microsoft.Extensions.Logging.ILogger logger,
    Func<ReadOnlyMemory<byte>, CancellationToken, Task<bool>>? verifyRegionalDestination = null) : ITrustedPlannerClickExecutor, ITrustedNavigationDestinationVerifier
{
    private int _dispatchAttempts;

    public async Task ClickAsync(OcrGroundedSnapshot snapshot, string targetId, CancellationToken cancellationToken)
    {
        var planned = RequireUniqueTarget(snapshot);
        if (!string.Equals(planned.Id, targetId, StringComparison.Ordinal))
            throw new InvalidOperationException("Gemini selected a target outside the configured navigation step.");

        if (readOnly)
        {
            logger.LogInformation("{NavigationMessage}", $"Gemini local read-only: TargetId={targetId}, DispatchAttempts=0");
            throw new InvalidOperationException("Local read-only validation stopped before dispatch.");
        }

        Directory.CreateDirectory(evidenceDirectory);
        logger.LogInformation("{NavigationMessage}", $"Gemini local navigation evidence: {evidenceDirectory}");
        var before = await observations.ObserveAsync(cancellationToken);
        await SaveAsync("before-dispatch.png", before, cancellationToken);
        if (!HasMarker(before, source) || HasMarker(before, destination))
            throw new InvalidOperationException("The current screen is not the configured source.");

        var fresh = RequireUniqueTarget(snapshots.Create(
            Guid.NewGuid().ToString("N"), before.OcrResult,
            before.Provenance ?? throw new InvalidOperationException(
                "Current observation has no OCR provenance.")));
        var center = fresh.Bounds.Center;
        if (center.X < planned.Bounds.TopLeft.X || center.X >= planned.Bounds.BottomRight.X ||
            center.Y < planned.Bounds.TopLeft.Y || center.Y >= planned.Bounds.BottomRight.Y)
            throw new InvalidOperationException("The current target moved outside the Gemini snapshot bounds.");

        using var frame = Cv2.ImDecode(before.ImageBytes.ToArray(), ImreadModes.Grayscale);
        var viewport = click.Driver.Manage().Window.Size;
        if (frame.Empty() || frame.Width != viewport.Width || frame.Height != viewport.Height ||
            center.X < 0 || center.X >= frame.Width || center.Y < 0 || center.Y >= frame.Height)
            throw new InvalidOperationException("The target coordinates do not match the current viewport.");

        cancellationToken.ThrowIfCancellationRequested();
        if (Interlocked.CompareExchange(ref _dispatchAttempts, 1, 0) != 0)
            throw new InvalidOperationException("Only one local navigation dispatch is allowed per workflow.");

        logger.LogInformation("{NavigationMessage}", $"Gemini Click targetId={targetId}, label={target}, DispatchAttempts=1");
        click.ClickAbsolute(center.X, center.Y);
        logger.LogInformation("{NavigationMessage}, evidence={EvidenceDirectory}", "ClickStatus=DispatchCompleted", evidenceDirectory);
    }

    public async Task<NavigationDestinationVerification> VerifyAsync(
        OcrGroundedSnapshot snapshot, string targetId, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(verifyRegionalDestination is null ? 30 : 210));
        bool captured = false;
        try
        {
            while (true)
            {
                var observation = await destinationObservations.ObserveAsync(timeout.Token);
                if (!observation.ImageBytes.IsEmpty)
                {
                    captured = true;
                    await SaveAsync("after-dispatch.png", observation, timeout.Token);
                    bool matched = verifyRegionalDestination is null
                        ? HasMarker(observation, destination)
                        : await verifyRegionalDestination(observation.ImageBytes, timeout.Token);
                    if (matched)
                    {
                        await SaveAsync("destination.png", observation, timeout.Token);
                        logger.LogInformation("{NavigationMessage}, evidence={EvidenceDirectory}", $"DestinationVerified=true, marker={destination}", evidenceDirectory);
                        return new NavigationDestinationVerification(true, true);
                    }
                }
                await Task.Delay(500, timeout.Token);
            }
        }
        catch (TimeoutException) when (verifyRegionalDestination is not null && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("{NavigationMessage}, evidence={EvidenceDirectory}", $"DestinationVerified=false, marker={destination}, reason=RegionalOcrTimeout", evidenceDirectory);
            return new NavigationDestinationVerification(captured, false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("{NavigationMessage}, evidence={EvidenceDirectory}", $"DestinationVerified=false, marker={destination}", evidenceDirectory);
            return new NavigationDestinationVerification(captured, false);
        }
    }

    private OcrGroundedTarget RequireUniqueTarget(OcrGroundedSnapshot snapshot)
    {
        var phase = Directory.Exists(evidenceDirectory) ? "pre-dispatch" : "initial";
        var exactCount = snapshot.Targets.Count(item => string.Equals(item.Text.Trim(), target, StringComparison.Ordinal));
        logger.LogInformation("{NavigationMessage}", $"Gemini OCR target check: Phase={phase}, SnapshotId={snapshot.SnapshotId}, Expected=[{target}], ExactMatches={exactCount}");
        foreach (var candidate in snapshot.Targets)
        {
            var box = candidate.Bounds;
            logger.LogInformation("{NavigationMessage}", $"Gemini OCR candidate: Id={candidate.Id}, Text=[{candidate.Text}], Bounds=({box.TopLeft.X},{box.TopLeft.Y})-({box.BottomRight.X},{box.BottomRight.Y}), Width={box.Width}, Height={box.Height}");
        }
        var matches = snapshot.Targets.Where(item => string.Equals(item.Text.Trim(), target, StringComparison.Ordinal))
            .Take(2).ToArray();
        if (matches.Length != 1 || matches[0].Bounds.Width <= 0 || matches[0].Bounds.Height <= 0)
            throw new InvalidOperationException("Expected exactly one configured OCR target with valid bounds.");
        return matches[0];
    }

    private static bool HasMarker(IAndroidScreenObservation observation, string marker) =>
        observation.OcrResult.Lines.Any(line => string.Equals(line.Text?.Trim(), marker, StringComparison.Ordinal));

    private Task SaveAsync(string filename, IAndroidScreenObservation observation, CancellationToken cancellationToken) =>
        File.WriteAllBytesAsync(Path.Combine(evidenceDirectory, filename), observation.ImageBytes.ToArray(), cancellationToken);
}
