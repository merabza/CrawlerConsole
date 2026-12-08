using System.Net.Http;

namespace CrawlerConsole.Tests.TestDoubles;

//A request that reached FakeCrawlerServiceApi; Query keeps the leading '?'
internal sealed record RecordedRequest(HttpMethod Method, string Path, string Query, string? Body);
