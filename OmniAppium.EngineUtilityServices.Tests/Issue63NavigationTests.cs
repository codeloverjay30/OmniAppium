using FluentAssertions;
using OCRUtilityServices.Models;
using OmniAppiumDemo.SmokeTests.Issue63;
using Point = CoordinateUtilityServices.Point;
using Rectangle = CoordinateUtilityServices.Rectangle;

namespace OmniAppium.EngineUtilityServices.Tests;

public sealed class Issue63NavigationTests
{
    private static readonly string Route = File.ReadAllText(Path.Combine(
        AppContext.BaseDirectory, "issue63.route.json"));

    private static Issue63Navigation.Step Trial => Issue63Navigation.ParseRoute(Route).Steps[1];

    private static OcrTextLine Line(string text, int x, int y) =>
        new(text, new Rectangle(new Point(x, y), new Point(x + 200, y + 30)));

    private static List<OcrTextLine> Board(int today)
    {
        string[] titles = ["魏國試練：347層", "蜀國試練：472層", "群雄試練", "吳國試練 : 388 層"];
        string[] states = ["今日開啟", "明天開啟", "兩天後開啟", "三天後開啟"];
        (int X, int Y)[] positions = [(380, 425), (380, 810), (1720, 425), (1720, 810)];
        var lines = new List<OcrTextLine>();
        for (int i = 0; i < positions.Length; i++)
        {
            var (x, y) = positions[i];
            lines.Add(Line(states[(i - today + 4) % 4], x, y));
            lines.Add(Line(titles[i], x, y + 55));
        }
        return lines;
    }

    [Theory]
    [InlineData(0, "魏國試練")]
    [InlineData(1, "蜀國試練")]
    [InlineData(2, "群雄試練")]
    [InlineData(3, "吳國試練")]
    public void SelectsTodaysLabelAndBindsItsTitle(int today, string title)
    {
        var card = Trial;
        var lines = Board(today);
        var match = Issue63Navigation.ResolveTarget(card, lines.AsEnumerable().Reverse());
        (match?.Step.Target).Should().Be(title);
        (match?.Step.Destination).Should().Be(title);
        (match?.Line).Should().BeSameAs(lines[today * 2 + 1]);
        (match?.Step.TargetRegion).Should().Be(card.TrialRegions![today]);
        card.Target.Should().BeEmpty();
    }

    [Fact]
    public void FollowsScreenNotSlotOrCalendar()
    {
        var lines = Board(0);
        lines[0] = Line("今日開放", 380, 425);
        lines[1] = Line("吳國試練", 380, 480);
        lines[7] = Line("魏國試練", 1720, 865);
        var match = Issue63Navigation.ResolveTarget(Trial, lines);
        (match?.Step.Destination).Should().Be("吳國試練");
    }

    [Theory]
    [InlineData(0, "明天開啟")]
    [InlineData(2, "今日開啟")]
    [InlineData(4, "狀態不明")]
    [InlineData(0, "非今日開啟")]
    [InlineData(1, "開始挑戰")]
    [InlineData(1, "魏國試練：2層獎勵")]
    [InlineData(1, "蜀國試練")]
    public void AmbiguousOrInvalidEvidenceStops(int index, string value)
    {
        var lines = Board(0);
        lines[index] = new OcrTextLine(value, lines[index].Bounds);
        Issue63Navigation.ResolveTarget(Trial, lines).Should().BeNull();
    }

    [Fact]
    public void StatusFromAnotherCardCannotAuthorizeClick()
    {
        var lines = Board(0);
        lines[0] = Line("今日開啟", 380, 810);
        Issue63Navigation.ResolveTarget(Trial, lines).Should().BeNull();
    }

    [Theory]
    [InlineData("魏國試練", "吳國試練")]
    [InlineData("魏國試練", "開始挑戰")]
    [InlineData("挑戰", "開始挑戰")]
    [InlineData("1545", "190")]
    [InlineData("TrialRegions", "MissingRegions")]
    public void InvalidOrUnsafeRouteIsRejected(string from, string to)
    {
        Action parse = () => Issue63Navigation.ParseRoute(Route.Replace(from, to));
        parse.Should().Throw<InvalidDataException>().WithMessage("Expected *");
    }

    [Fact]
    public void SingleCountryFilterCannotSelectTomorrowsCard()
    {
        var card = Trial with { TrialTitles = ["蜀國試練"] };
        Issue63Navigation.ResolveTarget(card, Board(0)).Should().BeNull();
        var match = Issue63Navigation.ResolveTarget(card, Board(1));
        (match?.Step.Destination).Should().Be("蜀國試練");
    }
}
