using FluentAssertions;
using Moq;
using OCRUtilityServices.Models;
using Issue59.Contract;
using OmniAppium.EngineUtilityService.Services.Screenshots;
using OmniAppium.EngineUtilityServices.Models.Observation;
using OmniAppium.EngineUtilityServices.Models.Stability;
using OmniAppium.EngineUtilityServices.Services.OCR;
using OmniAppium.EngineUtilityServices.Services.Observation;
using OmniAppium.EngineUtilityServices.Services.Stability;

namespace OmniAppium.EngineUtilityServices.Tests;

public sealed class AndroidScreenObservationPixelOnlyTests
{
    private static readonly byte[] ValidPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAIAAAD8GO2jAAAAKUlEQVR4nO3NMQEAAAjDMMC/52ECvlRA00nqs3m9AwAAAAAAAAAAgMMWx/EDPS4YA2MAAAAASUVORK5CYII=");

    [Fact]
    public async Task ObserveAsync_WhenTargetStabilityIsDisabled_UsesPixelStabilityThenFullScreenOcr()
    {
        var screenshots = new Mock<IScreenshotService>(MockBehavior.Strict);
        var ocr = new Mock<IAndroidScreenOcrService>(MockBehavior.Strict);
        var envelope = new OcrEnvelope(
            "1.0.0", 32, 32, "original_image_pixels", [], []);

        screenshots.Setup(service => service.CaptureScreenshotBytes(null))
            .Returns(ValidPng);
        ocr.Setup(service => service.RecognizeWithProvenanceAsync(
                It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OcrRecognitionResult(
                new OcrResult("畫面文字", Array.Empty<OcrTextLine>()), envelope));

        var options = new ScreenObservationStabilityOptions
        {
            Region = new NormalizedScreenRegion(0, 0, 1, 1),
            TargetText = "任務",
            RequireOcrTargetForStability = false,
            RequiredConsecutiveMatches = 2,
            SampleInterval = TimeSpan.Zero,
            Timeout = TimeSpan.FromSeconds(1)
        };
        var sut = new AndroidScreenObservationService(
            screenshots.Object,
            ocr.Object,
            Mock.Of<IAndroidScreenStabilityGuard>(),
            new ScreenStabilityOptions(),
            new ScreenFrameDifferenceAnalyzer(),
            new OcrTargetStabilityEvaluatorFactory(),
            new OcrObservationLineNormalizer(),
            options);

        IAndroidScreenObservation result = await sut.ObserveAsync();

        result.OcrResult.Text.Should().Be("畫面文字");
        screenshots.Verify(service => service.CaptureScreenshotBytes(null), Times.Exactly(3));
        ocr.Verify(service => service.RecognizeWithProvenanceAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<CancellationToken>()), Times.Once);
        ocr.Verify(service => service.RecognizeRegionAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<CoordinateUtilityServices.Rectangle>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
