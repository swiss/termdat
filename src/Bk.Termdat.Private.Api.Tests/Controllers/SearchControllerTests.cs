using System;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Private.Api.Controllers;
using Bogus;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class SearchControllerTests
{
    private SearchController searchController;

    private readonly ILogger<SearchController> logger = Substitute.For<ILogger<SearchController>>();
    private readonly ISearchQueryService searchQueryService = Substitute.For<ISearchQueryService>();
    private readonly IDuplicateCheckService duplicateCheckService = Substitute.For<IDuplicateCheckService>();
    private readonly Faker<RecommendQuery> recommendQueryFaker = new();
    private SearchQuery searchQuery;

    [SetUp]
    public void SetUp()
    {
        searchQueryService.ClearSubstitute();
        searchQuery = new Faker<SearchQuery>().Generate();

        var searchPageFaker = new Faker<SearchPage>();
        searchQueryService.Search(searchQuery)
            .Returns(searchPageFaker.Generate());

        searchController = new SearchController(searchQueryService, duplicateCheckService, logger);
    }

    [Test]
    public async Task Search_WithQuery_CallsSearchService()
    {
        var result = await searchController.Search(searchQuery);

        await searchQueryService.Received().Search(searchQuery);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Recommend_WithQuery_CallsSearchService()
    {
        var recommendQuery = recommendQueryFaker.Generate();
        var result = await searchController.Recommend(recommendQuery);

        await searchQueryService.Received().Recommend(recommendQuery.Phrase!, recommendQuery.SourceLanguageIds);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Recommend_WhenServiceThrows_CatchesExceptionAndReturnsOk()
    {
        var recommendQuery = recommendQueryFaker.Generate();

        searchQueryService
            .Recommend(recommendQuery.Phrase!, recommendQuery.SourceLanguageIds)
            .Throws(new ArgumentException("boom"));

        var result = await searchController.Recommend(recommendQuery);

        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Recommend_WhenQueryIsNull_ReturnsBadRequest()
    {
        var result = await searchController.Recommend(null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task Search_WhenQueryIsNull_ReturnsBadRequest()
    {
        var result = await searchController.Search(null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public async Task Search_WhenCalledWithInvalidEntryIds_ShouldReturnBadRequest()
    {
        searchQuery.EntryIds = "This is an unsplittable ID";

        searchQueryService
            .Search(searchQuery)
            .Throws(new AutoMapperMappingException("boom"));

        var result = await searchController.Search(searchQuery);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }
}
