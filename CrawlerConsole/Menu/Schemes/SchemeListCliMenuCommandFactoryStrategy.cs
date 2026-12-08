using AppCliTools.CliMenu;
using AppCliTools.CliParameters.CliMenuCommands;
using CrawlerConsole.Cruders;

namespace CrawlerConsole.Menu.Schemes;

// ReSharper disable once ClassNeverInstantiated.Global
public class SchemeListCliMenuCommandFactoryStrategy(ManagementApiClientFactory apiClientFactory)
    : IMenuCommandFactoryStrategy
{
    public CliMenuCommand CreateMenuCommand()
    {
        var schemeCruder = new SchemeCruder(apiClientFactory.Create());
        return new CruderListCliMenuCommand(schemeCruder);
    }
}
