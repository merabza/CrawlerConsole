using System.Collections.Generic;
using System.Linq;
using AppCliTools.CliMenu;
using CrawlerConsole.MenuCommands;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using ParametersManagement.LibParameters;
using SystemTools.SharedKernel;
using SystemTools.SystemToolsShared;

namespace CrawlerConsole.Menu.Tasks;

// ReSharper disable once ClassNeverInstantiated.Global
public class TasksListFactoryStrategy(
    ILogger<TasksListFactoryStrategy> logger,
    IParametersManager parametersManager,
    ManagementApiClientFactory apiClientFactory) : IMenuCommandListFactoryStrategy
{
    public List<CliMenuCommand> CreateMenuCommandsList()
    {
        CrawlerServiceApiClient apiClient = apiClientFactory.Create();
        return apiClient.GetTasksList().GetAwaiter().GetResult().Match(tasks =>
        [
            .. tasks.OrderBy(o => o.TaskName).Select(task =>
                new TaskSubMenuCliMenuCommand(logger, parametersManager, apiClient, task.TaskName))
        ], failure =>
        {
            failure.Error.PrintErrorsOnConsole();
            return new List<CliMenuCommand>();
        });
    }
}
