using AppCliTools.CliMenu;
using AppCliTools.CliParameters.CliMenuCommands;
using CrawlerConsole.Cruders;

namespace CrawlerConsole.Menu.Hosts;

// ReSharper disable once ClassNeverInstantiated.Global
public class HostListCliMenuCommandFactoryStrategy(ManagementApiClientFactory apiClientFactory)
    : IMenuCommandFactoryStrategy
{
    public CliMenuCommand CreateMenuCommand()
    {
        //ჰოსტების რედაქტორი
        var hostCruder = new HostCruder(apiClientFactory.Create());
        //"Hosts"
        return new CruderListCliMenuCommand(hostCruder);
    }
}
