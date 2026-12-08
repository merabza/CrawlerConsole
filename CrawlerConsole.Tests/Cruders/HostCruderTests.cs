using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AppCliTools.CliMenu;
using CrawlerConsole.Cruders;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using SystemTools.SystemToolsShared;
using Xunit;

namespace CrawlerConsole.Tests.Cruders;

[Collection(ConsoleCaptureCollection.Name)]
public sealed class HostCruderTests : IDisposable
{
    private const string HostsListPath = "/hosts/list";
    private const string HostByNamePath = "/hosts/getbyname/";
    private const string CreateHostPath = "/hosts/create";
    private const string UpdateHostPath = "/hosts/update";
    private const string DeleteHostPath = "/hosts/delete/";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly bool _originalSkipPause;
    private readonly HostCruder _sut;

    public HostCruderTests()
    {
        //an error line waits for a key press in an interactive console
        _originalSkipPause = StShared.SkipPause;
        StShared.SkipPause = true;
        _sut = new HostCruder(_api.CreateClient(_logger.Object));
    }

    public static TheoryData<string> AcceptedHostNames =>
    [
        "example.com",
        //the shortest first, middle and last labels
        "a.com",
        "a.b.com",
        "example.c",
        //the longest last label
        "example.museum",
        //every letter and digit range boundary and the hyphen in every label
        "a-zA-Z0-9.a-zA-Z0-9.azAZ09",
        //the last label may also contain parentheses
        "example.c(o)m",
        //the longest first and middle labels
        new string('a', 256) + ".com",
        "a." + new string('b', 256) + ".com"
    ];

    public static TheoryData<string> RejectedHostNames =>
    [
        "",
        "localhost",
        //empty labels
        ".com",
        "a..com",
        "example.",
        //a too long last label
        "example.abcdefg",
        //a space in the first, middle and last label
        "exa mple.com",
        "a.b c.com",
        "example.c m",
        "http://example.com",
        //too long first and middle labels
        new string('a', 257) + ".com",
        "a." + new string('b', 257) + ".com"
    ];

    public void Dispose()
    {
        StShared.SkipPause = _originalSkipPause;
        _console.Dispose();
        _api.Dispose();
    }

    [Fact]
    public void Constructor_Always_NamesTheRecordHost()
    {
        // Act
        var cruder = new HostCruder(_api.CreateClient(_logger.Object));

        // Assert
        Assert.Equal("Host", cruder.CrudName);
    }

    [Fact]
    public void Constructor_Always_NamesTheRecordListHosts()
    {
        // Act
        var cruder = new HostCruder(_api.CreateClient(_logger.Object));

        // Assert
        Assert.Equal("Hosts", cruder.CrudNamePlural);
    }

