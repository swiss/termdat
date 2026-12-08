using System.Threading.Tasks;
using Bk.Termdat.Business.Clients;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Infrastructure.Service.Tests;

[TestFixture]
internal class SearchApiStatusServiceTests
{
    private readonly ISearchApiClient searchApiClient = Substitute.For<ISearchApiClient>();
    private SearchApiHealthCheck healthCheck;

    [SetUp]
    public void SetUp()
    {
        healthCheck = new SearchApiHealthCheck(searchApiClient);
    }

    [TearDown]
    public void TearDown()
    {
        searchApiClient.ClearSubstitute();
    }

    [TestCase(true, HealthStatus.Healthy)]
    [TestCase(false, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WithAliveState_ShouldReturnExpectedStatus(bool isAlive, HealthStatus expectedStatus)
    {
        searchApiClient.IsAlive().Returns(isAlive);

        var status = await healthCheck.CheckHealthAsync(null!);

        Assert.That(status.Status, Is.EqualTo(expectedStatus));
        await searchApiClient.Received(1).IsAlive();
    }
}
