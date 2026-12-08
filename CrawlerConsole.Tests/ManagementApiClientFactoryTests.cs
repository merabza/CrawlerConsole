using System;
using System.Net.Http;
using System.Threading.Tasks;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using SystemTools.SystemToolsShared;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests;

[Collection(ConsoleCaptureCollection.Name)]
public sealed class ManagementApiClientFactoryTests : IDisposable
{
    private const string TasksListPath = "/tasks/list";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly bool _originalSkipPause;
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly ManagementApiClientFactory _sut;

    public ManagementApiClientFactoryTests()
    {
        //an error line waits for a key press in an interactive console
        _originalSkipPause = StShared.SkipPause;
        StShared.SkipPause = true;
        _api.RespondWith(HttpMethod.Get, TasksListPath, Array.Empty<TaskDto>());
        _sut = _api.CreateManagementApiClientFactory(_parameters);
    }

    public void Dispose()
    {
        StShared.SkipPause = _originalSkipPause;
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public async Task Create_AfterManagementApiClientNameChanged_SendsRequestsToTheNewServer()
    {
        // Arrange
        _parameters.ManagementApiClientName = FirstApiClientName;
        await _sut.Create().GetTasksList();

        // Act
        _parameters.ManagementApiClientName = SecondApiClientName;
        await _sut.Create().GetTasksList();

        // Assert
        Assert.Collection(_api.Requests, request => Assert.Equal(FirstServer, request.Server),
            request => Assert.Equal(SecondServer, request.Server));
    }

    [Fact]
    public async Task Create_WhenChosenApiClientHasApiKey_SendsTheApiKey()
    {
        // Arrange
        _parameters.ApiClients[FirstApiClientName].ApiKey = "first-key";
        _parameters.ManagementApiClientName = FirstApiClientName;

        // Act
        await _sut.Create().GetTasksList();

        // Assert
        RecordedRequest request = Assert.Single(_api.Requests);
        Assert.Equal("?apikey=first-key", request.Query);
    }

    [Fact]
    public async Task Create_Always_ReturnsClientThatPrintsFailedRequestsOnConsole()
    {
        // Arrange
        _parameters.ManagementApiClientName = FirstApiClientName;
        _api.RespondWithError(HttpMethod.Get, TasksListPath, "tasks are unavailable");

        // Act
        await _sut.Create().GetTasksList();

        // Assert
        Assert.Contains("[ERROR] Error from server: 400 Bad Request", _console.Lines);
    }

    [Fact]
    public void Create_WithoutManagementApiClientName_ThrowsNotConfigured()
    {
        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => _sut.Create());

        // Assert
        Assert.Equal("Management Api Client is not configured", exception.Message);
    }
}
