using System;
using System.Net.Http;
using AppCliTools.CliMenu;
using AppCliTools.CliParameters.CliMenuCommands;
using CrawlerConsole.Menu.Hosts;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests.Menu.Hosts;

public sealed class HostListCliMenuCommandFactoryStrategyTests : IDisposable
{
    private const string HostsListPath = "/hosts/list";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly HostListCliMenuCommandFactoryStrategy _sut;

    public HostListCliMenuCommandFactoryStrategyTests()
    {
        //the main menu creates its strategies before it knows whether a management api client is chosen
        _sut = new HostListCliMenuCommandFactoryStrategy(_api.CreateManagementApiClientFactory(_parameters));
        _parameters.ManagementApiClientName = FirstApiClientName;
        _api.RespondWith(HttpMethod.Get, HostsListPath, Array.Empty<HostDto>());
    }

    public void Dispose()
    {
        _api.Dispose();
    }

    [Fact]
    public void CreateMenuCommand_WhenManagementApiClientIsChosen_ReturnsTheHostsList()
    {
        // Act
        CliMenuCommand command = _sut.CreateMenuCommand();

        // Assert
        Assert.Equal("Hosts", Assert.IsType<CruderListCliMenuCommand>(command).Name);
    }

    [Fact]
    public void CreateMenuCommand_AfterManagementApiClientNameChanged_ListsHostsOfTheNewServer()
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
