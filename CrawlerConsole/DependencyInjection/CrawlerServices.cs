using AppCliTools.CliMenu;
using AppCliTools.CliTools.Services.MenuBuilder;
using CrawlerConsole.Menu.Batches;
using CrawlerConsole.Menu.CrawlerParametersEdit;
using CrawlerConsole.Menu.Hosts;
using CrawlerConsole.Menu.Schemes;
using CrawlerConsole.Menu.Tasks;
using CrawlerConsoleData.Models;
using Microsoft.Extensions.DependencyInjection;
using ParametersManagement.LibParameters;
using ParametersManagement.LibParameters.DependencyInjection;
using Serilog.Events;
using SystemTools.SerilogStuff.DependencyInjection;
using SystemTools.SystemToolsShared.DependencyInjection;

namespace CrawlerConsole.DependencyInjection;

public static class CrawlerServices
{
    public static IServiceCollection AddServices(this IServiceCollection services, string appName,
        CrawlerConsoleParameters par, string parametersFileName)
    {
        // @formatter:off
        services
            .AddSerilogLoggerService(LogEventLevel.Warning, appName, par.LogFolder)
            .AddHttpClient()

            //მენეჯმენტის ApiClient-ი მიმდინარე პარამეტრებით იქმნება, რომ ManagementApiClientName-ის შეცვლისას
            //პროგრამა გადატვირთვის გარეშე გადაერთოს შესაბამის სერვერზე
            .AddSingleton<ManagementApiClientFactory>()

            //მენიუს სტრატეგიები, რომლებიც მონაცემთა ბაზას CrawlerService-ის გავლით იყენებენ. რეგისტრირდება ყოველთვის:
            //მთავარ მენიუში მათ CrawlerMenuBuilder მხოლოდ მაშინ ამატებს, როცა მენეჯმენტის სერვერი მითითებულია და პასუხობს.
            //ასე მომხმარებელს შეუძლია პროგრამის გაშვების შემდეგ შეიყვანოს ან შეცვალოს შესაბამისი პარამეტრები
            .AddTransient<IMenuCommandFactoryStrategy, HostListCliMenuCommandFactoryStrategy>()
            .AddTransient<IMenuCommandFactoryStrategy, SchemeListCliMenuCommandFactoryStrategy>()
            .AddTransient<IMenuCommandFactoryStrategy, BatchListCliMenuCommandFactoryStrategy>()
            .AddTransient<IMenuCommandFactoryStrategy, NewTaskCliMenuCommandFactoryStrategy>()
            .AddTransient<IMenuCommandListFactoryStrategy, TasksListFactoryStrategy>()

            //მენიუს სტრატეგიები, რომლებიც სერვისზე არ არიან დამოკიდებული და ყოველთვის ხელმისაწვდომია
            .AddTransient<IMenuCommandFactoryStrategy, CrawlerParametersEditorCliMenuCommandFactoryStrategy>()

            .AddSingleton<IMenuBuilder, CrawlerMenuBuilder>()
            .AddApp(x =>
            {
                x.AppName = appName;
            })
            .AddMainParametersManager<ParametersManager>(x =>
            {
                x.ParametersFileName = parametersFileName;
                x.Par = par;
            });

        // @formatter:on
        return services;
    }
}
