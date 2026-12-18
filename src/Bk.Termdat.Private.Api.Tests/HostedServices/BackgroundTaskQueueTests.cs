using System;
using System.Threading;
using System.Threading.Tasks;
using Bk.Termdat.Private.Api.HostedServices;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.HostedServices;

[TestFixture]
internal sealed class BackgroundTaskQueueTests
{
    [Test]
    public async Task QueueBackgroundWorkItemAsync_NullWorkItem_ThrowsArgumentNullException()
    {
        var queue = new BackgroundTaskQueue(capacity: 2);

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await queue.QueueBackgroundWorkItemAsync(null!));
    }

    [Test]
    public async Task DequeueBackgroundWorkItemAsync_WithMultipleQueuedItems_PreservesFifoOrder()
    {
        var queue = new BackgroundTaskQueue(capacity: 3);
        Func<CancellationToken, IServiceProvider, Task> first = (_, _) => Task.CompletedTask;
        Func<CancellationToken, IServiceProvider, Task> second = (_, _) => Task.CompletedTask;

        await queue.QueueBackgroundWorkItemAsync(first);
        await queue.QueueBackgroundWorkItemAsync(second);

        var dequeuedFirst = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);
        var dequeuedSecond = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dequeuedFirst, Is.SameAs(first));
            Assert.That(dequeuedSecond, Is.SameAs(second));
        }
    }

    [Test]
    public async Task DequeueBackgroundWorkItemAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        var queue = new BackgroundTaskQueue(capacity: 1);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.CatchAsync<OperationCanceledException>(async () => await queue.DequeueBackgroundWorkItemAsync(cts.Token));
    }
}
