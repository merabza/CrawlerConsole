using System;
using CrawlerConsole.MenuCommands;
using CrawlerConsole.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CrawlerConsole.Tests.MenuCommands;

public sealed class StartPointSubMenuCliMenuCommandTests : IDisposable
{
    private const string TaskName = "test";
    private const string StartPoint = "top.ge";

    private readonly FakeCrawlerServiceApi _api = new();
    private readonly Mock<ILogger> _logger = new();

    public void Dispose()
    {
        _api.Dispose();
    }

    [Fact]
    public void Name_IsTheStartPointAndNotTheTaskName()
    {
        // Act
        var sut = new StartPointSubMenuCliMenuCommand(_api.CreateClient(_logger.Object), TaskName, StartPoint);

        // Assert
        Assert.Equal(StartPoint, sut.Name);
    }
}
