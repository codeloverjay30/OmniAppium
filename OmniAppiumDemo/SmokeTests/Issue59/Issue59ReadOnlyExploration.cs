using System.Text.Json;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Models.Observation;
using OmniAppium.EngineUtilityServices.Services.Exploration;

namespace OmniAppiumDemo.SmokeTests.Issue59;

internal static class Issue59ReadOnlyExploration
{
    public static async Task<int> RunAsync(
        Issue59RedDotSmokeTestRunner runner,
        string entryLabel,
        string screenshotsDirectory,
        Func<CancellationToken, Task<IAndroidScreenObservation>> observe,
        Func<string, OcrGroundedSnapshot, string, CancellationToken, Task<int>>? transition = null,
        bool useAdventureTabRows = false,
        string? evidenceDirectory = null,
        bool expectChallengeStop = false)
    {
        string timestamp = DateTimeOffset.Now.ToString(
            "yyyyMMdd-HHmmss",
            System.Globalization.CultureInfo.InvariantCulture);

        string runDirectory = evidenceDirectory ?? Path.Combine(
            screenshotsDirectory,
            "Issue59ReadOnlyExplore",
            $"{timestamp}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(runDirectory);
        const string screenshotName = "baseline.png";
        Console.WriteLine($"Issue #59 read-only evidence: {runDirectory}");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));

        try
        {
            IReadOnlyList<OcrGroundedTarget> observedTargets = Array.Empty<OcrGroundedTarget>();
            var result = await runner.RunAsync(observation =>
            {
                File.WriteAllBytes(Path.Combine(runDirectory, screenshotName), observation.ImageBytes.ToArray());
                observedTargets = Issue59OcrTargetFactory.Create(observation);
                return observedTargets;
            }, timeout.Token,
            observe,
            followUpEvidenceDirectory: runDirectory,
            useAdventureTabRows: useAdventureTabRows ||
                (transition is null && entryLabel == "深淵試練"));

            // Association alone does not classify navigation roles. Apply the caller's
            // exact label only when it identifies one node in the same observation.
            var labelMatches = result.Nodes.Where(node =>
                string.Equals(node.Text?.Trim(), entryLabel, StringComparison.Ordinal)).ToArray();
            var candidates = result.Nodes.ToArray();

            if (labelMatches.Length == 1 && labelMatches[0] is
                { HasRedDot: true, IsRedDotAssociationAmbiguous: false } entry)
            {
                var badges = result.Evidence.Where(badge =>
                    !badge.IsAmbiguous && badge.CandidateNodeIds.Count == 1 &&
                    badge.CandidateNodeIds[0] == entry.Id).ToArray();

                if (badges.Length == 1)
                {
                    int index = Array.IndexOf(candidates, entry);
                    candidates[index] = entry with
                    {
                        Kind = GameUiNodeKind.Entry,
                        Confidence = badges[0].Confidence
                    };
                }
            }

            var decision = new RedDotExplorationPlanner().Plan(
                result.ObservationId, candidates, new HashSet<string>(StringComparer.Ordinal),
                actionsTaken: 0, maxActions: 1);
            bool selected = decision.Kind == ExplorationDecisionKind.SelectTarget;

            await WriteReportAsync(runDirectory, new
            {
                Mode = "ReadOnly",
                result.ObservationId,
                Screenshot = screenshotName,
                EntryLabel = entryLabel,
                LabelMatchCount = labelMatches.Length,
                Candidates = candidates.Select(node => new
                {
                    node.Id, node.Text, Kind = node.Kind.ToString(), node.HasRedDot,
                    node.IsRedDotAssociationAmbiguous, node.Confidence
                }),
                Evidence = result.Evidence.Select(badge => new
                {
                    badge.CandidateNodeIds, badge.IsAmbiguous, badge.Confidence
                }),
                Decision = decision.Kind.ToString(),
                decision.TargetId,
                decision.Reason,
                Passed = selected
            });
            if (expectChallengeStop)
            {
                int dispatchAttempts = 0;
                string? dispatchedTarget = null;
                int stopCode = await ExecuteDecisionAsync(decision, targetId =>
                {
                    dispatchAttempts++;
                    dispatchedTarget = targetId;
                    return Task.FromResult(2);
                });
                bool passed = labelMatches.Length == 1 &&
                    decision.Kind == ExplorationDecisionKind.Stop &&
                    decision.TargetId is null && dispatchAttempts == 0 && stopCode == 2;
                string report = JsonSerializer.Serialize(new
                {
                    Mode = "LocalNavigation",
                    result.ObservationId,
                    Label = entryLabel,
                    LabelMatchCount = labelMatches.Length,
                    Decision = decision.Kind.ToString(),
                    decision.Reason,
                    DispatchAttempts = dispatchAttempts,
                    DispatchedTarget = dispatchedTarget,
                    Passed = passed
                }, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(Path.Combine(runDirectory, "stop-dispatch.json"), report);
                Console.WriteLine(report);
                return passed ? 0 : 2;
            }

            return await ExecuteDecisionAsync(decision, transition is null ? null : targetId =>
            {
                if (observedTargets.Count(target => target.Id == targetId) != 1)
                    throw new InvalidOperationException("Selected target is not in the baseline OCR snapshot.");

                var snapshot = new OcrGroundedSnapshot(result.ObservationId, observedTargets);
                return transition(runDirectory, snapshot, targetId, timeout.Token);
            });
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            await WriteReportAsync(runDirectory, new
            {
                Mode = "ReadOnly",
                EntryLabel = entryLabel,
                Decision = "Stop",
                Reason = timeout.IsCancellationRequested ? "Observation timed out." : error.Message,
                Passed = false
            });
            return 2;
        }
    }

