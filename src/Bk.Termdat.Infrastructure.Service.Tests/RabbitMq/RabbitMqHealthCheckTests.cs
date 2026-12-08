using System;
using System.Threading.Tasks;
using Bk.Termdat.Infrastructure.Service.RabbitMq;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using RabbitMQ.Client;

namespace Bk.Termdat.Infrastructure.Service.Tests.RabbitMq;

[TestFixture]
internal class RabbitMqHealthCheckTests
{
    private readonly IRabbitMqChannelFactory channelFactory = Substitute.For<IRabbitMqChannelFactory>();

    private RabbitMqHealthCheck healthCheck;

    [SetUp]
    public void SetUp()
    {
        healthCheck = new RabbitMqHealthCheck(channelFactory);
    }

    [TearDown]
    public void TearDown()
    {
        channelFactory.ClearSubstitute();
    }

    [TestCase(true, HealthStatus.Healthy)]
    [TestCase(false, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WithChannelOpenState_ReturnsExpectedStatus(bool isOpen, HealthStatus expectedStatus)
    {
        var channel = Substitute.For<IChannel>();
        channel.IsOpen.Returns(isOpen);
        channelFactory.CreateChannel().Returns(channel);

        var result = await healthCheck.CheckHealthAsync(null!);

        Assert.That(result.Status, Is.EqualTo(expectedStatus));
    }

    [Test]
    public async Task CheckHealthAsync_WithException_ReturnsUnhealthy()
    {
        channelFactory.CreateChannel().Throws(new ArgumentException("SHOULD BE CAUGHT"));

        var result = await healthCheck.CheckHealthAsync(null!);

        Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
    }
}
