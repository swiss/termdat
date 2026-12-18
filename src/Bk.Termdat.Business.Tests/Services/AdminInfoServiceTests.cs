using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Clients;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class AdminInfoServiceTests
{
    private AdminInfoService adminInfoService;
    private IMapper mapper;
    private IAdminInfoRepository adminInfoRepository;
    private IEntryRepository entryRepository;
    private ISearchQueueClient searchQueueClient;
    private AdminInfo adminInfo;
    private AdminInfoSummary adminInfoSummary;
    private AdminInfoCreate adminInfoCreate;
    private AdminInfoUpdate adminInfoUpdate;
    private AdminInfoDetail adminInfoDetail;
    private IEnumerable<AdminInfo> adminInfos;
    private IEnumerable<AdminInfoSummary> adminInfoSummaries;
    private IEnumerable<AdminInfoWithEntryCount> adminInfosWithEntryCount;
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private const string CurrentEmail = "test@test.ch";
    private const string Code = "AdminInfo 1";

    [SetUp]
    public void SetUp()
    {
        mapper = Substitute.For<IMapper>();
        adminInfoRepository = Substitute.For<IAdminInfoRepository>();
        entryRepository = Substitute.For<IEntryRepository>();
        searchQueueClient = Substitute.For<ISearchQueueClient>();
        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);

        adminInfo = new AdminInfo
        {
            Id = 1,
            Code = "AdminInfo 1",
            Created = DateTime.UtcNow,
            CreatedBy = "pp",
            Modified = DateTime.UtcNow,
            ModifiedBy = "pp",
        };

        adminInfoSummary = new AdminInfoSummary
        {
            Id = 1,
            Code = "AdminInfo 1"
        };

        adminInfoCreate = new AdminInfoCreate
        {
            Code = "AdminInfo 1",
            Description = "Description 1",
        };

        adminInfoUpdate = new AdminInfoUpdate
        {
            Id = 1,
            Code = "AdminInfo 1",
            Description = "Description 1",
        };

        adminInfoDetail = new AdminInfoDetail
        {
            Id = 1,
            Code = "AdminInfo 1",
            Created = DateTime.UtcNow,
            CreatedBy = "pp",
            Modified = DateTime.UtcNow,
            ModifiedBy = "pp",
            EntryCount = 2
        };

        adminInfos = new List<AdminInfo>
        {
            adminInfo,
            new() {
                Id = 2,
                Code = "AdminInfo 2",
                Description = "Rosanna",
                Created = DateTime.UtcNow,
                CreatedBy = "pp",
                Modified = DateTime.UtcNow,
                ModifiedBy = "pp",
            }
        };

        adminInfoSummaries = new List<AdminInfoSummary>
        {
            adminInfoSummary,
            new() {
                Id = 2,
                Code = "AdminInfo 2"
            }
        };

        adminInfosWithEntryCount = adminInfos.Select(o => new AdminInfoWithEntryCount
        {
            AdminInfo = o,
            EntryCount = o.Id == 1 ? 12 : 0
        });

        adminInfoRepository.GetByCode("AdminInfo 1").Returns(adminInfo);
        adminInfoRepository.GetById(1).Returns(adminInfo);
        adminInfoRepository.GetAll().Returns(adminInfos);
        adminInfoRepository.GetAllDetails().Returns(adminInfosWithEntryCount);

        mapper.Map<AdminInfo>(adminInfoSummary).Returns(adminInfo);
        mapper.Map<AdminInfoDetail>(adminInfo).Returns(adminInfoDetail);
        mapper.Map<IEnumerable<AdminInfoSummary>>(adminInfos).Returns(adminInfoSummaries);
        mapper.Map<AdminInfo>(adminInfoCreate).Returns(adminInfo);

        adminInfoService = new AdminInfoService(mapper, adminInfoRepository, entryRepository, searchQueueClient, identityService, unitOfWork, Substitute.For<ILogger<AdminInfoService>>());
    }

    [TearDown]
    public void TearDown()
    {
        mapper.ClearSubstitute();
        adminInfoRepository.ClearSubstitute();
        identityService.ClearSubstitute();
        unitOfWork.ClearSubstitute();
        entryRepository.ClearSubstitute();
        searchQueueClient.ClearSubstitute();
    }

    [Test]
    public async Task GetAll_WhenCalled_ShouldReturnAdminInfos()
    {
        var allAdminInfos = await adminInfoService.GetAll();

        await adminInfoRepository.Received(1).GetAll();
        mapper.Received(1).Map<IEnumerable<AdminInfoSummary>>(adminInfos);
        Assert.That(allAdminInfos.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetByCode_WhenCalled_ShouldReturnAdminInfoDetail()
    {
        var result = await adminInfoService.GetByCode(Code);

        await adminInfoRepository.Received(1).GetByCode(Code);
        mapper.Received(1).Map<AdminInfoDetail>(adminInfo);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(1));
            Assert.That(result.Code, Is.EqualTo(Code));
        }
    }

    [Test]
    public async Task Create_WhenCalled_ShouldReturnAdminInfoDetail()
    {
        var result = await adminInfoService.Create(adminInfoCreate);

        mapper.Received().Map<AdminInfo>(adminInfoCreate);

        await adminInfoRepository.Received().Create(adminInfo);
        await unitOfWork.Received().SaveChangesAsync();
        await adminInfoRepository.GetById(adminInfo.Id);
        mapper.Received().Map<AdminInfoDetail>(adminInfo);

        Assert.That(result, Is.EqualTo(adminInfoDetail));
    }

    [Test]
    public async Task GetOrCreateAdminInfos_WhenExisting_ShouldNotCallCreate()
    {
        var result = await adminInfoService.GetOrCreateAdminInfos(adminInfoSummary);

        mapper.Received(1).Map<AdminInfoDetail>(adminInfo);

        await adminInfoRepository.Received().GetByCode(Code);

        Assert.That(result, Is.EqualTo(adminInfoDetail));
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldReturnCollectionDetails()
    {
        var adminInfoDetails = new List<AdminInfoDetail> {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Code = adminInfos.First().Code,
                EntryCount = 12
            },
             new()
             {
                CreatedBy = null,
                ModifiedBy = null,
                Code = adminInfos.Last().Code,
                EntryCount = 0
            }
        };
        mapper.Map<IEnumerable<AdminInfoDetail>>(adminInfosWithEntryCount).Returns(adminInfoDetails);

        var result = (await adminInfoService.GetAllDetails()).ToList();
        Assert.That(result, Is.EqualTo(adminInfoDetails));
    }

    [Test]
    public async Task GetDetails_WhenCalled_ShouldReturnAdminInfoUpdate()
    {
        mapper.Map<AdminInfoUpdate>(adminInfos.First()).Returns(adminInfoUpdate);

        var result = await adminInfoService.GetDetails(1);
        Assert.That(result, Is.EqualTo(adminInfoUpdate));
    }

    [Test]
    public async Task GetDetails_WhenNotExisting_ShouldThrowEntityNotFoundException()
    {
        adminInfoRepository.GetById(0).Returns(Task.FromResult<AdminInfo>(null));
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await adminInfoService.GetDetails(0));

        await adminInfoRepository.Received().GetById(0);
    }

    [Test]
    public async Task Update_WhenNotExisting_ShouldThrowEntityNotFoundException()
    {
        adminInfoUpdate.Id = 0;
        adminInfoRepository.GetById(0).Returns(Task.FromResult<AdminInfo>(null));

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await adminInfoService.Update(adminInfoUpdate));
        await adminInfoRepository.Received().GetById(0);
    }

    [Test]
    public async Task Update_WhenCalled_ShouldReturnAdminInfoDetail()
    {
        var info = adminInfos.First();
        mapper.Map<AdminInfo>(adminInfoUpdate).Returns(info);
        mapper.Map<AdminInfoDetail>(info).Returns(adminInfoDetail);
        adminInfoRepository.Update(info, info);

        var result = await adminInfoService.Update(adminInfoUpdate);
        Assert.That(result, Is.EqualTo(adminInfoDetail));
    }

    [Test]
    public async Task Delete_WhenNotExisting_ShouldThrowEntityNotFoundException()
    {
        adminInfoUpdate.Id = 0;
        adminInfoRepository.GetById(0).Returns(Task.FromResult<AdminInfo>(null));

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await adminInfoService.Delete(adminInfoUpdate.Id));
        await adminInfoRepository.Received().GetById(0);
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldCallRepository()
    {
        await adminInfoService.Delete(1);

        await adminInfoRepository.Received(1).GetById(Arg.Is(1));
        adminInfoRepository.Received(1).Delete(Arg.Any<AdminInfo>());
        await unitOfWork.Received(1).SaveChangesAsync();
    }
}