    [Fact]
    public void GetDetailsSubMenu_WhenHostIsListed_OffersHostNameAndHostProhibitedEditors()
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 1, HostName = "example.com" });
        string[] expectedNames = ["Record Name", "Host Name", "Host Prohibited"];

        // Act
        List<CliMenuCommand> commands = _sut.GetDetailsSubMenu("example.com");

        // Assert
        Assert.Equal(expectedNames, commands.Select(c => c.Name));
    }

    [Theory]
    [InlineData(true, "True")]
    [InlineData(false, "False")]
    public void GetDetailsSubMenu_WhenHostIsListed_HostProhibitedEditorShowsTheFlag(bool hostProhibited,
        string expectedStatus)
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 1, HostName = "example.com", HostProhibited = hostProhibited });
        CliMenuCommand prohibitedEditor =
            _sut.GetDetailsSubMenu("example.com").Single(c => c.Name == "Host Prohibited");

        // Act
        prohibitedEditor.CountStatus();

        // Assert
        Assert.Equal(expectedStatus, prohibitedEditor.StatusString);
    }

    [Fact]
    public void GetKeys_WhenApiReturnsHosts_ReturnsTheHostNamesInOrder()
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 2, HostName = "b.ge" }, new HostDto { HostId = 1, HostName = "a.ge" });
        string[] expectedKeys = ["a.ge", "b.ge"];

        // Act
        List<string> keys = _sut.GetKeys();

        // Assert
        Assert.Equal(expectedKeys, keys);
    }

    [Fact]
    public void GetKeys_WhenApiFails_ReturnsNoKeys()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, HostsListPath, "hosts are unavailable");

        // Act
        List<string> keys = _sut.GetKeys();

        // Assert
        Assert.Empty(keys);
    }

    [Fact]
    public void GetKeys_WhenApiFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, HostsListPath, "hosts are unavailable");

        // Act
        _sut.GetKeys();

        // Assert
        Assert.Contains("[ERROR] hosts are unavailable", _console.Lines);
    }

    [Fact]
    public void ContainsRecordWithKey_WhenHostIsListed_ReturnsTrue()
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 1, HostName = "example.com" });

        // Act
        bool contains = _sut.ContainsRecordWithKey("example.com");

        // Assert
        Assert.True(contains);
    }

    [Fact]
    public void ContainsRecordWithKey_WhenHostIsNotListed_ReturnsFalse()
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 1, HostName = "example.com" });

        // Act
        bool contains = _sut.ContainsRecordWithKey("other.com");

        // Assert
        Assert.False(contains);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenRecordIsNotHostDto_SendsNoRequest()
    {
        // Act
        await _sut.UpdateRecordWithKey("old.ge", new ItemData());

        // Assert
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenHostExists_LooksTheHostUpByRecordKey()
    {
        // Arrange
        RespondWithStoredHost(new HostDto { HostId = 7, HostName = "old.ge" });
        _api.RespondOk(HttpMethod.Put, UpdateHostPath);

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        RecordedRequest lookup = Assert.Single(_api.Requests, r => r.Path == HostByNamePath);
        Assert.Equal("?name=old.ge", lookup.Query);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenHostExists_SendsTheNewHostName()
    {
        // Arrange
        RespondWithStoredHost(new HostDto { HostId = 7, HostName = "old.ge" });
        _api.RespondOk(HttpMethod.Put, UpdateHostPath);

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.Equal("new.ge", SentHost(HttpMethod.Put, UpdateHostPath).HostName);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task UpdateRecordWithKey_WhenHostExists_SendsTheNewProhibitedFlag(bool storedProhibited,
        bool newProhibited)
    {
        // Arrange
        RespondWithStoredHost(new HostDto { HostId = 7, HostName = "old.ge", HostProhibited = storedProhibited });
        _api.RespondOk(HttpMethod.Put, UpdateHostPath);

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "old.ge", HostProhibited = newProhibited });

        // Assert
        Assert.Equal(newProhibited, SentHost(HttpMethod.Put, UpdateHostPath).HostProhibited);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenHostExists_KeepsTheStoredHostId()
    {
        // Arrange
        RespondWithStoredHost(new HostDto { HostId = 7, HostName = "old.ge" });
        _api.RespondOk(HttpMethod.Put, UpdateHostPath);

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostId = 99, HostName = "new.ge" });

        // Assert
        Assert.Equal(7, SentHost(HttpMethod.Put, UpdateHostPath).HostId);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenLookupFails_DoesNotUpdateTheHost()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, HostByNamePath, "lookup failed");

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.DoesNotContain(_api.Requests, r => r.Path == UpdateHostPath);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenLookupFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Get, HostByNamePath, "lookup failed");

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.Contains("[ERROR] lookup failed", _console.Lines);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenHostIsNotFound_DoesNotUpdateTheHost()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Get, HostByNamePath, new ApiNullableResult<HostDto>());

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.DoesNotContain(_api.Requests, r => r.Path == UpdateHostPath);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenHostIsNotFound_PrintsNotFoundError()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Get, HostByNamePath, new ApiNullableResult<HostDto>());

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.Contains("[ERROR] host old.ge not found", _console.Lines);
    }

    [Fact]
    public async Task UpdateRecordWithKey_WhenUpdateFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        RespondWithStoredHost(new HostDto { HostId = 7, HostName = "old.ge" });
        _api.RespondWithError(HttpMethod.Put, UpdateHostPath, "update failed");

        // Act
        await _sut.UpdateRecordWithKey("old.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.Contains("[ERROR] update failed", _console.Lines);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsNotHostDto_SendsNoRequest()
    {
        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "new.ge", new ItemData());

        // Assert
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsHostDto_CreatesTheHostFromTheRecord()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateHostPath,
            new HostDto { HostId = 5, HostName = "new.ge", HostProhibited = true });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "new.ge", new HostDto { HostName = "new.ge", HostProhibited = true });

        // Assert
        HostDto sentHost = SentHost(HttpMethod.Post, CreateHostPath);
        Assert.Equal(("new.ge", true), (sentHost.HostName, sentHost.HostProhibited));
    }

    [Fact]
    public async Task AddRecordWithKey_WhenCreateFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Post, CreateHostPath, "create failed");

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "new.ge", new HostDto { HostName = "new.ge" });

        // Assert
        Assert.Contains("[ERROR] create failed", _console.Lines);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasAnotherName_CreatesTheHostUnderTheRecordKey()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateHostPath, new HostDto { HostId = 8, HostName = "new.ge" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "new.ge", new HostDto { HostId = 7, HostName = "old.ge" });

        // Assert
        Assert.Equal("new.ge", SentHost(HttpMethod.Post, CreateHostPath).HostName);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasHostId_CreatesTheHostWithoutIt()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateHostPath, new HostDto { HostId = 8, HostName = "new.ge" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "new.ge", new HostDto { HostId = 7, HostName = "old.ge" });

        // Assert
        Assert.Equal(0, SentHost(HttpMethod.Post, CreateHostPath).HostId);
    }

    [Fact]
    public async Task ChangeRecordKey_WhenHostIsListed_CreatesTheHostUnderTheNewNameWithItsFlag()
    {
        // Arrange
        RespondWithHosts(new HostDto { HostId = 7, HostName = "old.ge", HostProhibited = true });
        _api.RespondOk(HttpMethod.Delete, DeleteHostPath);
        _api.RespondWith(HttpMethod.Post, CreateHostPath, new HostDto { HostId = 8, HostName = "new.ge" });

        // Act
        await _sut.ChangeRecordKey("old.ge", "new.ge");

        // Assert
        HostDto createdHost = SentHost(HttpMethod.Post, CreateHostPath);
        Assert.Equal(("new.ge", true), (createdHost.HostName, createdHost.HostProhibited));
    }

    [Fact]
    public async Task RemoveRecordWithKey_Always_DeletesTheHostByRecordKey()
    {
        // Arrange
        _api.RespondOk(HttpMethod.Delete, DeleteHostPath);

        // Act
        await CruderTestAccess.RemoveRecordWithKey(_sut, "old.ge");

        // Assert
        RecordedRequest delete = Assert.Single(_api.Requests);
        Assert.Equal((HttpMethod.Delete, DeleteHostPath, "?name=old.ge"), (delete.Method, delete.Path, delete.Query));
    }

    [Fact]
    public async Task RemoveRecordWithKey_WhenDeleteFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Delete, DeleteHostPath, "delete failed");

        // Act
        await CruderTestAccess.RemoveRecordWithKey(_sut, "old.ge");

        // Assert
        Assert.Contains("[ERROR] delete failed", _console.Lines);
    }

    [Fact]
    public void CreateNewItem_Always_ReturnsAHostWithEmptyName()
    {
        // Act
        ItemData item = CruderTestAccess.CreateNewItem(_sut, null, null);

        // Assert
        Assert.Equal(string.Empty, Assert.IsType<HostDto>(item).HostName);
    }

    [Theory]
    [MemberData(nameof(AcceptedHostNames))]
    public void CheckValidation_WhenHostNameIsAccepted_ReturnsTrue(string hostName)
    {
        // Act
        bool valid = _sut.CheckValidation(new HostDto { HostName = hostName });

        // Assert
        Assert.True(valid);
    }

    [Theory]
    [MemberData(nameof(RejectedHostNames))]
    public void CheckValidation_WhenHostNameIsRejected_ReturnsFalse(string hostName)
    {
        // Act
        bool valid = _sut.CheckValidation(new HostDto { HostName = hostName });

        // Assert
        Assert.False(valid);
    }

    [Fact]
    public void CheckValidation_WhenHostNameIsRejected_PrintsInvalidHostNameError()
    {
        // Act
        _sut.CheckValidation(new HostDto { HostName = "exa mple.com" });

        // Assert
        Assert.Contains("[ERROR] Invalid Host Name exa mple.com.", _console.Lines);
    }

    [Fact]
    public void CheckValidation_WhenItemIsNotHostDto_ReturnsFalse()
    {
        // Act
        bool valid = _sut.CheckValidation(new ItemData());

        // Assert
        Assert.False(valid);
    }

    [Fact]
    public void CheckValidation_WhenItemIsNotHostDto_PrintsInvalidHostDataError()
    {
        // Act
        _sut.CheckValidation(new ItemData());

        // Assert
        Assert.Contains("[ERROR] Invalid Host Data", _console.Lines);
    }

    private void RespondWithHosts(params HostDto[] hosts)
    {
        _api.RespondWith(HttpMethod.Get, HostsListPath, hosts);
    }

    private void RespondWithStoredHost(HostDto host)
    {
        _api.RespondWith(HttpMethod.Get, HostByNamePath, new ApiNullableResult<HostDto> { Value = host });
    }

    private HostDto SentHost(HttpMethod method, string path)
    {
        RecordedRequest request = Assert.Single(_api.Requests, r => r.Method == method && r.Path == path);
        return JsonSerializer.Deserialize<HostDto>(request.Body!)!;
    }
}