    private static Task<int> ExecuteDecisionAsync(
        ExplorationDecision decision, Func<string, Task<int>>? transition)
    {
        if (decision.Kind != ExplorationDecisionKind.SelectTarget ||
            string.IsNullOrWhiteSpace(decision.TargetId))
            return Task.FromResult(2);

        return transition is null ? Task.FromResult(0) : transition(decision.TargetId);
    }

    internal static async Task<int> RunStopDispatchRegressionAsync()
    {
        const string observationId = "issue59-stop-dispatch-regression";
        var planner = new RedDotExplorationPlanner();
        bool allPassed = true;
        foreach (bool selectable in new[] { false, true })
        {
            string label = selectable ? "深淵試練" : "挑戰";
            const string candidateId = "test-candidate";
            var candidate = new GameUiNode(candidateId, observationId,
                selectable ? GameUiNodeKind.Entry : GameUiNodeKind.Unknown,
                label, selectable, false, selectable ? 0.99 : 0);
            var decision = planner.Plan(observationId, [candidate],
                new HashSet<string>(StringComparer.Ordinal), actionsTaken: 0, maxActions: 1);

            int dispatchAttempts = 0;
            string? dispatchedTarget = null;
            int exitCode = await ExecuteDecisionAsync(decision, targetId =>
            {
                dispatchAttempts++;
                dispatchedTarget = targetId;
                return Task.FromResult(0);
            });
            bool passed = selectable
                ? decision.Kind == ExplorationDecisionKind.SelectTarget &&
                    dispatchedTarget == candidateId && dispatchAttempts == 1 && exitCode == 0
                : decision.Kind == ExplorationDecisionKind.Stop && decision.TargetId is null &&
                    dispatchedTarget is null && dispatchAttempts == 0 && exitCode == 2;
            allPassed &= passed;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                Mode = "Simulated",
                Label = label,
                Decision = decision.Kind.ToString(),
                decision.Reason,
                DispatchAttempts = dispatchAttempts,
                DispatchedTarget = dispatchedTarget,
                Passed = passed
            }));
        }
        return allPassed ? 0 : 2;
    }

    public static async Task<int> RunLocalNavigationAsync(
        string entryLabel,
        string screenshotsDirectory,
        Func<CancellationToken, Task<IAndroidScreenObservation>> observe,
        Func<string, OcrGroundedSnapshot, string, CancellationToken, Task<int>> transition)
    {
        string observationId = Guid.NewGuid().ToString("N");
        string timestamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        string directory = Path.Combine(screenshotsDirectory, "Issue59LocalNavigation", $"{timestamp}-{observationId}");
        Directory.CreateDirectory(directory);
        Console.WriteLine($"Issue #59 local navigation evidence: {directory}");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));

        OcrGroundedTarget[] matches;
        IReadOnlyList<OcrGroundedTarget> targets;
        try
        {
            var observation = await observe(timeout.Token);
            await File.WriteAllBytesAsync(Path.Combine(directory, "baseline.png"),
                observation.ImageBytes.ToArray(), timeout.Token);
            targets = Issue59OcrTargetFactory.Create(observation);
            matches = targets.Where(target =>
                string.Equals(target.Text.Trim(), entryLabel, StringComparison.Ordinal)).ToArray();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            await WriteReportAsync(directory, new
            {
                Mode = "LocalNavigation",
                ObservationId = observationId,
                EntryLabel = entryLabel,
                Decision = "Stop",
                Reason = error.Message,
                Passed = false
            });
            return 2;
        }

        var selected = matches.Length == 1 ? matches[0] : null;
        await WriteReportAsync(directory, new
        {
            Mode = "LocalNavigation",
            ObservationId = observationId,
            Screenshot = "baseline.png",
            EntryLabel = entryLabel,
            LabelMatchCount = matches.Length,
            Decision = selected is null ? "Stop" : "SelectTarget",
            TargetId = selected?.Id,
            Reason = selected is null ? "Expected exactly one source OCR match." : "Unique source OCR match.",
            Passed = selected is not null
        });
        if (selected is null)
            return 2;

        var snapshot = new OcrGroundedSnapshot(observationId, targets);
        return await transition(directory, snapshot, selected.Id, timeout.Token);
    }

    private static async Task WriteReportAsync(string directory, object report)
    {
        string json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(directory, "plan.json"), json);
        Console.WriteLine(json);
    }
}
