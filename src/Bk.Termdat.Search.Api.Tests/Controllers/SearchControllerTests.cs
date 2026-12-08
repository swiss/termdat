using System;
using System.Collections.Generic;
using AutoFixture;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Search.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Search.Api.Tests.Controllers;

[TestFixture]
internal class SearchControllerTests
{
    private SearchController searchController;

    private readonly ILogger<SearchController> logger = Substitute.For<ILogger<SearchController>>();
    private readonly ISearchRepository searchRepository = Substitute.For<ISearchRepository>();
    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private readonly Fixture fixture = new();

    private SearchFilterParameter searchFilterParameter;
    private SearchFields searchFields;
    private SearchResult searchResult;
    private string searchPhrase;
    private IEnumerable<int> languageIds;
    private IEnumerable<string> recommendResult;

    [SetUp]
    public void SetUp()
    {
        searchFilterParameter = fixture.Create<SearchFilterParameter>();
        searchFields = fixture.Create<SearchFields>();
        searchResult = fixture.Create<SearchResult>();
        searchPhrase = fixture.Create<string>();
        languageIds = fixture.CreateMany<int>();
        recommendResult = fixture.CreateMany<string>();

        searchController = new SearchController(searchRepository, authorizationService, logger);
    }

    [TearDown]
    public void TearDown()
    {
        searchRepository.ClearSubstitute();
        authorizationService.ClearSubstitute();
    }

    private static readonly TestCaseData[] isAdminCases =
    [
        new TestCaseData(true),
        new TestCaseData(false),
    ];

    [TestCaseSource(nameof(isAdminCases))]
    public void Search_WithIsAdmin_CallsSearchRepository(bool isAdmin)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        searchRepository.Search(searchFilterParameter, searchFields, isAdmin, isAdmin)
            .Returns(searchResult);

        var result = searchController.Search(searchFilterParameter, searchFields);

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }

        searchRepository.Received().Search(searchFilterParameter, searchFields, isAdmin, isAdmin);
    }

    [TestCaseSource(nameof(isAdminCases))]
    public void Recommend_WithAuthorization_CallsSearchRepository(bool isAdmin)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        searchRepository.Recommend(searchPhrase, languageIds, isAdmin, isAdmin)
            .Returns(recommendResult);

        var result = searchController.Recommend(searchPhrase, languageIds);

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }

        searchRepository.Received().Recommend(searchPhrase, languageIds, isAdmin, isAdmin);
    }

    [Test]
    public void Recommend_WhenRepositoryThrows_CatchesExceptionAndReturnsEmpty()
    {
        searchRepository
            .Recommend(searchPhrase, languageIds, Arg.Any<bool>(), Arg.Any<bool>())
            .Throws(new ArgumentException("boom"));

        var result = searchController.Recommend(searchPhrase, languageIds);

        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.Empty);
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public void Recommend_WithNullQuery_ReturnsBadRequest()
    {
        var result = searchController.Recommend(null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }

    [Test]
    public void Search_WithNullQuery_ReturnsBadRequest()
    {
        var result = searchController.Search(null!, null!);

        Assert.That(result, Is.InstanceOf<BadRequestResult>());
    }
}
