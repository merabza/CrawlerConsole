using System;
using System.Net.Http;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using ParametersManagement.LibParameters;

namespace CrawlerConsole;

//მენეჯმენტის (CRUD) ოპერაციების CrawlerServiceApiClient-ი იქმნება მიმდინარე პარამეტრებით და არა პროგრამის გაშვებისას
//წაკითხულით. ამიტომ ManagementApiClientName-ის შეცვლის შემდეგ მთავარი მენიუ თავიდან აგებისას შესაბამის სერვერზე გადაერთვება.
// ReSharper disable once ClassNeverInstantiated.Global
public sealed class ManagementApiClientFactory(
    ILoggerFactory loggerFactory,
    IHttpClientFactory httpClientFactory,
    IParametersManager parametersManager)
{
    public CrawlerServiceApiClient Create()
    {
        var parameters = (CrawlerConsoleParameters)parametersManager.Parameters;

        //მთავარი მენიუ მენეჯმენტის ბრძანებებს მხოლოდ მაშინ აგებს, როცა მენეჯმენტის სერვერი მითითებულია და პასუხობს
        if (!ManagementApiClientResolver.TryResolve(parameters, out string server, out string? apiKey))
        {
            throw new InvalidOperationException("Management Api Client is not configured");
        }

        return new CrawlerServiceApiClient(loggerFactory.CreateLogger<CrawlerServiceApiClient>(), httpClientFactory,
            server, apiKey, true);
    }
}
