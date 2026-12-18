using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Common.Resources;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class OfficeServiceTests
{
    private OfficeService officeService;
    private IOfficeRepository officeRepository;
    private IMapper mapper;
    private IEnumerable<DomainModels.Office> offices;
    private IIdentityService identityService;
    private IUnitOfWork unitOfWork;
    private ILanguageDescriptionMapper languageDescriptionMapper;
    private OfficeCreate officeCreate;
    private OfficeDetail officeDetail;
    private OfficeUpdate officeUpdate;
    private IEnumerable<OfficeWithEntryCount> officesWithEntryCount;
    private readonly string currentEmail = "me@me.com";

    [SetUp]
    public void SetUp()
    {
        mapper = Substitute.For<IMapper>();
        officeRepository = Substitute.For<IOfficeRepository>();
        identityService = Substitute.For<IIdentityService>();
        unitOfWork = Substitute.For<IUnitOfWork>();
        languageDescriptionMapper = Substitute.For<ILanguageDescriptionMapper>();
        officeService = new OfficeService(mapper, officeRepository, identityService, unitOfWork,
             languageDescriptionMapper);

        offices = new List<DomainModels.Office>
        {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Code = "ABC123",
                Entries = new List<DomainModels.Entry>()
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                Code = "DEF456",
            }
        };
        officeCreate = new OfficeCreate
        {
            Code = "Code1",
            DescriptionDe = "de",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionEn = "en",
            DescriptionRm = "rm"
        };
        officeUpdate = new OfficeUpdate
        {
            Id = 1,
            Code = "abc45",
            DescriptionDe = "de",
            DescriptionFr = "fr",
            DescriptionEn = "en",
            DescriptionRm = "rm",
            DescriptionIt = "it"
        };
        officeDetail = new OfficeDetail
        {
            Id = 1,
            Code = officeCreate.Code,
            CreatedBy = currentEmail,
            ModifiedBy = currentEmail,
            Name = "name1",
            EntryCount = 2
        };
        officesWithEntryCount = offices.Select(o => new OfficeWithEntryCount
        {
            Office = o,
            EntryCount = o.Id == 1 ? 12 : 0
        });

        identityService.GetCurrentEmail().Returns(currentEmail);

        officeRepository.GetById(1).Returns(offices.First());
        officeRepository.GetAllDetails().Returns(officesWithEntryCount);

        mapper.Map<DomainModels.Office>(officeCreate).Returns(offices.First());
        mapper.Map<OfficeDetail>(offices.First()).Returns(officeDetail);
    }

    [TearDown]
    public void TearDown()
    {
        mapper.ClearSubstitute();
        officeRepository.ClearSubstitute();
        identityService.ClearSubstitute();
        unitOfWork.ClearSubstitute();
    }

    [Test]
    public async Task Create_WithValidOffice_ReturnsOfficeDetail()
    {
        var result = await officeService.Create(officeCreate);
        await officeRepository.Received().Create(offices.First());
        await unitOfWork.Received().SaveChangesAsync();
        Assert.That(result, Is.EqualTo(officeDetail));
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsMappedOffices()
    {
        officeRepository.GetAll().Returns(offices);
        var mappedOffices = new List<OfficeSummary>();
        mapper.Map<IEnumerable<OfficeSummary>>(offices).Returns(mappedOffices);

        var result = await officeService.GetAll();

        Assert.That(result, Is.SameAs(mappedOffices));
    }

    [Test]
    public async Task GetDetails_ForExistingId_ReturnsOfficeUpdate()
    {
        mapper.Map<OfficeUpdate>(offices.First()).Returns(officeUpdate);

        var result = await officeService.GetDetails(1);
        Assert.That(result, Is.EqualTo(officeUpdate));
    }

    [Test]
    public async Task GetDetails_WhenNotFound_ThrowsEntityNotFoundException()
    {
        officeRepository.GetById(0).Returns(Task.FromResult<DomainModels.Office>(null));
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await officeService.GetDetails(0));

        await officeRepository.Received().GetById(0);
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ReturnsOfficeDetails()
    {
        var officeDetails = new List<OfficeDetail> {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Code = offices.First().Code,
                EntryCount = 12
            },
             new()
             {
                CreatedBy = null,
                ModifiedBy = null,
                Code = offices.Last().Code,
                EntryCount = 0
            }
        };
        mapper.Map<IEnumerable<OfficeDetail>>(officesWithEntryCount).Returns(officeDetails);

        var result = (await officeService.GetAllDetails()).ToList();
        Assert.That(result, Is.EqualTo(officeDetails));
    }

    [Test]
    public async Task Delete_WhenOfficeHasNoEntries_DeletesOffice()
    {
        await officeService.Delete(1);

        await officeRepository.Received(1).GetById(Arg.Is(1));
        officeRepository.GetEntryCountById(1).Returns(0);
        officeRepository.Received(1).Delete(Arg.Any<DomainModels.Office>());
        await unitOfWork.Received(1).SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenOfficeHasEntries_ThrowsBusinessValidationException()
    {
        officeRepository.GetById(1).Returns(new DomainModels.Office
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "OFFICE1",
            Entries = new List<DomainModels.Entry>
            {
                new() { CreatedBy = null, ModifiedBy = null }
            }
        });
        officeRepository.GetEntryCountById(1).Returns(1);

        async Task Act() => await officeService.Delete(1);

        await Assert.ThrowsAsync<BusinessValidationException>(Act, BackendTexts.EntryOfficeDeleteFailedHasEntries);
        await officeRepository.Received(1).GetById(1);
        officeRepository.DidNotReceiveWithAnyArgs().Delete(Arg.Any<DomainModels.Office>());
    }

    [Test]
    public async Task Update_WhenNotFound_ThrowsEntityNotFoundException()
    {
        officeUpdate.Id = 0;
        officeRepository.GetById(0).Returns(Task.FromResult<DomainModels.Office>(null));

        await Assert.ThrowsAsync<EntityNotFoundException>(async () => await officeService.Update(officeUpdate));
        await officeRepository.Received().GetById(0);
    }

    [Test]
    public async Task Update_WithValidOffice_ReturnsOfficeDetail()
    {
        var office = offices.First();
        mapper.Map<DomainModels.Office>(officeUpdate).Returns(office);
        mapper.Map<OfficeDetail>(office).Returns(officeDetail);
        officeRepository.Update(office, office);

        var result = await officeService.Update(officeUpdate);
        Assert.That(result, Is.EqualTo(officeDetail));
    }
}
