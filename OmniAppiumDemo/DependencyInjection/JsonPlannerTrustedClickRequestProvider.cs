using System.IO.Abstractions;
using System.Text.Json.Serialization;
using System.Text.Json;
using CoordinateUtilityServices;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Services.Planner;

namespace OmniAppiumDemo.DependencyInjection;

/// <summary>
/// Reads externally signed planner click requests without issuing approvals.
/// </summary>
public sealed class JsonPlannerTrustedClickRequestProvider : IPlannerTrustedClickRequestProvider
{
    private static readonly JsonSerializerOptions RequestJsonOptions = CreateRequestJsonOptions();
    private readonly IFileSystem _fileSystem;
    private readonly string _requestPath;

    /// <summary>
    /// Initializes an external JSON approval reader.
    /// </summary>
    public JsonPlannerTrustedClickRequestProvider(IFileSystem fileSystem, string requestPath)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
        _requestPath = requestPath;
    }

    /// <summary>
    /// Loads an approved request and binds it to the exact current planner snapshot.
    /// </summary>
    public async Task<TrustedGroundedClickRequest> GetApprovedRequestAsync(
        OcrGroundedSnapshot snapshot,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_fileSystem.File.Exists(_requestPath))
            throw new InvalidOperationException("External planner approval request is unavailable.");

        TrustedGroundedClickRequest request;
        try
        {
            await using Stream stream = _fileSystem.File.OpenRead(_requestPath);
            request = await JsonSerializer.DeserializeAsync<TrustedGroundedClickRequest>(
                stream, RequestJsonOptions, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("External planner approval request is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("External planner approval JSON is invalid.", ex);
        }

        if (request.Approval is null ||
            request.Snapshot is null ||
            request.Snapshot.Targets is null ||
            snapshot.Targets is null ||
            !string.Equals(request.TargetId, targetId, StringComparison.Ordinal) ||
            !string.Equals(request.Snapshot.SnapshotId, snapshot.SnapshotId, StringComparison.Ordinal) ||
            request.Snapshot.Targets.Count != snapshot.Targets.Count ||
            !request.Snapshot.Targets.SequenceEqual(snapshot.Targets))
        {
            throw new InvalidOperationException(
                "External planner approval does not match the current snapshot and target.");
        }

        // The trusted click service must still verify the signature, evidence digests,
        // freshness, and irreversible single-use claim before dispatch.
        return request with { Snapshot = snapshot };
    }

    /// <summary>Creates JSON settings that preserve coordinate geometry in review requests.</summary>
    private static JsonSerializerOptions CreateRequestJsonOptions()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new RectangleJsonConverter());
        return options;
    }

    /// <summary>Reads and writes the immutable coordinate rectangle value object.</summary>
    private sealed class RectangleJsonConverter : JsonConverter<Rectangle>
    {
        public override Rectangle Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            using JsonDocument document = JsonDocument.ParseValue(ref reader);
            JsonElement root = document.RootElement;
            JsonElement topLeft = GetProperty(root, "TopLeft");
            JsonElement bottomRight = GetProperty(root, "BottomRight");
            return new Rectangle(
                new CoordinateUtilityServices.Point(ReadNumber(topLeft, "X"), ReadNumber(topLeft, "Y")),
                new CoordinateUtilityServices.Point(ReadNumber(bottomRight, "X"), ReadNumber(bottomRight, "Y")));
        }

        public override void Write(Utf8JsonWriter writer, Rectangle value,
            JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("TopLeft");
            writer.WriteStartObject();
            writer.WriteNumber("X", value.TopLeft.X);
            writer.WriteNumber("Y", value.TopLeft.Y);
            writer.WriteEndObject();
            writer.WritePropertyName("BottomRight");
            writer.WriteStartObject();
            writer.WriteNumber("X", value.BottomRight.X);
            writer.WriteNumber("Y", value.BottomRight.Y);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        private static JsonElement GetProperty(JsonElement element, string name)
        {
            foreach (JsonProperty property in element.EnumerateObject())
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    return property.Value;
            throw new JsonException($"Rectangle is missing '{name}'.");
        }

        private static double ReadNumber(JsonElement element, string name)
        {
            foreach (JsonProperty property in element.EnumerateObject())
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                    property.Value.TryGetDouble(out double value))
                    return value;
            throw new JsonException($"Rectangle coordinate '{name}' is missing or invalid.");
        }
    }
}
