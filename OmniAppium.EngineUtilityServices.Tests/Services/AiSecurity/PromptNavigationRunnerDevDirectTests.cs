using System.IO.Abstractions;
using AiUtility.GeminiUtilityServices.Models;
using AiUtility.GeminiUtilityServices.Services;
using CoordinateUtilityServices;
using FluentAssertions;
using Moq;
using OmniAppium.ConfigUtilityServices.Models;
using OmniAppium.EngineUtilityServices.Models.Observation;
using OmniAppium.EngineUtilityServices.Services.Grounding;
using OmniAppium.EngineUtilityServices.Services.OCR;
using OmniAppium.EngineUtilityServices.Services.Observation;
using OmniAppium.EngineUtilityServices.Services.Planner;
using OmniAppiumDemo.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Formats.Png;
using Rectangle = CoordinateUtilityServices.Rectangle;

namespace OmniAppium.EngineUtilityServices.Tests.Services.AiSecurity;

public sealed class PromptNavigationRunnerDevDirectTests : IDisposable
{
    private readonly string _evidence = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

#if DEBUG
    [Fact]
    public async Task Debug_direct_mode_taps_current_grounded_target_and_writes_round_evidence()
    {
        var observations = CreateObservations(Screen("試練塔", 2340, 1080), Screen("試練塔", 2340, 1080),
            Screen("戰前準備", 2340, 1080));
        var (scopes, snapshot) = CreateScopes("試練塔");
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        int taps = 0;
        double tapX = 0, tapY = 0;
        int width = 0, height = 0;
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence,
            (x, y, w, h, _) => { taps++; tapX=x; tapY=y; width=w; height=h; return Task.CompletedTask; });

        Func<Task> act = () => sut.RunAsync(Job(), 1, TimeSpan.FromSeconds(5));
        await act.Should().NotThrowAsync();

