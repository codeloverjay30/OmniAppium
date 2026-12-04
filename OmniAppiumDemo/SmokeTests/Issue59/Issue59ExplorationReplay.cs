using System.Text.Json;
using System.Text.Json.Serialization;
using OmniAppium.EngineUtilityServices.Services.Exploration;

namespace OmniAppiumDemo.SmokeTests.Issue59;

internal static class Issue59ExplorationReplay
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length != 3 || args[1] != "--replay")
        {
            Console.Error.WriteLine("Usage: --issue59-explore --replay <fixture.json>");
            return 2;
        }

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            await using var input = File.OpenRead(args[2]);
            var replay = await JsonSerializer.DeserializeAsync<Replay>(input, options);
            if (replay?.Frames is not { Length: > 0 } || replay.MaxActions <= 0 ||
                replay.Frames.Any(frame => frame is null ||
                    string.IsNullOrWhiteSpace(frame.ObservationId) ||
                    frame.Nodes is null ||
                    frame.Nodes.Any(node => node is null ||
                        string.IsNullOrWhiteSpace(node.Id) ||
                        !string.Equals(node.ObservationId, frame.ObservationId, StringComparison.Ordinal)) ||
                    frame.Nodes.Select(node => node.Id).Distinct(StringComparer.Ordinal).Count() != frame.Nodes.Length) ||
                replay.Frames.Select(frame => frame.ObservationId).Distinct(StringComparer.Ordinal).Count() != replay.Frames.Length)
            {
                return Stop("Invalid replay fixture.", passed: false);
            }

            var planner = new RedDotExplorationPlanner();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            int actions = 0;

            foreach (var frame in replay.Frames)
            {
                // Give the planner one slot to inspect a leaf when the navigation budget is exhausted.
                var decision = planner.Plan(frame.ObservationId, frame.Nodes, visited, 0, 1);
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    frame.ObservationId,
                    decision.Kind,
                    decision.TargetId,
                    decision.Reason
                }));

                if (decision.Kind != ExplorationDecisionKind.SelectTarget)
                    return Stop(decision.Reason, passed: false);

                var target = frame.Nodes.Single(node => node.Id == decision.TargetId);
                if (target.Kind == GameUiNodeKind.Leaf)
                {
                    bool expected = frame == replay.Frames[^1] &&
                        actions > 0 && target.Id == frame.ExpectedTargetId;
                    return Stop("Leaf candidate found.", expected);
                }

                if (actions >= replay.MaxActions)
                    return Stop("Action budget exhausted.", passed: false);

                // The recorded transition represents the expected outcome of a simulated action.
                if (target.Id != frame.ExpectedTargetId || frame == replay.Frames[^1])
                    return Stop("Recorded transition does not match the planned target.", passed: false);

                visited.Add(target.Id);
                actions++;
            }

            return Stop("Replay ended without a leaf candidate.", passed: false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return Stop(error.Message, passed: false);
        }
    }

    private static int Stop(string reason, bool passed)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { Mode = "Replay", StopReason = reason, Passed = passed }));
        return passed ? 0 : 2;
    }

    private sealed record Replay(int MaxActions, Frame[] Frames);

    private sealed record Frame(string ObservationId, GameUiNode[] Nodes, string ExpectedTargetId);
}
