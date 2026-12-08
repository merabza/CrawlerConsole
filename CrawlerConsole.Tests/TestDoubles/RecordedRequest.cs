using System.Net.Http;

namespace CrawlerConsole.Tests.TestDoubles;

//A request that reached FakeCrawlerServiceApi; Query keeps the leading '?', Server is the scheme and the authority the
//request was sent to
internal sealed record RecordedRequest(HttpMethod Method, string Path, string Query, string? Body, string Server);