        taps.Should().Be(1);
        tapX.Should().Be(200);
        tapY.Should().Be(125);
        (width, height).Should().Be((2340, 1080));
        snapshot.Targets.Should().ContainSingle();
        var round = Directory.GetDirectories(_evidence, "round-01", SearchOption.AllDirectories).Single();
        foreach (var file in new[] { "source.png", "proposal.json", "approval-bypassed.txt", "before.png", "after-1.png" })
            File.Exists(Path.Combine(round, file)).Should().BeTrue(file);
    }

    [Fact]
    public async Task Debug_direct_mode_allows_unrelated_ocr_text_to_change_when_target_geometry_is_stable()
    {
        var observations = CreateObservations(
            Screen("試練塔", 2340, 1080, "00:09:51"),
            Screen("試練塔", 2340, 1080, "00:12:08"),
            Screen("戰前準備", 2340, 1080));
        var (scopes, _) = CreateScopes("試練塔");
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        int taps = 0;
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence, (_, _, _, _, _) => { taps++; return Task.CompletedTask; });

        Func<Task> act = () => sut.RunAsync(Job(), 1, TimeSpan.FromSeconds(5));
        await act.Should().NotThrowAsync();

        taps.Should().Be(1);
    }

    [Fact]
    public async Task Debug_direct_mode_rechecks_target_region_when_full_screen_ocr_misses_it()
    {
        var observations = CreateObservations(
            Screen("試練塔", 2340, 1080),
            Screen("其他動態文字", 2340, 1080),
            Screen("戰前準備", 2340, 1080));
        var (scopes, _) = CreateScopes("試練塔");
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        var targetOcr = new Mock<IAndroidScreenOcrService>(MockBehavior.Strict);
        targetOcr.Setup(service => service.RecognizeRegionAsync(
                It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<Rectangle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OCRUtilityServices.Models.OcrResult("試練塔", new[]
            {
                new OCRUtilityServices.Models.OcrTextLine("試練塔", Rectangle.FromXYWH(100, 100, 200, 50))
            }));
        int taps = 0;
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence,
            (_, _, _, _, _) => { taps++; return Task.CompletedTask; }, targetOcr.Object);

        Func<Task> act = () => sut.RunAsync(Job(), 1, TimeSpan.FromSeconds(5));
        await act.Should().NotThrowAsync();

        taps.Should().Be(1);
        targetOcr.Verify(service => service.RecognizeRegionAsync(
            It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<Rectangle>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("儲值")]
    [InlineData("NT$")]
    public async Task Debug_direct_mode_refuses_payment_targets_before_dispatch(string text)
    {
        var observations = CreateObservations(Screen(text, 2340, 1080));
        var (scopes, _) = CreateScopes(text);
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        int taps = 0;
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence, (_, _, _, _, _) => { taps++; return Task.CompletedTask; });

        Func<Task> act = () => sut.RunAsync(Job(), 1, TimeSpan.FromSeconds(5));
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*refused a payment-related target*");
        taps.Should().Be(0);
        scopes.Verify(x => x.CreateAsync(It.IsAny<IAndroidScreenObservation>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Debug_direct_mode_aborts_when_screenshot_dimensions_change()
    {
        var observations = CreateObservations(Screen("試練塔", 2340, 1080), Screen("試練塔", 1080, 2340));
        var (scopes, _) = CreateScopes("試練塔");
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        int taps = 0;
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence, (_, _, _, _, _) => { taps++; return Task.CompletedTask; });

        Func<Task> act = () => sut.RunAsync(Job(), 1, TimeSpan.FromSeconds(5));
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*screen or selected target changed*");
        taps.Should().Be(0);
    }
#endif

    [Fact]
    public async Task Missing_direct_delegate_keeps_waiting_for_signed_approval()
    {
        var observations = CreateObservations(Screen("試練塔", 2340, 1080));
        var (scopes, _) = CreateScopes("試練塔");
        var gemini = CreateGemini("""{"Action":"Click","TargetId":"target","ExpectedTitle":"戰前準備"}""");
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var sut = new PromptNavigationRunner(observations.Object, scopes.Object, null, gemini.Object,
            new FileSystem(), _evidence);

        Func<Task> act = () => sut.RunAsync(Job(cancellation.Token), 1, TimeSpan.FromSeconds(5));
        await act.Should().ThrowAsync<OperationCanceledException>();
        observations.Verify(x => x.ObserveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private (Mock<IOcrGroundedPlannerExecutionScopeFactory> Factory, OcrGroundedSnapshot Snapshot)
        CreateScopes(string text)
    {
        var target = new OcrGroundedTarget("target", text, Rectangle.FromXYWH(100, 100, 200, 50), "ocr", 0.999);
        var snapshot = new OcrGroundedSnapshot("snapshot", new[] { target });
        var scope = new Mock<IOcrGroundedPlannerExecutionScope>();
        scope.SetupGet(x => x.Snapshot).Returns(snapshot);
        var factory = new Mock<IOcrGroundedPlannerExecutionScopeFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(It.IsAny<IAndroidScreenObservation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(scope.Object);
        return (factory, snapshot);
    }

    private static Mock<IAndroidScreenObservationService> CreateObservations(params AndroidScreenObservation[] frames)
    {
        var mock = new Mock<IAndroidScreenObservationService>(MockBehavior.Strict);
        var queue = new Queue<AndroidScreenObservation>(frames);
        mock.Setup(x => x.ObserveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count == 0 ? frames[^1] : queue.Dequeue());
        return mock;
    }

    private static AndroidScreenObservation Screen(string text, int width, int height, params string[] additionalTexts)
    {
        using var image = new Image<Rgba32>(width, height);
        using var stream = new MemoryStream();
        image.Save(stream, new PngEncoder());
        var lines = new List<OCRUtilityServices.Models.OcrTextLine>
        {
            new(text, Rectangle.FromXYWH(100, text == "戰前準備" ? 40 : 100, 200, 50))
        };
        lines.AddRange(additionalTexts.Select((value, index) =>
            new OCRUtilityServices.Models.OcrTextLine(value,
                Rectangle.FromXYWH(500 + index * 120, 300, 100, 30))));
        return new AndroidScreenObservation(stream.ToArray(),
            new OCRUtilityServices.Models.OcrResult(string.Join(" ", lines.Select(line => line.Text)), lines));
    }

    private static Mock<IGeminiApiClient> CreateGemini(string proposal)
    {
        var response = new GeminiResponse
        {
            Candidates = [new GeminiCandidate { Content = new GeminiMessage { Parts = [new GeminiPart { Text = proposal }] } }]
        };
        var mock = new Mock<IGeminiApiClient>(MockBehavior.Strict);
        mock.Setup(x => x.GenerateContentAsync(It.IsAny<GeminiGenerateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return mock;
    }

    private static GeminiJob Job(CancellationToken token = default) => new()
    {
        Prompt = "完成標題「戰前準備」",
        Timeout = 10000
    };

    public void Dispose()
    {
        if (Directory.Exists(_evidence))
            Directory.Delete(_evidence, recursive: true);
    }
}
