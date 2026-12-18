using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Bogus;
using NSubstitute;
using NSubstitute.ReturnsExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class ConceptSystemServiceTests
{
    private ConceptSystemService service;
    private IConceptSystemRepository conceptSystemRepository;
    private ICollectionRepository collectionRepository;
    private IEntryRepository entryRepository;
    private IUnitOfWork unitOfWork;
    private IIdentityService identityService;
    private IMapper mapper;
    private IEnumerable<ConceptSystem> conceptSystems;
    private IEnumerable<ConceptSystemWithEntryCount> conceptSystemsWithEntryCount;
    private IEnumerable<ConceptSystemSummary> conceptSystemSummaries;
    private IEnumerable<ConceptSystemDetail> conceptSystemDetails;
    private ConceptSystem conceptSystem;
    private ConceptSystemDetail conceptSystemDetail;
    private ConceptSystemCreate conceptSystemCreate;
    private ConceptSystemUpdate conceptSystemUpdate;
    private const string CurrentEmail = "Its@me.ch";


    [SetUp]
    public void Setup()
    {
        collectionRepository = Substitute.For<ICollectionRepository>();
        conceptSystemRepository = Substitute.For<IConceptSystemRepository>();
        entryRepository = Substitute.For<IEntryRepository>();
        identityService = Substitute.For<IIdentityService>();
        unitOfWork = Substitute.For<IUnitOfWork>();
        mapper = Substitute.For<IMapper>();

        conceptSystems = Enumerable.Range(1, 8).Select(_ => new Faker<ConceptSystem>().Generate()).ToArray();
        conceptSystemsWithEntryCount = conceptSystems.Select(cs => new ConceptSystemWithEntryCount
        {
            ConceptSystem = cs,
            EntryCount = 1
        });
        conceptSystemSummaries = Enumerable.Range(1, 8).Select(_ => new Faker<ConceptSystemSummary>().Generate());
        conceptSystemDetails = Enumerable.Range(1, 8).Select(_ => new Faker<ConceptSystemDetail>().Generate());

        conceptSystemCreate = new()
        {
            CollectionId = 10,
            Title = "My new CS",
            Positions = new List<ConceptSystemPositionCreate>
            {
                new()
                {
                    Value = "pos 1"
                },
                new()
                {
                    Value = "pos 2"
                }
            }
        };

        conceptSystemUpdate = new()
        {
            Id = 1,
            CollectionId = 10,
            Title = "My updated CS",
            Positions = new List<ConceptSystemPositionUpdate>
            {
                new()
                {
                    Id = 100,
                    Value = "pos 1"
                },
                new()
                {
                    Value = "pos 2"
                }
            }
        };

        conceptSystem = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Title = "My CS",
            CollectionId = 10,
            Collection = new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 10,
                Code = "Col1"
            },
            ConceptSystemPositions = new List<ConceptSystemPosition>
            {
                new()
                {
                    SortIndex = 1,
                    Id = 100,
                    Value = "pos 2"
                },
                new()
                {
                    SortIndex = 0,
                    Id = 101,
                    Value = "pos 1"
                }
            }
        };

        conceptSystemDetail = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Title = "My updated CS",
            Collection = "Col1"
        };

        conceptSystemRepository.GetAll().ReturnsForAnyArgs(conceptSystems);
        conceptSystemRepository.GetAllDetails().ReturnsForAnyArgs(conceptSystemsWithEntryCount);
        conceptSystemRepository.GetByIdForEdit(1).Returns(conceptSystem);

        collectionRepository.GetById(conceptSystem.CollectionId).Returns(conceptSystem.Collection);

        mapper.Map<IEnumerable<ConceptSystemSummary>>(conceptSystems).Returns(conceptSystemSummaries);
        mapper.Map<IEnumerable<ConceptSystemDetail>>(conceptSystemsWithEntryCount).Returns(conceptSystemDetails);
        mapper.Map<ConceptSystemUpdate>(conceptSystem).Returns(conceptSystemUpdate);
        mapper.Map<ConceptSystemDetail>(conceptSystem).Returns(conceptSystemDetail);
        mapper.Map<ConceptSystem>(conceptSystemCreate).Returns(conceptSystem);
        mapper.Map<ConceptSystem>(conceptSystemUpdate).Returns(conceptSystem);

        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);

        service = new ConceptSystemService(conceptSystemRepository, collectionRepository, entryRepository, identityService, unitOfWork, mapper);
    }

    [Test]
    public async Task GetAll_WhenCalled_ShouldCallRepository()
    {
        var result = await service.GetAll();

        await conceptSystemRepository.Received().GetAll();
        Assert.That(result, Is.EqualTo(conceptSystemSummaries));
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldCallRepository()
    {
        var result = await service.GetAllDetails();

        await conceptSystemRepository.Received().GetAllDetails();
        Assert.That(result, Is.EqualTo(conceptSystemDetails));
    }

    [Test]
    public async Task GetDetailCallsRepository()
    {
        var result = await service.GetDetail(1);

        Assert.That(conceptSystem.ConceptSystemPositions.Select(p => p.SortIndex), Is.EquivalentTo(Enumerable.Range(0, conceptSystem.ConceptSystemPositions.Count)));
        Assert.That(result, Is.EqualTo(conceptSystemUpdate));
    }

    [Test]
    public async Task GetDetail_WhenNotFound_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.GetDetail(2));
    }

    [Test]
    public async Task Create_WhenCalled_ShouldReturnConceptSystemDetail()
    {
        var result = await service.Create(conceptSystemCreate);
        await conceptSystemRepository.Received().Create(conceptSystem);
        await unitOfWork.Received().SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(conceptSystemDetail));
            Assert.That(conceptSystem.ConceptSystemPositions.Select(p => p.SortIndex), Is.EquivalentTo(Enumerable.Range(0, conceptSystem.ConceptSystemPositions.Count)));
            Assert.That(conceptSystem.ModifiedBy, Is.EqualTo(CurrentEmail));
            Assert.That(conceptSystem.CreatedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task Create_WhenCollectionNotFound_ShouldThrowEntityNotFoundException()
    {
        collectionRepository.GetById(conceptSystem.CollectionId).ReturnsNull();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Create(conceptSystemCreate));
    }

    [Test]
    public async Task Create_WhenCollectionAlreadyUsed_ThrowsBusinessValidationException()
    {
        conceptSystem.Collection.ConceptSystem = conceptSystem;

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.Create(conceptSystemCreate));
    }

    [Test]
    public async Task Update_WhenCalled_ShouldCallRepository()
    {
        var result = await service.Update(conceptSystemUpdate);
        conceptSystemRepository.Received().Update(conceptSystem, conceptSystem);
        await unitOfWork.Received().SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(conceptSystem.ConceptSystemPositions.Select(p => p.SortIndex), Is.EquivalentTo(Enumerable.Range(0, conceptSystem.ConceptSystemPositions.Count)));
            Assert.That(result, Is.EqualTo(conceptSystemDetail));
            Assert.That(conceptSystem.ModifiedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task Update_WhenConceptSystemNotFound_ShouldThrowEntityNotFoundException()
    {
        conceptSystemRepository.GetByIdForEdit(conceptSystem.Id).ReturnsNull();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Update(conceptSystemUpdate));
    }

    [Test]
    public async Task Update_WhenCollectionNotFound_ShouldThrowEntityNotFoundException()
    {
        collectionRepository.GetById(conceptSystem.CollectionId).ReturnsNull();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Update(conceptSystemUpdate));
    }

    [Test]
    public async Task Update_WhenCollectionAlreadyUsed_ShouldThrowBusinessValidationException()
    {
        conceptSystemUpdate.CollectionId = 11;
        collectionRepository.GetById(11).Returns(new Collection
        {
            Code = null,
            CreatedBy = null,
            ModifiedBy = null,
            ConceptSystem = new() { Title = null, CreatedBy = null, ModifiedBy = null }
        });

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.Update(conceptSystemUpdate));
    }

    [Test]
    public async Task Update_WhenPositionsUsed_ShouldThrowBusinessValidationException()
    {
        conceptSystemUpdate.CollectionId = 11;
        collectionRepository.GetById(11).Returns(new Collection { Code = null, CreatedBy = null, ModifiedBy = null });
        entryRepository.GetIdsByConceptPositionIds(null).ReturnsForAnyArgs(Enumerable.Range(1, 2));

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.Update(conceptSystemUpdate));
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldCallRepository()
    {
        await service.Delete(1);
        conceptSystemRepository.Received().Delete(conceptSystem);
        await unitOfWork.Received().SaveChangesAsync();
    }

    [Test]
    public async Task Delete_WhenConceptSystemNotFound_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Delete(2));
    }

    [Test]
    public async Task Delete_WhenPositionsUsed_ShouldThrowBusinessValidationException()
    {
        entryRepository.GetIdsByConceptPositionIds(null).ReturnsForAnyArgs(Enumerable.Range(1, 2));

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.Delete(1));
    }
}
