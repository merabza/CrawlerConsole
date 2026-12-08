using System;
using System.Collections.Generic;
using System.Linq;
using AppCliTools.CliMenu;
using AppCliTools.CliTools.Services.MenuBuilder;
using CrawlerConsole.DependencyInjection;
using CrawlerConsole.Menu;
using CrawlerConsoleData.Models;
using Microsoft.Extensions.DependencyInjection;
using ParametersManagement.LibParameters;
using SystemTools.SystemToolsShared;
using Xunit;

namespace CrawlerConsole.Tests.DependencyInjection;

public sealed class CrawlerServicesTests
{
    private const string AppName = "CrawlerConsoleTest";
    private const string ParametersFileName = "CrawlerConsoleTest.json";

    //no management api client is chosen, as on the first start; without a log folder no log file is written
    private readonly CrawlerConsoleParameters _parameters = new();
    private readonly ServiceCollection _services = new();

    [Fact]
    public void AddServices_Always_ReturnsTheGivenServiceCollection()
    {
        // Act
        IServiceCollection result = _services.AddServices(AppName, _parameters, ParametersFileName);

        // Assert
        Assert.Same(_services, result);
    }

    [Fact]
    public void AddServices_WithoutManagementApiClient_RegistersEveryMainMenuStrategy()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        List<string> registeredStrategyNames =
        [
            .. provider.GetServices<IMenuCommandFactoryStrategy>().Select(s => s.GetType().Name),
            .. provider.GetServices<IMenuCommandListFactoryStrategy>().Select(s => s.GetType().Name)
        ];

        // Assert
        Assert.All(MenuData.MainMenuCommandFactoryStrategyNames,
            strategyName => Assert.Contains(strategyName, registeredStrategyNames));
    }

    [Fact]
    public void AddServices_Always_RegistersEveryServiceSoThatItCanBeCreated()
    {
        // Arrange
        _services.AddServices(AppName, _parameters, ParametersFileName);

        // Act
        Exception? exception = Record.Exception(() =>
        {
            using ServiceProvider provider =
                _services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        });

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void AddServices_Always_RegistersCrawlerMenuBuilder()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        var menuBuilder = provider.GetRequiredService<IMenuBuilder>();

        // Assert
        Assert.IsType<CrawlerMenuBuilder>(menuBuilder);
    }

    [Fact]
    public void AddServices_Always_RegistersParametersManagerWithTheGivenParameters()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        var parametersManager = provider.GetRequiredService<IParametersManager>();

        // Assert
        Assert.Same(_parameters, parametersManager.Parameters);
    }

    [Fact]
    public void AddServices_Always_RegistersParametersManagerWithTheGivenFileName()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        var parametersManager = provider.GetRequiredService<IParametersManager>();

        // Assert
        Assert.Equal(ParametersFileName, parametersManager.ParametersFileName);
    }

    [Fact]
    public void AddServices_Always_RegistersTheAppName()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        var app = provider.GetRequiredService<IApplication>();

        // Assert
        Assert.Equal(AppName, app.AppName);
    }

    private ServiceProvider BuildProvider()
    {
        return _services.AddServices(AppName, _parameters, ParametersFileName).BuildServiceProvider();
    }
}
