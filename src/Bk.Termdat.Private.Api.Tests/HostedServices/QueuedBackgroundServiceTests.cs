using System;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Private.Api.HostedServices;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.HostedServices;

[TestFixture]
internal sealed class QueuedBackgroundServiceTests
{
    [Test]
    public async Task ExecuteAsync_WorkItemThrows_ContinuesProcessingSubsequentItems()
    {
        var queue = new BackgroundTaskQueue(capacity: 4);
        var serviceProvider = Substitute.For<IServiceProvider>();
        var secondExecuted = new TaskCompletionSource<IServiceProvider>(TaskCreationOptions.RunContinuationsAsynchronously);

        await queue.QueueBackgroundWorkItemAsync((_, _) => throw new InvalidOperationException("boom"));
        await queue.QueueBackgroundWorkItemAsync((_, sp) =>
        {
            secondExecuted.TrySetResult(sp);
            return Task.CompletedTask;
        });

        using var service = new QueuedBackgroundService(queue, NullLogger<QueuedBackgroundService>.Instance, serviceProvider);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StartAsync(cts.Token);
        var receivedProvider = await secondExecuted.Task.WaitAsync(cts.Token);
        await service.StopAsync(CancellationToken.None);

        Assert.That(receivedProvider, Is.SameAs(serviceProvider));
    }
}
