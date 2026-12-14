using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using OCRUtilityServices.Models;
using Issue59.Contract;
using CoordinateUtilityServices;

namespace OmniAppium.EngineUtilityServices.Services.Grounding;

/// <summary>
/// Creates OCR-grounded snapshots from OCR results.
/// </summary>
public sealed class OcrGroundedSnapshotFactory
    : IOcrGroundedSnapshotFactory
{
    /// <inheritdoc/>
    public OcrGroundedSnapshot Create(
        string snapshotId,
        OcrResult ocrResult,
        OcrEnvelope provenance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotId);
        ArgumentNullException.ThrowIfNull(ocrResult);
        ArgumentNullException.ThrowIfNull(provenance);

        if (ocrResult.Lines is null || provenance.ResolvedTextInstances is null)
        {
            throw new ArgumentException(
                "OCR result and provenance must contain non-null collections.");
        }

        var instances = provenance.ResolvedTextInstances
            .Where(x =>
                x.LocalizationStatus == "corroborated" &&
                x.CorroborationCount >= 2)
            .ToArray();

        if (ocrResult.Lines.Count != instances.Length)
        {
            throw new InvalidDataException(
                "OCR result and provenance instance counts do not match.");
        }

        var targets = new List<OcrGroundedTarget>(ocrResult.Lines.Count);
        var matchedInstances = new HashSet<int>();

        for (int index = 0; index < ocrResult.Lines.Count; index++)
        {
            var line = ocrResult.Lines[index];
            int[] matches = Enumerable.Range(0, instances.Length)
                .Where(instanceIndex =>
                {
                    OcrInstance instance = instances[instanceIndex];
                    return string.Equals(
                            line.Text,
                            instance.Text,
                            StringComparison.Ordinal) &&
                        Equals(line.Bounds, ToRectangle(instance.Bounds));
                })
                .ToArray();

            // Pair by the complete text-and-geometry evidence, never by list order.
            if (matches.Length != 1 || !matchedInstances.Add(matches[0]))
            {
                throw new InvalidDataException(
                    $"OCR snapshot target '{CreateTargetId(index)}' text=[{line.Text}] has " +
                    "missing, duplicated, or ambiguous same-run provenance association.");
            }

            OcrInstance matched = instances[matches[0]];
            if (!double.IsFinite(matched.Confidence) ||
                matched.Confidence is < 0d or > 1d)
            {
                throw new InvalidDataException(
                    $"OCR snapshot target '{CreateTargetId(index)}' has invalid same-run " +
                    $"provenance confidence '{matched.Confidence}'. Confidence must be finite and within [0, 1].");
            }

            targets.Add(new OcrGroundedTarget(
                CreateTargetId(index),
                line.Text,
                line.Bounds,
                CreateOcrInstanceId(matched),
                matched.Confidence));
        }

        if (matchedInstances.Count != instances.Length)
        {
            throw new InvalidDataException(
                "One or more OCR provenance instances were not matched.");
        }

        return new OcrGroundedSnapshot(snapshotId, targets);
    }

    private static Rectangle ToRectangle(OcrBounds bounds) => new(
        new CoordinateUtilityServices.Point(bounds.Left, bounds.Top),
        new CoordinateUtilityServices.Point(bounds.Right, bounds.Bottom));

    /// <summary>Creates a deterministic identifier from the source OCR evidence.</summary>
    private static string CreateOcrInstanceId(OcrInstance instance)
    {
        string identity = string.Join(
            "|",
            instance.Text,
            instance.Bounds.Left.ToString("R", CultureInfo.InvariantCulture),
            instance.Bounds.Top.ToString("R", CultureInfo.InvariantCulture),
            instance.Bounds.Right.ToString("R", CultureInfo.InvariantCulture),
            instance.Bounds.Bottom.ToString("R", CultureInfo.InvariantCulture),
            instance.Confidence.ToString("R", CultureInfo.InvariantCulture));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }

    /// <summary>Creates a target identifier unique within the current snapshot.</summary>
    private static string CreateTargetId(int index) => $"ocr-{index}";
}
