using System;
using System.Net.Http;
using System.Threading.Tasks;
using AppCliTools.LibDataInput;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsole.ToolCommands;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CrawlerConsole.Tests.ToolCommands;

//Inputer.AnswerYesToAll answers the y/n questions without reading the console. The crawl mode menu needs a real
//console (window size, Console.ReadKey) and the test host has none, so Run stops there and returns false: the
//TestOnePage request built from the answers cannot be reached without faking console keys
[Collection(ConsoleCaptureCollection.Name)]
public sealed class OnePageCrawlerRunnerApiClientToolCommandTests : IDisposable
{
    private const string TaskName = "TaskA";
    private const string PageUrl = "https://example.com/page";
    private const string PreCheckPath = "/crawler/precheck/";
    private const string TestOnePagePath = "/crawler/testonepage";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly OnePageCrawlerRunnerApiClientToolCommand _sut;

    public OnePageCrawlerRunnerApiClientToolCommandTests()
    {
        Inputer.AnswerYesToAll = true;
        _sut = new OnePageCrawlerRunnerApiClientToolCommand(_logger.Object, _api.CreateClient(_logger.Object),
            new Uri(PageUrl), TaskName);
    }

    public void Dispose()
    {
        Inputer.AnswerYesToAll = false;
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public async Task Run_Always_PreChecksTheTaskAndThePage()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = true });

        // Act
        await _sut.Run();

        // Assert
        RecordedRequest preCheck = Assert.Single(_api.Requests, r => r.Path == PreCheckPath);
        Assert.Equal("?batchName=TaskA&url=https%3A%2F%2Fexample.com%2Fpage", preCheck.Query);
    }

    [Fact]
    public async Task Run_WhenPreCheckFails_ReturnsFalse()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, PreCheckPath, "pre-check failed");

        // Act
        bool result = await _sut.Run();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task Run_WhenPreCheckFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, PreCheckPath, "pre-check failed");

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains("[ERROR] pre-check failed", _console.Lines);
    }

    [Fact]
    public async Task Run_WhenPreCheckFails_AsksNoQuestion()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, PreCheckPath, "pre-check failed");

        // Act
        await _sut.Run();

        // Assert
        Assert.Equal($"[ERROR] pre-check failed{Environment.NewLine}", _console.Text);
    }

    [Fact]
    public async Task Run_WhenPageIsAlreadyAnalyzed_AsksWhetherToDeleteItsContent()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { PageAlreadyAnalyzed = true, HasOpenPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains(
            "The page https://example.com/page already analyzed. Do you wont to delete Content data for reanalyze (y/n)[y]: Y (yes to all)",
            _console.Lines);
    }

    [Fact]
    public async Task Run_WhenPageIsNotAnalyzed_DoesNotAskWhetherToDeleteContent()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { PageAlreadyAnalyzed = false, HasOpenPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain("already analyzed", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenNoPartIsOpenAndNoneIsCreatedAutomatically_AsksWhetherToCreateOne()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = false, AutoCreateNextPart = false });

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains("Opened part not found, Create new? (y/n)[y]: Y (yes to all)", _console.Lines);
    }

    [Fact]
    public async Task Run_WhenAPartIsOpen_DoesNotAskWhetherToCreateOne()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = true, AutoCreateNextPart = false });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain("Opened part not found", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenNextPartIsCreatedAutomatically_DoesNotAskWhetherToCreateOne()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = false, AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain("Opened part not found", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenPreCheckSucceeds_AsksForCrawlModeDefaultingToCollectTexts()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.Contains("Select for Crawl mode [CollectTexts]: ", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenCrawlModeIsNotChosen_DoesNotTestThePage()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { HasOpenPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain(_api.Requests, r => r.Path == TestOnePagePath);
    }

    private void RespondWithPreCheck(CrawlerPreCheckResult preCheckResult)
    {
        _api.RespondWith(HttpMethod.Get, PreCheckPath, preCheckResult);
    }
}
