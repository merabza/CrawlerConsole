using System;
using AppCliTools.CliMenu;
using CrawlerConsole.Menu.Tasks;
using CrawlerConsole.MenuCommands;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests.Menu.Tasks;

//The new task command reads the task name with Console.ReadKey, which the test host does not have, so the request it
//sends cannot be reached
public sealed class NewTaskCliMenuCommandFactoryStrategyTests : IDisposable
{
    private readonly FakeCrawlerServiceApi _api = new();
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly NewTaskCliMenuCommandFactoryStrategy _sut;

    public NewTaskCliMenuCommandFactoryStrategyTests()
    {
        //the main menu creates its strategies before it knows whether a management api client is chosen
        _sut = new NewTaskCliMenuCommandFactoryStrategy(_api.CreateManagementApiClientFactory(_parameters));
        _parameters.ManagementApiClientName = FirstApiClientName;
    }

    public void Dispose()
    {
        _api.Dispose();
    }

    [Fact]
    public void CreateMenuCommand_WhenManagementApiClientIsChosen_ReturnsTheNewTaskCommand()
    {
        // Act
        CliMenuCommand command = _sut.CreateMenuCommand();

        // Assert
        Assert.Equal("New Task", Assert.IsType<NewTaskCliMenuCommand>(command).Name);
    }
}
