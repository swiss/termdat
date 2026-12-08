using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Configuration;
using Bk.Termdat.Search.Api.BackgroundServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Search.Api.Tests.BackgroundServices;

[TestFixture]
internal class CreateIndexBackgroundServiceTests
{
    private ServiceProvider serviceProvider;
    private ILogger<CreateIndexBackgroundService> logger;
    private ISearchIndexService searchIndexService;

    [SetUp]
    public void Setup()
    {
        logger = Substitute.For<ILogger<CreateIndexBackgroundService>>();
        searchIndexService = Substitute.For<ISearchIndexService>();
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddScoped(_ => searchIndexService);
        serviceProvider = serviceCollection.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown()
    {
        serviceProvider.Dispose();
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task ExecuteAsync_DependingOnRecreateIndexOnStartUp_CreatesIndexOnlyWhenEnabled(
        bool recreateIndex,
        int expectedCreateIndexCalls)
    {
        using var backgroundService = CreateService(recreateIndex);
        using var source = new CancellationTokenSource();
        await backgroundService.StartAsync(source.Token);
        await backgroundService.ExecuteTask!;

        await searchIndexService.ReceivedWithAnyArgs(expectedCreateIndexCalls).CreateIndex(source.Token);
    }

    private CreateIndexBackgroundService CreateService(bool recreateIndex)
    {
        var searchOptions = Options.Create(new SearchOptions
        {
            PreferredEntrySequenceId = "1",
            ContinueOnError = false,
            RecreateIndexOnStartUp = recreateIndex,
        });

        return new CreateIndexBackgroundService(logger, serviceProvider, searchOptions);
    }
}
