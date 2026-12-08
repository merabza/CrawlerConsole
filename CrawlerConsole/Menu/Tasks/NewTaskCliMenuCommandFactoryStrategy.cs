using AppCliTools.CliMenu;
using CrawlerConsole.MenuCommands;

namespace CrawlerConsole.Menu.Tasks;

// ReSharper disable once ClassNeverInstantiated.Global
public class NewTaskCliMenuCommandFactoryStrategy(ManagementApiClientFactory apiClientFactory)
    : IMenuCommandFactoryStrategy
{
    public CliMenuCommand CreateMenuCommand()
    {
        //ახალი ამოცანის შექმნა
        return new NewTaskCliMenuCommand(apiClientFactory.Create());
    }
}
