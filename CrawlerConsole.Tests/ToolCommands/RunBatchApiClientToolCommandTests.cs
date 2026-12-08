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
//none, so Run stops at the first question and returns false: the RunBatch request built from the answers cannot be
//reached without faking console keys
[Collection(ConsoleCaptureCollection.Name)]
public sealed class RunBatchApiClientToolCommandTests : IDisposable
{
    private const string BatchName = "BatchA";
    private const string PreCheckPath = "/crawler/precheck/";
    private const string RunBatchPath = "/crawler/runbatch/";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly RunBatchApiClientToolCommand _sut;

    public RunBatchApiClientToolCommandTests()
    {
        _sut = new RunBatchApiClientToolCommand(_logger.Object, _api.CreateClient(_logger.Object), BatchName);
    }

    public void Dispose()
    {
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public async Task Run_Always_PreChecksTheBatchWithoutAPage()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        RecordedRequest preCheck = Assert.Single(_api.Requests, r => r.Path == PreCheckPath);
        Assert.Equal("?batchName=BatchA", preCheck.Query);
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
            "Opened part not found for batch BatchA. Auto-create new parts count (0 = no, -1 = unlimited) : ",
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
    public async Task Run_WhenCrawlModeIsNotChosen_DoesNotRunTheBatch()
    {
        // Arrange
        RespondWithPreCheck(new CrawlerPreCheckResult { AutoCreateNextPart = true });

        // Act
        await _sut.Run();

        // Assert
        Assert.DoesNotContain(_api.Requests, r => r.Path == RunBatchPath);
    }

    private void RespondWithPreCheck(CrawlerPreCheckResult preCheckResult)
    {
        _api.RespondWith(HttpMethod.Get, PreCheckPath, preCheckResult);
    }
}
