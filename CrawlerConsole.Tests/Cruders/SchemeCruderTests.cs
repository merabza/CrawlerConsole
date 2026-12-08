using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using CrawlerConsole.Cruders;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using SystemTools.SystemToolsShared;
using Xunit;

namespace CrawlerConsole.Tests.Cruders;

[Collection(ConsoleCaptureCollection.Name)]
public sealed class SchemeCruderTests : IDisposable
{
    private const string SchemesListPath = "/schemes/list";
    private const string SchemeByNamePath = "/schemes/getbyname/";
    private const string CreateSchemePath = "/schemes/create";
    private const string UpdateSchemePath = "/schemes/update";
    private const string DeleteSchemePath = "/schemes/delete/";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly bool _originalSkipPause;
    private readonly SchemeCruder _sut;

    public SchemeCruderTests()
    {
        //an error line waits for a key press in an interactive console
        _originalSkipPause = StShared.SkipPause;
        StShared.SkipPause = true;
        _sut = new SchemeCruder(_api.CreateClient(_logger.Object));
    }

    public void Dispose()
    {
        StShared.SkipPause = _originalSkipPause;
        _console.Dispose();
        _api.Dispose();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task UpdateRecordWithKey_WhenSchemeExists_SendsTheNewProhibitedFlag(bool storedProhibited,
        bool newProhibited)
    {
        // Arrange
        RespondWithStoredScheme(new SchemeDto { SchId = 7, SchName = "http", SchProhibited = storedProhibited });
        _api.RespondOk(HttpMethod.Put, UpdateSchemePath);

        // Act
        await _sut.UpdateRecordWithKey("http", new SchemeDto { SchName = "http", SchProhibited = newProhibited });

        // Assert
        Assert.Equal(newProhibited, SentScheme(HttpMethod.Put, UpdateSchemePath).SchProhibited);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsNotSchemeDto_SendsNoRequest()
    {
        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https", new ItemData());

        // Assert
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsANewItem_CreatesTheSchemeUnderTheRecordKey()
    {
        // Arrange
        //CreateNewRecord makes the new item without the name it asked for: a scheme has no name field
        ItemData newItem = CruderTestAccess.CreateNewItem(_sut, null, null);
        _api.RespondWith(HttpMethod.Post, CreateSchemePath, new SchemeDto { SchId = 8, SchName = "https" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https", newItem);

        // Assert
        Assert.Equal("https", SentScheme(HttpMethod.Post, CreateSchemePath).SchName);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasAnotherName_CreatesTheSchemeUnderTheRecordKey()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateSchemePath, new SchemeDto { SchId = 8, SchName = "https" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https", new SchemeDto { SchId = 7, SchName = "http" });

        // Assert
        Assert.Equal("https", SentScheme(HttpMethod.Post, CreateSchemePath).SchName);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasSchId_CreatesTheSchemeWithoutIt()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateSchemePath, new SchemeDto { SchId = 8, SchName = "https" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https", new SchemeDto { SchId = 7, SchName = "http" });

        // Assert
        Assert.Equal(0, SentScheme(HttpMethod.Post, CreateSchemePath).SchId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddRecordWithKey_WhenRecordIsSchemeDto_CreatesTheSchemeWithItsProhibitedFlag(bool schProhibited)
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateSchemePath, new SchemeDto { SchId = 8, SchName = "https" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https",
            new SchemeDto { SchName = "https", SchProhibited = schProhibited });

        // Assert
        Assert.Equal(schProhibited, SentScheme(HttpMethod.Post, CreateSchemePath).SchProhibited);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenCreateFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Post, CreateSchemePath, "create failed");

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "https", new SchemeDto { SchName = "https" });

        // Assert
        Assert.Contains("[ERROR] create failed", _console.Lines);
    }

    [Fact]
    public async Task ChangeRecordKey_WhenSchemeIsListed_CreatesTheSchemeUnderTheNewNameWithItsFlag()
    {
        // Arrange
        RespondWithSchemes(new SchemeDto { SchId = 7, SchName = "http", SchProhibited = true });
        _api.RespondOk(HttpMethod.Delete, DeleteSchemePath);
        _api.RespondWith(HttpMethod.Post, CreateSchemePath, new SchemeDto { SchId = 8, SchName = "https" });

        // Act
        await _sut.ChangeRecordKey("http", "https");

        // Assert
        SchemeDto createdScheme = SentScheme(HttpMethod.Post, CreateSchemePath);
        Assert.Equal(("https", true), (createdScheme.SchName, createdScheme.SchProhibited));
    }

    private void RespondWithSchemes(params SchemeDto[] schemes)
    {
        _api.RespondWith(HttpMethod.Get, SchemesListPath, schemes);
    }

    private void RespondWithStoredScheme(SchemeDto scheme)
    {
        _api.RespondWith(HttpMethod.Get, SchemeByNamePath, new ApiNullableResult<SchemeDto> { Value = scheme });
    }

    private SchemeDto SentScheme(HttpMethod method, string path)
    {
        RecordedRequest request = Assert.Single(_api.Requests, r => r.Method == method && r.Path == path);
        return JsonSerializer.Deserialize<SchemeDto>(request.Body!)!;
    }
}
