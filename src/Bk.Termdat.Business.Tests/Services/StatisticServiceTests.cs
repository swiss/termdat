using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class StatisticServiceTests
{
    private StatisticService statisticService;
    private IMapper mapper;
    private IStatisticRepository statisticRepository;
    private Statistic statistic;
    private StatisticSummary statisticSummary;
    private StatisticSummary newStatisticSummary;
    private StatisticCreate statisticCreate;
    private StatisticUpdate statisticUpdate;
    private StatisticDetail statisticDetail;
    private IEnumerable<Statistic> statistics;
    private IEnumerable<Statistic> veryOldStatistics;
    private IEnumerable<StatisticSummary> statisticSummaries;
    private StatisticSearchQuery searchQuery;
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

    [SetUp]
    public void SetUp()
    {
        mapper = Substitute.For<IMapper>();
        statisticRepository = Substitute.For<IStatisticRepository>();

        statistic = new Statistic
        {
            Id = 1,
            SearchText = "MeinSuchtext",
            SearchFields = "AB, Na, Md, PH, VE",
            Languages = "DE, FR, IT",
            NumberOfSearches = 11,
            DateLastSearch = DateTime.UtcNow,
            Created = DateTime.UtcNow,
            CreatedBy = "pp",
            Modified = DateTime.UtcNow,
            ModifiedBy = "pp",
        };

        statisticSummary = new StatisticSummary
        {
            Id = 1,
            SearchText = "MeinSuchtext2",
            SearchFields = "AB, Na, Md, PH, VE",
            Languages = "DE, FR, IT",
            NumberOfSearches = 11,
            DateLastSearch = DateTime.UtcNow,
        };

        newStatisticSummary = new StatisticSummary
        {
            SearchText = "MeinSuchtext2",
            SearchFields = "AB, Na, Md, PH, VE",
            Languages = "DE, FR, IT",
            NumberOfSearches = 11,
            DateLastSearch = DateTime.UtcNow,
        };

        statisticCreate = new StatisticCreate
        {
            SearchText = "MeinSuchtext3",
            SearchFields = "AB, Na, Md",
            Languages = "DE, FR, IT, RM, EN",
            DateLastSearch = DateTime.UtcNow,
        };

        statisticUpdate = new StatisticUpdate
        {
            Id = 1,
            SearchText = "MeinSuchtext3",
            SearchFields = "AB, Na, Md",
            Languages = "DE, FR, IT, RM, EN",
            DateLastSearch = DateTime.UtcNow,
        };

        statisticDetail = new StatisticDetail
        {
            Id = 1,
            SearchText = "MeinSuchtext4",
            SearchFields = "AB, Na, Md, PH, VE",
            Languages = "DE, FR, IT, EN",
            NumberOfSearches = 11,
            DateLastSearch = DateTime.UtcNow,
            Created = DateTime.UtcNow,
            CreatedBy = "pp",
            Modified = DateTime.UtcNow,
            ModifiedBy = "pp",
        };

        statistics = new List<Statistic>
        {
            statistic,
            new()
            {
                Id = 2,
                SearchText = "MeinSuchtext3",
                SearchFields = "AB, Na, Md, PH, VE",
                Languages = "DE, FR, IT",
                NumberOfSearches = 11,
                DateLastSearch = DateTime.UtcNow,
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            }
        };

        veryOldStatistics = new List<Statistic>
        {
            new()
            {
                Id = 9,
                SearchText = "MeinAlterSuchtext3",
                SearchFields = "AB, Na, Md, PH, VE",
                Languages = "DE, FR, IT",
                NumberOfSearches = 12,
                DateLastSearch = DateTime.UtcNow.AddDays(-700),
                Created = DateTime.UtcNow.AddDays(-700),
                CreatedBy = "pp Ahn",
                Modified = DateTime.UtcNow.AddDays(-700),
                ModifiedBy = "pp Ahn",
            },
            new()
            {
                Id = 10,
                SearchText = "MeinUralterSuchtext4",
                SearchFields = "AB, Na, Md, PH, VE",
                Languages = "DE, FR, IT",
                NumberOfSearches = 12,
                DateLastSearch = DateTime.UtcNow.AddDays(-1700),
                Created = DateTime.UtcNow.AddDays(-1700),
                CreatedBy = "pp Urahn",
                Modified = DateTime.UtcNow.AddDays(-1700),
                ModifiedBy = "pp Urahn",
            }
        };

        statisticSummaries = new List<StatisticSummary>
        {
            statisticSummary,
            new()
            {
                Id = 2,
                SearchText = "TermdatSuche",
                SearchFields = "AB, Na, Md, PH, VE",
                Languages = "DE, FR, IT, RM, EN",
                NumberOfSearches = 7,
                DateLastSearch = DateTime.UtcNow,
            }
        };

        searchQuery = new StatisticSearchQuery
        {
            Phrase = string.Empty,
            FromDate = DateTime.UtcNow.AddDays(-365),
            ToDate = DateTime.UtcNow,
        };

        statisticRepository.GetById(1).Returns(statistic);
        statisticRepository.GetAll().Returns(statistics);
        statisticRepository.GetBySummary(statisticSummary).Returns(statistic);
        statisticRepository.GetBySearchQuery(searchQuery).Returns(statistics);
        statisticRepository.GetObsoleteStatistics().Returns(veryOldStatistics);

        mapper.Map<Statistic>(statisticSummary).Returns(statistic);
        mapper.Map<StatisticDetail>(statistic).Returns(statisticDetail);
        mapper.Map<IEnumerable<StatisticSummary>>(statistics).Returns(statisticSummaries);
        mapper.Map<Statistic>(statisticUpdate).Returns(statistic);
        mapper.Map<Statistic>(statisticCreate).Returns(statistic);
        mapper.Map<StatisticUpdate>(statisticSummary).Returns(statisticUpdate);
        mapper.Map<StatisticCreate>(newStatisticSummary).Returns(statisticCreate);

        statisticService = new StatisticService(mapper, statisticRepository, unitOfWork, Substitute.For<ILogger<StatisticService>>());
    }

    [TearDown]
    public void TearDown()
    {
        mapper.ClearSubstitute();
        statisticRepository.ClearSubstitute();
        unitOfWork.ClearSubstitute();
    }

    [Test]
    public async Task GetAll_WhenCalled_ShouldReturnStatistic()
    {
        var allStatistics = await statisticService.GetAll();

        await statisticRepository.Received(1).GetAll();
        mapper.Received(1).Map<IEnumerable<StatisticSummary>>(statistics);
        Assert.That(allStatistics.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetBySearchQuery_WhenCalled_ShouldReturnStatistic()
    {
        var searchResult = await statisticService.GetBySearchQuery(searchQuery);

        await statisticRepository.Received(1).GetBySearchQuery(searchQuery);
        mapper.Received(1).Map<IEnumerable<StatisticSummary>>(Arg.Any<IEnumerable<Statistic>>());

        Assert.That(searchResult.TotalCount, Is.EqualTo(2));
    }

    [Test]
    public async Task Create_WhenCalled_ShouldReturnStatisticDetail()
    {
        var result = await statisticService.Create(statisticCreate);

        mapper.Received().Map<Statistic>(statisticCreate);

        await statisticRepository.Received().Create(statistic);
        await unitOfWork.Received().SaveChangesAsync();
        await statisticRepository.Received(1).GetById(statistic.Id);
        mapper.Received().Map<StatisticDetail>(statistic);

        Assert.That(result, Is.EqualTo(statisticDetail));
    }

    [Test]
    public async Task CreateOrUpdateStatistic_WhenExisting_ShouldCallUpdate()
    {
        var result = await statisticService.CreateOrUpdateStatistic(statisticSummary);

        mapper.Received(1).Map<StatisticUpdate>(statisticSummary);

        Assert.That(result, Is.EqualTo(statisticDetail));
    }

    [Test]
    public async Task CreateOrUpdateStatistic_WhenNotExisting_ShouldCallCreate()
    {
        var result = await statisticService.CreateOrUpdateStatistic(newStatisticSummary);

        mapper.Received(1).Map<StatisticCreate>(newStatisticSummary);

        Assert.That(result, Is.EqualTo(statisticDetail));
    }

    [Test]
    public async Task Update_WhenNotExisting_ShouldThrowEntityNotFoundException()
    {
        statisticUpdate.Id = 999;
        statisticRepository.GetById(0).Returns(Task.FromResult<Statistic>(null));

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await statisticService.Update(statisticUpdate));
        await statisticRepository.Received().GetById(999);
    }

    [Test]
    public async Task Update_WhenCalled_ShouldReturnStatisticDetail()
    {
        var firstStatistic = statistics.First();
        mapper.Map<Statistic>(statisticUpdate).Returns(firstStatistic);
        mapper.Map<StatisticDetail>(statistic).Returns(statisticDetail);

        var result = await statisticService.Update(statisticUpdate);

        statisticRepository.Received(1).Update(statistic, firstStatistic);
        Assert.That(result, Is.EqualTo(statisticDetail));
    }

    [Test]
    public async Task Delete_WhenNotExisting_ShouldThrowEntityNotFoundException()
    {
        statisticUpdate.Id = 0;
        statisticRepository.GetById(0).Returns(Task.FromResult<Statistic>(null));

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await statisticService.Delete(statisticUpdate.Id));
        await statisticRepository.Received().GetById(0);
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldCallRepository()
    {
        await statisticService.Delete(1);

        await statisticRepository.Received(1).GetById(Arg.Is(1));
        statisticRepository.Received(1).Delete(Arg.Any<Statistic>());
        await unitOfWork.Received(1).SaveChangesAsync();
    }

    [Test]
    public async Task DeleteBySearchQuery_WhenCalled_ShouldCallRepository()
    {
        await statisticService.DeleteBySearchQuery(searchQuery);

        await statisticRepository.Received(1).GetBySearchQuery(searchQuery);

        statisticRepository.Received(2).Delete(Arg.Any<Statistic>());
    }

    [Test]
    public async Task DeleteObsoleteStatistics_WhenCalled_ShouldCallRepository()
    {
        await statisticService.DeleteObsoleteStatistics();

        await statisticRepository.Received(1).GetObsoleteStatistics();

        statisticRepository.Received(1).DeleteStatistics(Arg.Any<IEnumerable<Statistic>>());
    }
}
