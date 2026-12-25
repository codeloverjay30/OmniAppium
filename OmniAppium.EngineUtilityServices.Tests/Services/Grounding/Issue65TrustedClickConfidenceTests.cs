using CoordinateUtilityServices;
using FluentAssertions;
using Moq;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using OCRUtilityServices.Paddle.Python;
using OCRUtilityServices.Services;
using OCRUtilityServices.Models;
using OmniAppium.EngineUtilityServices.Services.Click;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Services.OCR;
using OmniAppiumDemo.DependencyInjection;
using OmniAppiumDemo.Configuration;
using LoggerFactoryUtilityServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using TransversalUtilityServices;
using Issue59.Contract;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Rectangle = CoordinateUtilityServices.Rectangle;

namespace OmniAppium.EngineUtilityServices.Tests.Services.Grounding;

public sealed class Issue65TrustedClickConfidenceTests
{
    [Fact]
    public void Snapshot_factory_rejects_missing_provenance()
    {
        var result = new OcrResult(string.Empty, Array.Empty<OcrTextLine>());

        Action act = () => new OcrGroundedSnapshotFactory().Create("s1", result, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("provenance");
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task Trusted_path_rejects_non_finite_target_confidence_without_dispatch(double confidence)
    {
        var click = new Mock<IClickService>(MockBehavior.Strict);
        var authorization = new Mock<ITrustedReviewIntegrityAuthorizationService>(MockBehavior.Strict);
        var gate = new Mock<ITrustedApprovalExecutionGate>(MockBehavior.Strict);
        var freshness = new OcrGroundedSnapshotFreshnessGuard();
        var snapshot = new OcrGroundedSnapshot("non-finite", new[]
        {
            new OcrGroundedTarget("target", "Continue", Rectangle.FromXYWH(1, 2, 3, 4), "ocr", confidence)
        });
        freshness.MarkCurrent(snapshot.SnapshotId);
        var approval = new TrustedReviewApprovalEvidence("r", "k", "d1", "d2", "d3",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(1), "signature");
        var request = new TrustedGroundedClickRequest(snapshot, "target", approval,
            "review", "annotation", "screenshot", "d1", "d2", "d3");
        var sut = new TrustedGroundedClickService(click.Object, freshness,
            authorization.Object, gate.Object);

        Func<Task> act = () => sut.ClickAsync(request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*invalid confidence provenance*");
        authorization.Verify(x => x.AuthorizeAsync(It.IsAny<TrustedReviewApprovalEvidence>(),
            It.IsAny<string>(), It.IsAny<float>(), It.IsAny<Rectangle>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        click.Verify(x => x.ClickAbsolute(It.IsAny<double>(), It.IsAny<double>()), Times.Never);
    }

    [Fact]
    public void Snapshot_factory_associates_confidence_by_text_and_bounds_not_list_order()
    {
        var firstBounds = Rectangle.FromXYWH(1, 2, 30, 12);
        var secondBounds = Rectangle.FromXYWH(50, 60, 40, 15);
        var result = new OcrResult("Continue Back", new[]
        {
            new OcrTextLine("Continue", firstBounds),
            new OcrTextLine("Back", secondBounds)
        });
        var provenance = new OcrEnvelope("1", 200, 200, "source-image", new[]
        {
            new OcrInstance("Back", 0.85, new OcrBounds(50, 60, 90, 75),
                "ocr", "corroborated", 2),
            new OcrInstance("Continue", 0.999, new OcrBounds(1, 2, 31, 14),
                "ocr", "corroborated", 2)
        }, Array.Empty<OcrInstance>());

        var snapshot = new OcrGroundedSnapshotFactory().Create("s1", result, provenance);

        snapshot.Targets[0].Confidence.Should().Be(0.999);
        snapshot.Targets[1].Confidence.Should().Be(0.85);
        snapshot.Targets.Select(target => target.OcrInstanceId)
            .Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Existing_image_runs_python_provenance_through_json_provider_and_trusted_click()
    {
        string repositoryRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", ".."));
        string configDirectory = Path.Combine(repositoryRoot, "OmniAppiumDemo");
        string environmentPath = Path.Combine(configDirectory, "ocr.environment.local.json5");
        if (!File.Exists(environmentPath))
            environmentPath = Path.Combine(configDirectory, "ocr.environment.config.json5");
        using var loggerFactory = LoggerFactory.Create(_ => { });
        var loggerFactoryService = new LoggerFactoryBaseUtilityService(loggerFactory);
        var options = PythonOcrOptionsLoader.Load(
            Path.Combine(configDirectory, "ocr.config.json5"),
            environmentPath,
            loggerFactoryService,
            new DFSTransversalService());

        string imagePath = Path.Combine(repositoryRoot,
            "TestData", "Issue59", "01-baseline", "original.png");
        var fileSystem = new System.IO.Abstractions.FileSystem();
        byte[] sourceImage = fileSystem.File.ReadAllBytes(imagePath);
        using var crop = SixLabors.ImageSharp.Image.Load<Rgb24>(sourceImage);
        crop.Mutate(operation => operation.Crop(
            new SixLabors.ImageSharp.Rectangle(1750, 200, 230, 120)));
        using var imageStream = new MemoryStream();
        crop.SaveAsPng(imageStream);

        Console.WriteLine($"[Issue67] ConfigDirectory={configDirectory}");
        Console.WriteLine($"[Issue67] PythonExecutable={options.PythonExecutable}");
        Console.WriteLine($"[Issue67] BridgeScript={options.ScriptPath}");
        Console.WriteLine($"[Issue67] TimeoutSeconds={options.Timeout.TotalSeconds}");
        Console.WriteLine($"[Issue67] Image={imagePath}; Crop={crop.Width}x{crop.Height}");

        using var services = new ServiceCollection().AddLogging()
            .AddProductionOcrServices(options).BuildServiceProvider();
        var ocr = services.GetRequiredService<IOCRUtilityService>();
        ocr.Should().BeSameAs(services.GetRequiredService<IProvenanceAwareOcrUtilityService>());
        var androidOcr = new AndroidScreenOcrService(
            Mock.Of<OmniAppium.EngineUtilityService.Services.Screenshots.IScreenshotService>(),
            ocr,
            Mock.Of<LoggerFactoryUtilityServices.ILoggerFactoryBaseUtilityService>());
        OcrRecognitionResult recognition = await androidOcr.RecognizeWithProvenanceAsync(
            imageStream.ToArray(), TestContext.Current.CancellationToken);
        Console.WriteLine($"[Issue67] OCR text={recognition.Result.Text}");
        foreach (var line in recognition.Result.Lines)
            Console.WriteLine($"[Issue67] OCR line={line.Text}; Bounds=({line.Bounds.TopLeft.X}, {line.Bounds.TopLeft.Y})-({line.Bounds.BottomRight.X}, {line.Bounds.BottomRight.Y})");
        Console.WriteLine("[Issue67] Provenance=" + JsonSerializer.Serialize(
            recognition.Provenance, new JsonSerializerOptions
            {
                WriteIndented = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
            }));

        OcrGroundedSnapshot snapshot = new OcrGroundedSnapshotFactory().Create(
            "issue65-existing-image", recognition.Result, recognition.Provenance);
        Console.WriteLine($"[Issue67] Snapshot targets={snapshot.Targets.Count()}");
        foreach (var item in snapshot.Targets)
            Console.WriteLine($"[Issue67] Target={item.Text}; Confidence={item.Confidence}; Bounds=({item.Bounds.TopLeft.X}, {item.Bounds.TopLeft.Y})-({item.Bounds.BottomRight.X}, {item.Bounds.BottomRight.Y})");

        OcrGroundedTarget target = snapshot.Targets.Should().ContainSingle(
            item => item.Text == "限時禮包").Which;
        target.Confidence.Should().BeGreaterThan(0.99);

        var approval = new TrustedReviewApprovalEvidence("reviewer", "key", "r", "a", "s",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(1), "signature");
        string requestJson = JsonSerializer.Serialize(new
        {
            Snapshot = snapshot,
            TargetId = target.Id,
            Approval = approval,
            ReviewPath = "review",
            AnnotationPath = "annotation",
            ScreenshotPath = "screenshot",
            TrustedReviewSha256 = "r",
            TrustedAnnotationSha256 = "a",
            TrustedScreenshotSha256 = "s",
            Confidence = 0.85
        });
        var requestFiles = new MockFileSystem();
        requestFiles.AddFile("request.json", new MockFileData(requestJson));
        var requestProvider = new JsonPlannerTrustedClickRequestProvider(
            requestFiles, "request.json");
        TrustedGroundedClickRequest request = await requestProvider
            .GetApprovedRequestAsync(snapshot, target.Id, TestContext.Current.CancellationToken);

        var click = new Mock<IClickService>(MockBehavior.Strict);
        click.Setup(service => service.ClickAbsolute(It.IsAny<double>(), It.IsAny<double>()));
        var authorization = new CapturingGroundedClickAuthorizationService();
        var gate = new Mock<ITrustedApprovalExecutionGate>(MockBehavior.Strict);
        gate.Setup(service => service.ExecuteAsync(
                It.IsAny<TrustedReviewApprovalEvidence>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((TrustedReviewApprovalEvidence _, string _, string _, string _,
                Func<CancellationToken, Task> operation, CancellationToken token) => operation(token));
        var freshness = new OcrGroundedSnapshotFreshnessGuard();
        freshness.MarkCurrent(snapshot.SnapshotId);
        var trustedClick = new TrustedGroundedClickService(
            click.Object, freshness, authorization, gate.Object);

        await trustedClick.ClickAsync(request, TestContext.Current.CancellationToken);

        authorization.ReceivedConfidence.Should().Be(checked((float)target.Confidence));
        click.Verify(service => service.ClickAbsolute(It.IsAny<double>(), It.IsAny<double>()),
            Times.Once);
    }

    [Theory]
    [InlineData(true, TrustedClickExecutionStatus.RejectedBeforeConsumption)]
    [InlineData(false, TrustedClickExecutionStatus.RejectedAlreadyConsumed)]
    public async Task High_confidence_cannot_override_stale_snapshot_or_consumed_approval(
        bool stale, TrustedClickExecutionStatus expected)
    {
        var click = new Mock<IClickService>(MockBehavior.Strict);
        var gate = new Mock<ITrustedApprovalExecutionGate>(MockBehavior.Strict);
        var authorization = new CapturingGroundedClickAuthorizationService();
        var snapshot = new OcrGroundedSnapshot("original", new[]
        {
            new OcrGroundedTarget("target", "Continue", Rectangle.FromXYWH(1, 2, 30, 12), "ocr", 0.999)
        });
        var freshness = new OcrGroundedSnapshotFreshnessGuard();
        freshness.MarkCurrent(snapshot.SnapshotId);
        if (stale)
            freshness.MarkCurrent("newer");
        var now = DateTimeOffset.UtcNow;
        var approval = new TrustedReviewApprovalEvidence("reviewer", "key", "r", "a", "s",
            now, now.AddMinutes(1), "signature");
        var request = new TrustedGroundedClickRequest(snapshot, "target", approval,
            "review", "annotation", "screenshot", "r", "a", "s");
        gate.Setup(x => x.ExecuteAsync(approval, "r", "a", "s",
                It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Approval has already been claimed."));
        var sut = new TrustedGroundedClickService(click.Object, freshness, authorization, gate.Object);

        var outcome = await sut.ExecuteWithOutcomeAsync(request, TestContext.Current.CancellationToken);

        outcome.Status.Should().Be(expected);
        outcome.DispatchAttempted.Should().BeFalse();
        authorization.ReceivedConfidence.Should().Be(stale ? null : 0.999f);
        gate.Verify(x => x.ExecuteAsync(approval, "r", "a", "s",
            It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()),
            stale ? Times.Never() : Times.Once());
        click.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0.85, 0.999, false)]
    [InlineData(0.999, 0.999, true)]
    [InlineData(0.999, 0.85, true)]
    [InlineData(0.99, 0.999, false)]
    public async Task Trusted_path_uses_target_confidence_and_only_clicks_when_authorized(
        double ocrConfidence, double externalConfidence, bool accepted)
    {
        var authorization = new CapturingGroundedClickAuthorizationService();
        var click = new Mock<IClickService>(MockBehavior.Strict);
        click.Setup(x => x.ClickAbsolute(It.IsAny<double>(), It.IsAny<double>()));
        var gate = new Mock<ITrustedApprovalExecutionGate>(MockBehavior.Strict);
        gate.Setup(x => x.ExecuteAsync(It.IsAny<TrustedReviewApprovalEvidence>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((TrustedReviewApprovalEvidence _, string _, string _, string _,
                Func<CancellationToken, Task> operation, CancellationToken token) => operation(token));

        var freshness = new OcrGroundedSnapshotFreshnessGuard();
        var snapshot = new OcrGroundedSnapshot("snapshot-1", new[]
        {
            new OcrGroundedTarget("target-1", "Continue",
                Rectangle.FromXYWH(1, 2, 30, 12), "source-1", ocrConfidence)
        });
        freshness.MarkCurrent(snapshot.SnapshotId);
        var approval = new TrustedReviewApprovalEvidence("reviewer", "key", "r", "a", "s",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(1), "signature");
        var externalJson = JsonSerializer.Serialize(new
        {
            Snapshot = snapshot,
            TargetId = "target-1",
            Approval = approval,
            ReviewPath = "review",
            AnnotationPath = "annotation",
            ScreenshotPath = "screenshot",
            TrustedReviewSha256 = "r",
            TrustedAnnotationSha256 = "a",
            TrustedScreenshotSha256 = "s",
            Confidence = externalConfidence
        });
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile("request.json", new MockFileData(externalJson));
        var requestProvider = new JsonPlannerTrustedClickRequestProvider(fileSystem, "request.json");
        TrustedGroundedClickRequest request = await requestProvider
            .GetApprovedRequestAsync(snapshot, "target-1");
        var sut = new TrustedGroundedClickService(click.Object, freshness,
            authorization, gate.Object);

        Func<Task> act = () => sut.ClickAsync(request);
        if (accepted)
            await act.Should().NotThrowAsync();
        else
            await act.Should().ThrowAsync<InvalidOperationException>();

        authorization.ReceivedConfidence.Should().Be(checked((float)ocrConfidence));
        click.Verify(x => x.ClickAbsolute(It.IsAny<double>(), It.IsAny<double>()),
            accepted ? Times.Once : Times.Never);
    }

    private sealed class CapturingGroundedClickAuthorizationService
        : ITrustedReviewIntegrityAuthorizationService
    {
        private readonly IGroundedClickValidator _validator = new GroundedClickValidator();

        public float? ReceivedConfidence { get; private set; }

        public Task<(double X, double Y)> AuthorizeAsync(
            TrustedReviewApprovalEvidence approval,
            string recognizedText,
            float confidence,
            Rectangle detectedTextBounds,
            string reviewPath,
            string annotationPath,
            string screenshotPath,
            string trustedReviewSha256,
            string trustedAnnotationSha256,
            string trustedScreenshotSha256,
            CancellationToken cancellationToken = default)
        {
            ReceivedConfidence = confidence;
            Rectangle buttonBounds = Rectangle.FromXYWH(
                0, 0,
                Math.Max(100, Math.Ceiling(detectedTextBounds.BottomRight.X + 20)),
                Math.Max(100, Math.Ceiling(detectedTextBounds.BottomRight.Y + 20)));
            (double x, double y) = _validator.Validate(
                recognizedText, confidence, detectedTextBounds,
                recognizedText, detectedTextBounds, buttonBounds,
                (int)buttonBounds.BottomRight.X, (int)buttonBounds.BottomRight.Y,
                isReviewed: true, minimumInset: 0);
            return Task.FromResult((x, y));
        }
    }
}
