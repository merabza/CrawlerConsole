using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using CrawlerConsole.Cruders;
using CrawlerConsole.Tests.TestDoubles;
using CrawlerConsoleData.Models;
using CrawlerServiceShared.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using SystemTools.SystemToolsShared;
using Xunit;

namespace CrawlerConsole.Tests.Cruders;

[Collection(ConsoleCaptureCollection.Name)]
public sealed class BatchCruderTests : IDisposable
{
    private const string BatchesListPath = "/batches/list";
    private const string BatchByNamePath = "/batches/getbyname/";
    private const string CreateBatchPath = "/batches/create";
    private const string UpdateBatchPath = "/batches/update";
    private const string DeleteBatchPath = "/batches/delete/";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly ConsoleOutputCapture _console = new();
    private readonly Mock<IHttpClientFactory> _httpClientFactory = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly bool _originalSkipPause;
    private readonly BatchCruder _sut;

    public BatchCruderTests()
    {
        //an error line waits for a key press in an interactive console
        _originalSkipPause = StShared.SkipPause;
        StShared.SkipPause = true;
        _sut = new BatchCruder(_logger.Object, _httpClientFactory.Object, new CrawlerConsoleParameters(),
            _api.CreateClient(_logger.Object));
    }

    public void Dispose()
    {
        StShared.SkipPause = _originalSkipPause;
        _console.Dispose();
        _api.Dispose();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task UpdateRecordWithKey_WhenBatchExists_SendsTheNewFlags(bool isOpen, bool autoCreateNextPart)
    {
        // Arrange
        //the stored batch has the opposite flags
        RespondWithStoredBatch(new BatchDto
        {
            BatchId = 7, BatchName = "OldBatch", IsOpen = !isOpen, AutoCreateNextPart = !autoCreateNextPart
        });
        _api.RespondOk(HttpMethod.Put, UpdateBatchPath);

        // Act
        await _sut.UpdateRecordWithKey("OldBatch",
            new BatchDto { BatchName = "OldBatch", IsOpen = isOpen, AutoCreateNextPart = autoCreateNextPart });

        // Assert
        BatchDto sentBatch = SentBatch(HttpMethod.Put, UpdateBatchPath);
        Assert.Equal((isOpen, autoCreateNextPart), (sentBatch.IsOpen, sentBatch.AutoCreateNextPart));
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsNotBatchDto_SendsNoRequest()
    {
        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch", new ItemData());

        // Assert
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordIsANewItem_CreatesTheBatchUnderTheRecordKey()
    {
        // Arrange
        //CreateNewRecord makes the new item without the name it asked for: a batch has no name field
        ItemData newItem = CruderTestAccess.CreateNewItem(_sut, null, null);
        _api.RespondWith(HttpMethod.Post, CreateBatchPath, new BatchDto { BatchId = 8, BatchName = "NewBatch" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch", newItem);

        // Assert
        Assert.Equal("NewBatch", SentBatch(HttpMethod.Post, CreateBatchPath).BatchName);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasAnotherName_CreatesTheBatchUnderTheRecordKey()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateBatchPath, new BatchDto { BatchId = 8, BatchName = "NewBatch" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch", new BatchDto { BatchId = 7, BatchName = "OldBatch" });

        // Assert
        Assert.Equal("NewBatch", SentBatch(HttpMethod.Post, CreateBatchPath).BatchName);
    }

    [Fact]
    public async Task AddRecordWithKey_WhenRecordHasBatchId_CreatesTheBatchWithoutIt()
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateBatchPath, new BatchDto { BatchId = 8, BatchName = "NewBatch" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch", new BatchDto { BatchId = 7, BatchName = "OldBatch" });

        // Assert
        Assert.Equal(0, SentBatch(HttpMethod.Post, CreateBatchPath).BatchId);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task AddRecordWithKey_WhenRecordIsBatchDto_CreatesTheBatchWithItsFlags(bool isOpen,
        bool autoCreateNextPart)
    {
        // Arrange
        _api.RespondWith(HttpMethod.Post, CreateBatchPath, new BatchDto { BatchId = 8, BatchName = "NewBatch" });

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch",
            new BatchDto { BatchName = "NewBatch", IsOpen = isOpen, AutoCreateNextPart = autoCreateNextPart });

        // Assert
        BatchDto sentBatch = SentBatch(HttpMethod.Post, CreateBatchPath);
        Assert.Equal((isOpen, autoCreateNextPart), (sentBatch.IsOpen, sentBatch.AutoCreateNextPart));
    }

    [Fact]
    public async Task AddRecordWithKey_WhenCreateFails_PrintsTheErrorOnConsole()
    {
        // Arrange
        _api.RespondWithError(HttpMethod.Post, CreateBatchPath, "create failed");

        // Act
        await CruderTestAccess.AddRecordWithKey(_sut, "NewBatch", new BatchDto { BatchName = "NewBatch" });

        // Assert
        Assert.Contains("[ERROR] create failed", _console.Lines);
    }

    [Fact]
    public async Task ChangeRecordKey_WhenBatchIsListed_CreatesTheBatchUnderTheNewNameWithItsFlags()
    {
        // Arrange
        RespondWithBatches(new BatchDto
        {
            BatchId = 7, BatchName = "OldBatch", IsOpen = true, AutoCreateNextPart = true
        });
        _api.RespondOk(HttpMethod.Delete, DeleteBatchPath);
        _api.RespondWith(HttpMethod.Post, CreateBatchPath, new BatchDto { BatchId = 8, BatchName = "NewBatch" });

        // Act
        await _sut.ChangeRecordKey("OldBatch", "NewBatch");

        // Assert
        BatchDto createdBatch = SentBatch(HttpMethod.Post, CreateBatchPath);
        Assert.Equal(("NewBatch", true, true),
            (createdBatch.BatchName, createdBatch.IsOpen, createdBatch.AutoCreateNextPart));
    }

    private void RespondWithBatches(params BatchDto[] batches)
    {
        _api.RespondWith(HttpMethod.Get, BatchesListPath, batches);
    }

    private void RespondWithStoredBatch(BatchDto batch)
    {
        _api.RespondWith(HttpMethod.Get, BatchByNamePath, new ApiNullableResult<BatchDto> { Value = batch });
    }

    private BatchDto SentBatch(HttpMethod method, string path)
    {
        RecordedRequest request = Assert.Single(_api.Requests, r => r.Method == method && r.Path == path);
        return JsonSerializer.Deserialize<BatchDto>(request.Body!)!;
    }
}
