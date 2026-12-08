using System;
using System.Net.Http;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters.CliMenuCommands;
using CrawlerConsole.Menu.Batches;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using ParametersManagement.LibParameters;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests.Menu.Batches;

public sealed class BatchListCliMenuCommandFactoryStrategyTests : IDisposable
{
    private const string BatchesListPath = "/batches/list";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly Mock<IHttpClientFactory> _httpClientFactory = new();
    private readonly Mock<ILogger<BatchListCliMenuCommandFactoryStrategy>> _logger = new();
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly BatchListCliMenuCommandFactoryStrategy _sut;

    public BatchListCliMenuCommandFactoryStrategyTests()
    {
        //the main menu creates its strategies before it knows whether a management api client is chosen
        _sut = new BatchListCliMenuCommandFactoryStrategy(_logger.Object, _httpClientFactory.Object,
            new ParametersManager(null, _parameters), _api.CreateManagementApiClientFactory(_parameters));
        _parameters.ManagementApiClientName = FirstApiClientName;
        _api.RespondWith(HttpMethod.Get, BatchesListPath, Array.Empty<BatchDto>());
    }

    public void Dispose()
    {
        _api.Dispose();
    }

    [Fact]
    public void CreateMenuCommand_WhenManagementApiClientIsChosen_ReturnsTheBatchesList()
    {
        // Act
        CliMenuCommand command = _sut.CreateMenuCommand();

        // Assert
        Assert.Equal("Batches", Assert.IsType<CruderListCliMenuCommand>(command).Name);
    }

    [Fact]
    public void CreateMenuCommand_AfterManagementApiClientNameChanged_ListsBatchesOfTheNewServer()
    {
        // Arrange
        _sut.CreateMenuCommand().CountStatus();

        // Act
        _parameters.ManagementApiClientName = SecondApiClientName;
        _sut.CreateMenuCommand().CountStatus();

        // Assert
        Assert.Collection(_api.Requests, request => Assert.Equal(FirstServer, request.Server),
            request => Assert.Equal(SecondServer, request.Server));
    }
}
