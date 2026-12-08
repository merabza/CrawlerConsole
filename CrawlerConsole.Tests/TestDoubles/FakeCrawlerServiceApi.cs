using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Protected;
using ParametersManagement.LibParameters;

namespace CrawlerConsole.Tests.TestDoubles;

//The crawler service behind a real CrawlerServiceApiClient: a mocked HttpMessageHandler answers and records every
//request. The client disposes a request right after sending it, so the body is read while the request is being sent
internal sealed class FakeCrawlerServiceApi : IDisposable
{
    //Port 0 makes the SignalR progress hub connection, which some client calls open, fail at once without network traffic
    private const string Server = "http://127.0.0.1:0";

    private const string ErrorCode = "TestError";

    //the service reports a failure as 400 Bad Request with a list of errors; the type is ErrorType.Problem
    private const int ErrorType = 2;

    private readonly Dictionary<(HttpMethod Method, string Path), (HttpStatusCode StatusCode, string Body)> _answers =
        [];

    private readonly Mock<HttpMessageHandler> _handler = new();
    private readonly HttpClient _httpClient;
    private readonly Mock<IHttpClientFactory> _httpClientFactory = new();

    public FakeCrawlerServiceApi()
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(Answer);
        _httpClient = new HttpClient(_handler.Object);
        _httpClientFactory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(_httpClient);
    }

    public List<RecordedRequest> Requests { get; } = [];

    public CrawlerServiceApiClient CreateClient(ILogger logger)
    {
        return new CrawlerServiceApiClient(logger, _httpClientFactory.Object, Server, null, false);
    }

    //The clients it creates send to the servers of the parameters' api clients, and this fake answers every server
    public ManagementApiClientFactory CreateManagementApiClientFactory(CrawlerConsoleParameters parameters)
    {
        return new ManagementApiClientFactory(NullLoggerFactory.Instance, _httpClientFactory.Object,
            new ParametersManager(null, parameters));
    }

    public void RespondWith<T>(HttpMethod method, string path, T value)
    {
        _answers[(method, path)] = (HttpStatusCode.OK, JsonSerializer.Serialize(value));
    }

    public void RespondOk(HttpMethod method, string path)
    {
        _answers[(method, path)] = (HttpStatusCode.OK, string.Empty);
    }

    public void RespondWithError(HttpMethod method, string path, string description)
    {
        _answers[(method, path)] = (HttpStatusCode.BadRequest,
            JsonSerializer.Serialize(new[] { new { code = ErrorCode, description, type = ErrorType } }));
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private async Task<HttpResponseMessage> Answer(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri!;
        string? body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, uri.AbsolutePath, uri.Query, body,
            uri.GetLeftPart(UriPartial.Authority)));

        //a request without a prepared answer is not found
        (HttpStatusCode statusCode, string answerBody) =
            _answers.GetValueOrDefault((request.Method, uri.AbsolutePath), (HttpStatusCode.NotFound, string.Empty));

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(answerBody, Encoding.UTF8, MediaTypeNames.Application.Json)
        };
    }
}
