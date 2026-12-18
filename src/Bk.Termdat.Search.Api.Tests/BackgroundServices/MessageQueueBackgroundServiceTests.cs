using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Messages;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Infrastructure.Service;
using Bk.Termdat.Infrastructure.Service.RabbitMq;
using Bk.Termdat.Search.Api.BackgroundServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Bk.Termdat.Search.Api.Tests.BackgroundServices;

[TestFixture]
internal sealed class MessageQueueBackgroundServiceTests
{
    private IRabbitMqChannelFactory channelFactory;
    private IChannel channel;
    private ISearchRepository searchRepository;
    private IEntryRepository entryRepository;
    private ServiceProvider serviceProvider;

    [SetUp]
    public void SetUp()
    {
        channelFactory = Substitute.For<IRabbitMqChannelFactory>();
        channel = Substitute.For<IChannel>();
        searchRepository = Substitute.For<ISearchRepository>();
        entryRepository = Substitute.For<IEntryRepository>();

        channelFactory.GetQueueName().Returns("search-queue");
        channelFactory.CreateChannel().Returns(channel);

        var services = new ServiceCollection();
        services.AddScoped(_ => new SearchIndexEntryEventConsumer(searchRepository, entryRepository, NullLogger<SearchIndexEntryEventConsumer>.Instance));
        serviceProvider = services.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown()
    {
        channel.Dispose();
        serviceProvider.Dispose();
    }

    [Test]
    public async Task ExecuteAsync_WithAddUpdateDeleteMessages_DispatchesAndAcks()
    {
        List<IndexEntry>? addedEntries = null;
        List<IndexEntry>? updatedEntries = null;
        List<int>? deletedEntryIds = null;
        searchRepository.When(r => r.AddEntries(Arg.Any<IEnumerable<IndexEntry>>()))
            .Do(call => addedEntries = [.. call.Arg<IEnumerable<IndexEntry>>()]);
        searchRepository.When(r => r.UpdateEntries(Arg.Any<IEnumerable<IndexEntry>>()))
            .Do(call => updatedEntries = [.. call.Arg<IEnumerable<IndexEntry>>()]);
        searchRepository.When(r => r.DeleteEntries(Arg.Any<IEnumerable<int>>()))
            .Do(call => deletedEntryIds = [.. call.Arg<IEnumerable<int>>()]);

        using var service = new MessageQueueBackgroundService(channelFactory, serviceProvider.GetRequiredService<IServiceScopeFactory>());
        await service.StartAsync(CancellationToken.None);
        if (service.ExecuteTask is not null)
        {
            await service.ExecuteTask;
        }

        var capturedConsumer = channel.ReceivedCalls()
            .SelectMany(c => c.GetArguments())
            .OfType<AsyncEventingBasicConsumer>()
            .SingleOrDefault();

        Assert.That(capturedConsumer, Is.Not.Null);

        var addPayload = JsonSerializer.SerializeToUtf8Bytes(new SearchIndexEntryAddEvent
        {
            IndexEntries = [new IndexEntry { EntryId = 10, LanguageId = 1, SequenceId = 1 }]
        });
        await capturedConsumer!.HandleBasicDeliverAsync(
            "tag", deliveryTag: 1, redelivered: false, exchange: "ex", routingKey: "search.index.add",
            properties: new BasicProperties(), body: new ReadOnlyMemory<byte>(addPayload), CancellationToken.None);

        var updatePayload = JsonSerializer.SerializeToUtf8Bytes(new SearchIndexEntryUpdateEvent
        {
            IndexEntries = [new IndexEntry { EntryId = 20, LanguageId = 1, SequenceId = 1 }]
        });
        await capturedConsumer.HandleBasicDeliverAsync(
            "tag", deliveryTag: 2, redelivered: false, exchange: "ex", routingKey: "search.index.update",
            properties: new BasicProperties(), body: new ReadOnlyMemory<byte>(updatePayload), CancellationToken.None);

        var deletePayload = JsonSerializer.SerializeToUtf8Bytes(new SearchIndexEntryDeleteEvent
        {
            EntryIds = [30, 31]
        });
        await capturedConsumer.HandleBasicDeliverAsync(
            "tag", deliveryTag: 3, redelivered: false, exchange: "ex", routingKey: "search.index.delete",
            properties: new BasicProperties(), body: new ReadOnlyMemory<byte>(deletePayload), CancellationToken.None);

        await service.StopAsync(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(addedEntries?.Select(e => e.EntryId), Is.EqualTo(new[] { 10 }));
            Assert.That(updatedEntries?.Select(e => e.EntryId), Is.EqualTo(new[] { 20 }));
            Assert.That(deletedEntryIds, Is.EqualTo(new[] { 30, 31 }));
        }

        searchRepository.Received(1).AddEntries(Arg.Any<IEnumerable<IndexEntry>>());
        searchRepository.Received(1).UpdateEntries(Arg.Any<IEnumerable<IndexEntry>>());
        searchRepository.Received(1).DeleteEntries(Arg.Any<IEnumerable<int>>());
        await channel.Received(1).BasicAckAsync(1, false, Arg.Any<CancellationToken>());
        await channel.Received(1).BasicAckAsync(2, false, Arg.Any<CancellationToken>());
        await channel.Received(1).BasicAckAsync(3, false, Arg.Any<CancellationToken>());
    }
}
