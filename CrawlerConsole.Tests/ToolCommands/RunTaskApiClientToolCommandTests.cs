using System;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsole.ToolCommands;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CrawlerConsole.Tests.ToolCommands;

//The parts count is read with Console.ReadKey and the crawl mode menu also needs a real console; the test host has
//none, so Run stops at the first question and returns false: the RunTask request built from the answers cannot be
//reached without faking console keys
[Collection(ConsoleCaptureCollection.Name)]
public sealed class RunTaskApiClientToolCommandTests : IDisposable
{
    private const string TaskName = "TaskA";
    private const string PreCheckPath = "/crawler/precheck/";
    private const string RunTaskPath = "/crawler/runtask";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly RunTaskApiClientToolCommand _sut;

    public RunTaskApiClientToolCommandTests()
    {
        _sut = new RunTaskApiClientToolCommand(_logger.Object, _api.CreateClient(_logger.Object), TaskName);
    }

    public void Dispose()
    {
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public async Task Run_Always_PreChecksTheTaskWithoutAPage()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        RecordedRequest preCheck = Assert.Single(_api.Requests, r => r.Path == PreCheckPath);
        Assert.Equal("?batchName=TaskA", preCheck.Query);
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
    public async Task Run_WhenNextPartIsNotCreatedAutomatically_AsksForTheNewPartsCount()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = false });

        // Act
        await _sut.Run();

        // Assert
        Assert.StartsWith(
            "Opened part not found for batch TaskA. Auto-create new parts count (0 = no, -1 = unlimited) : ",
            _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenNextPartIsCreatedAutomatically_DoesNotAskForTheNewPartsCount()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain("Opened part not found", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenNextPartIsCreatedAutomatically_AsksForCrawlModeDefaultingToCollectTexts()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.StartsWith("Select for Crawl mode [CollectTexts]: ", _console.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_WhenCrawlModeIsNotChosen_DoesNotRunTheTask()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain(_api.Requests, r => r.Path == RunTaskPath);
    }

    private void RespondWithPreCheck(CrawlerPreCheckResult preCheckResult)
    {
        _api.RespondWith(HttpMethod.Get, PreCheckPath, preCheckResult);
    }
}
