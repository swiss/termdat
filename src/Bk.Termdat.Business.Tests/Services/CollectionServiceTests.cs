using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Bk.Termdat.Business.Clients;
using Bk.Termdat.Business.Domain;
using Bk.Termdat.Business.Domain.Projections;
using Bk.Termdat.Business.Mapping;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.Common.Resources;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class CollectionServiceTests
{
    private CollectionService collectionService;
    private ICollectionRepository collectionRepository;
    private IMapper mapper;
    private readonly IEntryRepository entryRepository = Substitute.For<IEntryRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ISearchQueueClient searchQueueClient = Substitute.For<ISearchQueueClient>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private ICollectionValidationService collectionValidationService;
    private ILanguageDescriptionMapper languageDescriptionMapper;
    private IList<DomainModels.Collection> collections;
    private DomainModels.Collection collection;
    private CollectionDetail collectionDetail;
    private CollectionCreate collectionCreate;
    private CollectionUpdate collectionUpdate;
    private const string CurrentEmail = "Its@me.ch";

    [SetUp]
    public void SetUp()
    {
        mapper = Substitute.For<IMapper>();
        collectionRepository = Substitute.For<ICollectionRepository>();
        collectionValidationService = Substitute.For<ICollectionValidationService>();
        languageDescriptionMapper = Substitute.For<ILanguageDescriptionMapper>();
        collections = new List<DomainModels.Collection>
        {
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Active = true,
                ActiveApi = false,
                ClassificationId = null,
                Code = "123",
                Description = "Description",
                Documentation = "Doku"
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                Active = false,
                ActiveApi = false,
                ClassificationId = null,
                Code = "abc",
                Description = "Description 2",
                Documentation = "Docu"
            }
        };

        collectionCreate = new()
        {
            Active = true,
            ActiveApi = false,
            ClassificationId = null,
            Code = "123",
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            Description = "description",
            Documentation = "doku"
        };

        collectionUpdate = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Active = true,
            ActiveApi = false,
            ClassificationId = null,
            Code = "123",
            DescriptionDe = "de",
            DescriptionEn = "en",
            DescriptionFr = "fr",
            DescriptionIt = "it",
            DescriptionRm = "rm",
            Description = "description",
            Documentation = "doku"
        };

        collection = new()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Active = collectionCreate.Active,
            ActiveApi = collectionCreate.ActiveApi,
            ClassificationId = collectionCreate.ClassificationId,
            Code = collectionCreate.Code,
            Description = collectionCreate.Description,
            Documentation = collectionCreate.Documentation,
            Entries = new List<DomainModels.Entry>
            {
                new() { CreatedBy = null, ModifiedBy = null, Id = 10 },
                new() { CreatedBy = null, ModifiedBy = null, Id = 11 }
            }
        };

        collectionRepository.GetById(Arg.Is(1)).Returns(collection);
        collectionRepository.GetByIdForDelete(Arg.Is(1)).Returns(new CollectionWithEntryCount
        {
            Collection = collection,
            EntryCount = collection.Entries.Count
        });

        collectionDetail = new()
        {
            Id = collection.Id,
            Active = collection.Active,
            ActiveApi = collection.ActiveApi,
            Classification = null,
            Code = collection.Code,
            ConceptSystem = null,
            EntryCount = 0,
            IsObsolete = false,
            Name = null
        };

        mapper.Map<DomainModels.Collection>(collectionCreate).Returns(collection);
        collectionValidationService.ValidateClassification(collectionCreate).Returns(null as DomainModels.Classification);
        languageDescriptionMapper.Map<DomainModels.CollectionTranslation>(collectionCreate).Returns(Array.Empty<DomainModels.CollectionTranslation>());
        collectionRepository.GetById(1).Returns(collection);
        mapper.Map<CollectionDetail>(collection).Returns(collectionDetail);
        mapper.Map<CollectionUpdate>(collection).Returns(collectionUpdate);

        identityService.GetCurrentEmail().ReturnsForAnyArgs(CurrentEmail);
        unitOfWork
            .When(uow => uow.ExecuteInTransactionAsync(Arg.Any<Func<Task>>()))
            .Do(async x => await x.Arg<Func<Task>>()());

        collectionService = new CollectionService(
            mapper,
            collectionValidationService,
            collectionRepository,
            languageDescriptionMapper,
            entryRepository,
            unitOfWork,
            searchQueueClient,
            identityService,
            authorizationService,
            Substitute.For<ILogger<CollectionService>>()
        );
    }

    [TearDown]
    public void TearDown()
    {
        mapper.ClearSubstitute();
        collectionValidationService.ClearSubstitute();
        collectionRepository.ClearSubstitute();
        languageDescriptionMapper.ClearSubstitute();
        identityService.ClearSubstitute();
        unitOfWork.ClearSubstitute();
        entryRepository.ClearSubstitute();
        authorizationService.ClearSubstitute();
        searchQueueClient.ClearSubstitute();
    }

    [Test]
    public async Task GetAllDetails_WhenCalled_ShouldReturnCollectionDetails()
    {
        var collectionsWithEntryCount = collections.Select(c => new CollectionWithEntryCount
        {
            Collection = c,
            EntryCount = c.Id == 1 ? 12 : 0
        });
        collectionRepository.GetAllDetails().Returns(collectionsWithEntryCount);
        var collectionDetails = new List<CollectionDetail> {
            new()
            {
                Active = collections.First().Active,
                ActiveApi = collections.First().ActiveApi,
                Code = collections.First().Code,
                EntryCount = 12
            },
             new()
             {
                Active = collections.Last().Active,
                ActiveApi = collections.Last().ActiveApi,
                Code = collections.Last().Code,
                EntryCount = 0
            }
        };
        mapper.Map<IEnumerable<CollectionDetail>>(collectionsWithEntryCount).Returns(collectionDetails);

        var result = (await collectionService.GetAllDetails()).ToList();
        Assert.That(result, Is.EqualTo(collectionDetails));
    }

    [Test]
    public async Task Create_WithValidCollection_ShouldReturnCollectionDetail()
    {
        var result = await collectionService.Create(collectionCreate);
        await collectionValidationService.Received().ValidateClassification(collectionCreate);
        await languageDescriptionMapper.Received().Map<DomainModels.CollectionTranslation>(collectionCreate);
        await collectionRepository.Received().Create(collection);
        await unitOfWork.Received().SaveChangesAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(collectionDetail));
            Assert.That(collection.ModifiedBy, Is.EqualTo(CurrentEmail));
            Assert.That(collection.CreatedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task Update_NonExistingCollection_ShouldThrowEntityNotFoundException()
    {
        collectionRepository.GetById(collectionUpdate.Id).Returns(Task.FromResult<DomainModels.Collection>(null));
        await unitOfWork.DidNotReceive().SaveChangesAsync();
        Assert.ThrowsAsync<EntityNotFoundException>(async () => await collectionService.Update(collectionUpdate));
    }

    [Test]
    public async Task Update_ValidCollection_ShouldReturnCollectionDetail()
    {
        var entryIds = new[] { 1, 2 };
        entryRepository.GetIdsByCollectionId(collection.Id).Returns(entryIds);
        mapper.Map<DomainModels.Collection>(collectionUpdate).Returns(collection);
        mapper.Map<CollectionDetail>(collection).Returns(collectionDetail);

        var result = await collectionService.Update(collectionUpdate);

        await collectionValidationService.Received().ValidateClassification(collectionUpdate);
        await languageDescriptionMapper.Received().Map<DomainModels.CollectionTranslation>(collectionUpdate);
        collectionRepository.Received().Update(collection, collection);
        await unitOfWork.Received().SaveChangesAsync();
        await searchQueueClient.Received(1).QueueIndexUpdateByIds(Arg.Is(entryIds));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(collectionDetail));
            Assert.That(collection.ModifiedBy, Is.EqualTo(CurrentEmail));
        }
    }

    [Test]
    public async Task GetDetail_NonExistingCollection_ShouldThrowEntityNotFoundException()
    {
        collectionRepository.GetById(0).Returns(Task.FromResult<DomainModels.Collection>(null));
        Assert.ThrowsAsync<EntityNotFoundException>(async () => await collectionService.GetDetail(0));

        await collectionRepository.Received().GetById(0);
    }

    [Test]
    public async Task GetDetail_ValidCollection_ShouldReturnCollectionUpdate()
    {
        var result = await collectionService.GetDetail(1);

        Assert.That(result, Is.EqualTo(collectionUpdate));

        await collectionRepository.Received().GetById(1);
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsAllCollections()
    {
        collectionRepository.GetAll().Returns(collections);
        var mappedCollections = new List<CollectionSummary>();
        mapper.Map<IEnumerable<CollectionSummary>>(collections).Returns(mappedCollections);

        var result = await collectionService.GetAll();

        Assert.That(result, Is.SameAs(mappedCollections));
    }

    [Test]
    public async Task GetAllActive_WhenCalled_ShouldCallRepository()
    {
        collectionRepository.GetAllActive().Returns(collections);
        var mappedCollections = new List<CollectionSummary>();
        mapper.Map<IEnumerable<CollectionSummary>>(collections).Returns(mappedCollections);

        var result = await collectionService.GetAllActive();

        Assert.That(result, Is.SameAs(mappedCollections));
    }

    [Test]
    public async Task GetAllForCurrentUser_WhenCalled_ShouldCallRepository()
    {
        collectionRepository.GetAccessibleActiveAndInactive(Arg.Any<IEnumerable<int>>()).Returns(collections);
        var mappedCollections = new List<CollectionSummary>();
        mapper.Map<IEnumerable<CollectionSummary>>(collections).Returns(mappedCollections);

        var result = await collectionService.GetAllForCurrentUser();

        Assert.That(result, Is.SameAs(mappedCollections));
    }

    [Test]
    public async Task GetById_NonExistingCollection_ReturnsNullWhenEntryIsNotFound()
    {
        var result = await collectionService.GetById(2);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetById_ExistingCollection_ReturnsCorrectCollectionDetail()
    {
        var expectedDetail = new CollectionDetail { Code = null, Id = 1 };
        mapper.Map<CollectionDetail>(collection).Returns(expectedDetail);

        var result = await collectionService.GetById(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.InstanceOf<CollectionDetail>());
            Assert.That(result, Is.EqualTo(expectedDetail));
        }
    }

    [Test]
    public void Delete_NonExistingCollection_ThrowsException()
    {
        var exceptionSoftDelete = Assert.ThrowsAsync<EntityNotFoundException>(() => collectionService.Delete(2));
        Assert.That(exceptionSoftDelete, Is.Not.Null);
        Assert.That(exceptionSoftDelete.Message, Is.EqualTo(string.Format(CultureInfo.InvariantCulture, BackendTexts.CollectionNotFound, 2)));
        var exceptionDelete = Assert.ThrowsAsync<EntityNotFoundException>(() => collectionService.Delete(2));
        Assert.That(exceptionDelete, Is.Not.Null);
        Assert.That(exceptionDelete.Message, Is.EqualTo(string.Format(CultureInfo.InvariantCulture, BackendTexts.CollectionNotFound, 2)));
    }

    [Test]
    public void Restore_NonExistingCollection_ThrowsException()
    {
        var exception = Assert.ThrowsAsync<EntityNotFoundException>(() => collectionService.Restore(2));
        Assert.That(exception, Is.Not.Null);
        Assert.That(exception.Message, Is.EqualTo(string.Format(CultureInfo.InvariantCulture, BackendTexts.CollectionNotFound, 2)));
    }

    [Test]
    public async Task Delete_ExistingCollection_CanSoftDeleteCollection()
    {
        var entryIdsForCollection = Enumerable.Range(3, 10).ToArray();
        entryRepository.GetIdsByCollectionId(1).Returns(entryIdsForCollection);

        await collectionService.Delete(1, soft: true);

        identityService.Received(1).GetCurrentEmail();
        await collectionRepository.Received(1).UpdateDeletedFlag(Arg.Is(collection), Arg.Is(true), Arg.Is(CurrentEmail));
        await unitOfWork.Received(1).SaveChangesAsync();
        await searchQueueClient.Received(1).QueueIndexUpdateByIds(Arg.Is(entryIdsForCollection));
    }

    [Test]
    public async Task Delete_SoftDeletedCollectionWithoutEntries_DeletesCollection()
    {
        collection.Deleted = true;
        collectionRepository.GetByIdForDelete(Arg.Is(1)).Returns(new CollectionWithEntryCount
        {
            Collection = collection,
            EntryCount = 0
        });

        await collectionService.Delete(1, soft: false);

        await collectionRepository.DidNotReceiveWithAnyArgs().UpdateDeletedFlag(Arg.Any<DomainModels.Collection>(), Arg.Any<bool>(), Arg.Any<string>());
        collectionRepository.Received(1).Delete(Arg.Is(collection));
        await unitOfWork.Received(1).SaveChangesAsync();
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdateByIds(Arg.Any<IEnumerable<int>>());
    }

    [Test]
    public async Task Delete_SoftDeletedCollectionWithEntries_ThrowsException()
    {
        collection.Deleted = true;
        collectionRepository.GetByIdForDelete(Arg.Is(1)).Returns(new CollectionWithEntryCount
        {
            Collection = collection,
            EntryCount = 1
        });

        var exception = Assert.ThrowsAsync<BusinessValidationException>(() => collectionService.Delete(1, soft: false));
        Assert.That(exception, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception.ModelKey, Is.EqualTo(nameof(DomainModels.Collection)));
            Assert.That(exception.Message, Is.EqualTo(BackendTexts.CollectionDeleteFailedHasEntries));
        }
    }

    [Test]
    public async Task Delete_NotSoftDeletedCollection_ThrowsException()
    {
        collectionRepository.GetByIdForDelete(Arg.Is(1)).Returns(new CollectionWithEntryCount
        {
            Collection = collection,
            EntryCount = 0
        });

        var exception = Assert.ThrowsAsync<BusinessValidationException>(() => collectionService.Delete(1, soft: false));
        Assert.That(exception, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception.ModelKey, Is.EqualTo(nameof(DomainModels.Collection)));
            Assert.That(exception.Message, Is.EqualTo(BackendTexts.CollectionDeleteFailedNotSoftDeleted));
        }
    }

    [Test]
    public void Delete_WhenQueueIndexUpdateFails_DoesNotThrow()
    {
        searchQueueClient.QueueIndexUpdateByIds(Arg.Any<IEnumerable<int>>()).ThrowsForAnyArgs(new ArgumentException("SHOULD NOT THROW"));

        Assert.DoesNotThrowAsync(() => collectionService.Delete(1));
    }

    [Test]
    public async Task Restore_SoftDeletedCollection_UndoesSoftDelete()
    {
        var entryIdsForCollection = Enumerable.Range(3, 10).ToArray();
        entryRepository.GetIdsByCollectionId(1).Returns(entryIdsForCollection);

        await collectionService.Restore(1);

        identityService.Received(1).GetCurrentEmail();
        await collectionRepository.Received(1).UpdateDeletedFlag(Arg.Is(collection), Arg.Is(false), Arg.Is(CurrentEmail));
        await unitOfWork.Received(1).SaveChangesAsync();
        await searchQueueClient.Received(1).QueueIndexUpdateByIds(Arg.Is(entryIdsForCollection));
    }

    [Test]
    public void Restore_WhenQueueIndexUpdateFails_DoesNotThrow()
    {
        searchQueueClient.QueueIndexUpdateByIds(Arg.Any<IEnumerable<int>>()).ThrowsForAnyArgs(new ArgumentException("SHOULD NOT THROW"));

        Assert.DoesNotThrowAsync(() => collectionService.Restore(1));
    }

    [Test]
    public async Task GetAllForModification_ForWriter_ReturnsOnlyAuthorized()
    {
        var authorizedIds = new[] { 1, 2 };
        authorizationService.IsWriter().Returns(true);
        authorizationService.GetAuthorizedCollectionIds().Returns(authorizedIds);
        collectionRepository.GetAuthorizedByIds(Arg.Any<IEnumerable<int>>()).Returns(collections);

        var mappedCollections = new List<CollectionSummary>();
        mapper.Map<IEnumerable<CollectionSummary>>(collections).Returns(mappedCollections);

        var result = await collectionService.GetAllForModification();
        Assert.That(result, Is.SameAs(mappedCollections));

        authorizationService.Received(1).GetAuthorizedCollectionIds();
        await collectionRepository.Received(1).GetAuthorizedByIds(authorizedIds);
    }

    [Test]
    public async Task GetAllForModification_ForNonWriter_ReturnsAllActiveCollections()
    {
        authorizationService.IsWriter().Returns(false);
        collectionRepository.GetAllActive().Returns(collections);

        var mappedCollections = new List<CollectionSummary>();
        mapper.Map<IEnumerable<CollectionSummary>>(collections).Returns(mappedCollections);

        var result = await collectionService.GetAllForModification();
        Assert.That(result, Is.SameAs(mappedCollections));

        authorizationService.Received(0).GetAuthorizedCollectionIds();
        await collectionRepository.Received(0).GetAuthorizedByIds(Arg.Any<IEnumerable<int>>());
    }
}
