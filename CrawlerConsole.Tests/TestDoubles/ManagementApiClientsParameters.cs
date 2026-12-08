using CrawlerConsoleData.Models;
using ParametersManagement.LibApiClientParameters;

namespace CrawlerConsole.Tests.TestDoubles;

//Parameters with two api clients of the crawler service. No management api client is chosen, as on the first start
internal static class ManagementApiClientsParameters
{
    public const string FirstApiClientName = "First";
    public const string FirstServer = "http://first.test";
    public const string SecondApiClientName = "Second";
    public const string SecondServer = "http://second.test";

    public static CrawlerConsoleParameters Create()
    {
        var parameters = new CrawlerConsoleParameters();
        parameters.ApiClients[FirstApiClientName] = new ApiClientSettings { Server = FirstServer };
        parameters.ApiClients[SecondApiClientName] = new ApiClientSettings { Server = SecondServer };
        return parameters;
    }
}
