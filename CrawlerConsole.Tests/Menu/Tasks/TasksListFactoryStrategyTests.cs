using System;
using System.Collections.Generic;
using System.Net.Http;
using AppCliTools.CliMenu;
using CrawlerConsole.Menu.Tasks;
using CrawlerConsole.MenuCommands;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using ParametersManagement.LibParameters;
using SystemTools.SystemToolsShared;
using Xunit;
using static CrawlerConsole.Tests.TestDoubles.ManagementApiClientsParameters;

namespace CrawlerConsole.Tests.Menu.Tasks;

[Collection(ConsoleCaptureCollection.Name)]
public sealed class TasksListFactoryStrategyTests : IDisposable
{
    private const string TasksListPath = "/tasks/list";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger<TasksListFactoryStrategy>> _logger = new();
    private readonly bool _originalSkipPause;
    private readonly CrawlerConsoleParameters _parameters = ManagementApiClientsParameters.Create();
    private readonly TasksListFactoryStrategy _sut;

    public TasksListFactoryStrategyTests()
    {
        //an error line waits for a key press in an interactive console
        _originalSkipPause = StShared.SkipPause;
        StShared.SkipPause = true;
        //the main menu creates its strategies before it knows whether a management api client is chosen
        _sut = new TasksListFactoryStrategy(_logger.Object, new ParametersManager(null, _parameters),
            _api.CreateManagementApiClientFactory(_parameters));
        _parameters.ManagementApiClientName = FirstApiClientName;
    }

    public void Dispose()
    {
        StShared.SkipPause = _originalSkipPause;
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public void CreateMenuCommandsList_WhenServiceReturnsTasks_ReturnsTaskSubMenusOrderedByName()
    {
        // Arrange
        RespondWithTasks(new TaskDto { TaskName = "Beta" }, new TaskDto { TaskName = "Alpha" });

        // Act
        List<CliMenuCommand> commands = _sut.CreateMenuCommandsList();

        // Assert
        Assert.Collection(commands,
            command => Assert.Equal("Alpha", Assert.IsType<TaskSubMenuCliMenuCommand>(command).Name),
            command => Assert.Equal("Beta", Assert.IsType<TaskSubMenuCliMenuCommand>(command).Name));
    }

    [Fact]
    public void CreateMenuCommandsList_AfterManagementApiClientNameChanged_ListsTasksOfTheNewServer()
    {
        // Arrange
        RespondWithTasks();
        _sut.CreateMenuCommandsList();

        // Act
        _parameters.ManagementApiClientName = SecondApiClientName;
        _sut.CreateMenuCommandsList();

        // Assert
        Assert.Collection(_api.Requests, request => Assert.Equal(FirstServer, request.Server),
            request => Assert.Equal(SecondServer, request.Server));
    }

    [Fact]
    public void CreateMenuCommandsList_WhenServiceFails_ReturnsNoCommands()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, TasksListPath, "tasks are unavailable");

        // Act
        List<CliMenuCommand> commands = _sut.CreateMenuCommandsList();

        // Assert
        Assert.Empty(commands);
    }

    [Fact]
    public void CreateMenuCommandsList_WhenServiceFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, TasksListPath, "tasks are unavailable");

        // Act
        _sut.CreateMenuCommandsList();

        // Assert
        Assert.Contains("[ERROR] tasks are unavailable", _console.Lines);
    }

    private void RespondWithTasks(params TaskDto[] tasks)
    {
        _api.RespondWith(HttpMethod.Get, TasksListPath, tasks);
    }
}
