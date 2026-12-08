using System;
using System.Net.Http;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters.CliMenuCommands;
using CrawlerConsole.Menu.Schemes;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests.Menu.Schemes;

public sealed class SchemeListCliMenuCommandFactoryStrategyTests : IDisposable
{
    private const string SchemesListPath = "/schemes/list";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly SchemeListCliMenuCommandFactoryStrategy _sut;

    public SchemeListCliMenuCommandFactoryStrategyTests()
    {
        //the main menu creates its strategies before it knows whether a management api client is chosen
        _sut = new SchemeListCliMenuCommandFactoryStrategy(_api.CreateManagementApiClientFactory(_parameters));
        _parameters.ManagementApiClientName = FirstApiClientName;
        _api.RespondWith(HttpMethod.Get, SchemesListPath, Array.Empty<SchemeDto>());
    }

    public void Dispose()
    {
        _api.Dispose();
    }

    [Fact]
    public void CreateMenuCommand_WhenManagementApiClientIsChosen_ReturnsTheSchemesList()
    {
        // Act
        CliMenuCommand command = _sut.CreateMenuCommand();

        // Assert
        Assert.Equal("Schemes", Assert.IsType<CruderListCliMenuCommand>(command).Name);
    }

    [Fact]
    public void CreateMenuCommand_AfterManagementApiClientNameChanged_ListsSchemesOfTheNewServer()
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
