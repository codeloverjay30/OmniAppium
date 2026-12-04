using OpenCvSharp;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using CoordinateUtilityServices;

namespace OmniAppium.EngineUtilityServices.Services.Exploration;

/// <summary>
/// Detects circular icon boundaries from one screenshot and links them only to uniquely aligned OCR labels.
/// </summary>
public sealed class SameFrameNotificationIconDetector
{
    // OCR boxes can start a few pixels higher between observations of the same icon.
    internal static double MinimumLabelGap(double radius) => -Math.Max(10.0, radius * 0.75) - 2.0;

    /// <summary>
    /// Returns conservative icon-to-OCR links; ambiguous or missing OCR labels are never synthesized.
    /// </summary>
    public IReadOnlyList<NotificationIconTarget> Detect(
        ReadOnlyMemory<byte> screenshot,
        IReadOnlyList<OcrGroundedTarget> targets)
        => Detect(screenshot, targets, null, new HashSet<string>(StringComparer.Ordinal));

    internal IReadOnlyList<NotificationIconTarget> Detect(
        ReadOnlyMemory<byte> screenshot,
        IReadOnlyList<OcrGroundedTarget> targets,
        IReadOnlyList<RedDotEvidence>? verifiedBadges,
        HashSet<string> unresolvedTargets)
    {
        if (screenshot.IsEmpty)
            throw new ArgumentException("Screenshot bytes are required.", nameof(screenshot));
        ArgumentNullException.ThrowIfNull(targets);
        if (targets.Any(t => t is null || string.IsNullOrWhiteSpace(t.Id)) ||
            targets.GroupBy(t => t.Id, StringComparer.Ordinal).Any(g => g.Count() != 1))
            throw new ArgumentException("OCR targets must have unique non-empty identifiers.", nameof(targets));

        using Mat image = Cv2.ImDecode(screenshot.ToArray(), ImreadModes.Color);
        if (image.Empty())
            throw new InvalidOperationException("Cannot decode same-frame icon screenshot.");
        using Mat gray = new();
        using Mat blurred = new();
        Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.GaussianBlur(gray, blurred, new Size(7, 7), 1.5);

        // These bounds are intentionally conservative: small badges and large scene decorations are excluded.
        CircleSegment[] circles = Cv2.HoughCircles(
            blurred, HoughModes.Gradient, dp: 1.2, minDist: 55,
            param1: 110, param2: 38, minRadius: 28, maxRadius: 82);

        var candidates = new List<(string Id, CoordinateUtilityServices.Rectangle Bounds)>();
        foreach (CircleSegment circle in circles)
        {
            double radius = circle.Radius;
            double x = circle.Center.X - radius;
            double y = circle.Center.Y - radius;
            double diameter = radius * 2;
            if (x < 0 || y < 0 || x + diameter > image.Width || y + diameter > image.Height)
                continue;

            // The label must be directly below the icon, not merely the nearest OCR string.
            var matching = targets.Where(t =>
            {
                if (!NotificationOcrLabelClassifier.IsPrimaryLabelCandidate(t.Text))
                    return false;
                var r = t.Bounds;
                if (r.Width <= 0 || r.Height <= 0 ||
                    !double.IsFinite(r.TopLeft.X) || !double.IsFinite(r.TopLeft.Y))
                    return false;
                double labelCenter = r.TopLeft.X + r.Width / 2;
                double labelGap = r.TopLeft.Y - (y + diameter);
                return Math.Abs(labelCenter - circle.Center.X) <= Math.Min(22, radius * 0.35) &&
                       labelGap >= MinimumLabelGap(radius) && labelGap <= 36 &&
                       r.Width <= diameter * 1.8;
            }).ToArray();

            if (matching.Length == 1)
                candidates.Add((matching[0].Id,
                    CoordinateUtilityServices.Rectangle.FromXYWH(x, y, diameter, diameter)));
        }

        var resolved = new List<NotificationIconTarget>();
        foreach (var group in candidates.GroupBy(candidate => candidate.Id, StringComparer.Ordinal))
        {
            var options = group.ToArray();
            if (options.Length > 1 && verifiedBadges is not null)
            {
                var label = targets.Single(target => target.Id == group.Key).Bounds;
                options = options.Where(option =>
                    HasUniqueBadgeInIconRow(option.Bounds, label, verifiedBadges)).ToArray();
            }

            if (options.Length == 1)
                resolved.Add(new NotificationIconTarget(group.Key, options[0].Bounds));
            else
                unresolvedTargets.Add(group.Key);
        }
        return resolved;
    }

    private static bool HasUniqueBadgeInIconRow(
        CoordinateUtilityServices.Rectangle icon,
        CoordinateUtilityServices.Rectangle label,
        IReadOnlyList<RedDotEvidence> verifiedBadges)
    {
        var nearby = verifiedBadges.Where(badge =>
        {
            double tolerance = Math.Min(40, Math.Max(badge.Bounds.Width, badge.Bounds.Height) * 1.5);
            return Math.Abs(badge.Bounds.Center.X - icon.BottomRight.X) <= tolerance &&
                   Math.Abs(badge.Bounds.Center.Y - icon.TopLeft.Y) <= tolerance;
        }).ToArray();

        // A nearby badge from another row can sit above the circle's top edge.
        return nearby.Length == 1 &&
               nearby[0].Bounds.Center.Y >= icon.TopLeft.Y &&
               nearby[0].Bounds.Center.Y <= icon.Center.Y &&
               nearby[0].Bounds.Center.Y < label.TopLeft.Y;
    }
}