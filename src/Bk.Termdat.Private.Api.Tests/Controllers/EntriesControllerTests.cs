using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Bk.Termdat.Private.Api.Controllers;
using Bogus;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Private.Api.Tests.Controllers;

[TestFixture]
internal class EntriesControllerTests
{
    private readonly Faker<GetDetailQuery> getDetailQueryFaker = new();
    private readonly Faker<EntryCreate> entryCreateFaker = new();
    private readonly Faker<EntryUpdate> entryUpdateFaker = new();
    private readonly Faker<EntryDetail> entryDetailFaker = new();
    private readonly Faker<EntryModificationDetail> entryModificationDetailFaker = new();

    private EntriesController entryController;

    private IEntryService entryService;
    private IEntryHeaderUpdateService entryHeaderUpdateService;
    private GetDetailQuery getDetailQuery;
    private EntryCreate entryCreate;
    private EntryUpdate entryUpdate;
    private EntryHeaderUpdate entryHeaderUpdate;
    private EntryCommentUpdate entryCommentUpdate;
    private EntryConceptSystemPositionUpdate entryConceptSystemPositionUpdate;
    private EntrySourceUpdate entrySourceUpdate;
    private EntryDetail entryDetail;
    private EntryModificationDetail entryModificationDetail;

    [SetUp]
    public void SetUp()
    {
        getDetailQuery = getDetailQueryFaker.Generate();
        entryCreate = entryCreateFaker.Generate();
        entryUpdate = entryUpdateFaker.Generate();
        entryHeaderUpdate = new EntryHeaderUpdate
        {
            Ids = new List<int> { 1, 2 },
            CollectionId = 1,
            OfficeId = 2,
            Reliability = Reliability.Tentative,
            Status = Status.Validated
        };
        entryCommentUpdate = new EntryCommentUpdate
        {
            Ids = new List<int> { 34, 46 },
            Comment = "new comment",
        };
        entryConceptSystemPositionUpdate = new EntryConceptSystemPositionUpdate
        {
            Ids = new List<int> { 1, 2 },
            ConceptSystemPositionId = 1,
            Action = MultiEditAction.Set
        };

        entrySourceUpdate = new EntrySourceUpdate
        {
            Ids = new List<int> { 1, 2 },
            UpdateValue = "newSource",
            Action = MultiEditAction.Set,
            TargetFields = ["terminusSource"],
            LanguageIds = [1]
        };
        entryDetail = entryDetailFaker.Generate();
        entryModificationDetail = entryModificationDetailFaker.Generate();

        entryService = Substitute.For<IEntryService>();
        entryHeaderUpdateService = Substitute.For<IEntryHeaderUpdateService>();
        entryController = new EntriesController(
            entryService,
            entryHeaderUpdateService,
            Substitute.For<ILogger<EntriesController>>());
    }

    [Test]
    public async Task GetDetail_ForValidRequest_ShouldCallEntryService()
    {
        entryService.GetDetail(1).Returns(entryDetail);

        var result = await entryController.GetDetail(1, getDetailQuery);

        await entryService.Received().GetDetail(1, getDetailQuery.SourceLanguageIds, getDetailQuery.TargetLanguageIds);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(entryDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetDetail_ForNull_ShouldReturnBadRequest()
    {
        var result = await entryController.GetDetail(1, null!);

        Assert.That(result, Is.Not.Null);

        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task GetModificationDetail_ForValidRequest_ShouldCallEntryService()
    {
        entryService.GetModificationDetail(1).Returns(entryModificationDetail);

        var result = await entryController.GetModificationDetail(1);

        await entryService.Received().GetModificationDetail(1);
        Assert.That(result, Is.Not.Null);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(entryModificationDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task GetModificationDetail_OnEntryLockedException_ReturnsBadRequest()
    {
        entryService.GetModificationDetail(1).Throws(new EntryLockedException("MUST BE CAUGHT"));

        var result = await entryController.GetModificationDetail(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<BadRequestResult>());
        }
    }

    [Test]
    public async Task Create_ForValidRequest_ShouldCallEntryService()
    {
        entryService.Create(entryCreate).Returns(entryModificationDetail);

        var result = await entryController.Create(entryCreate);

        await entryService.Received().Create(entryCreate);
        Assert.That(result, Is.Not.Null);

        var response = result as CreatedAtActionResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(entryModificationDetail));
            Assert.That(response.StatusCode, Is.EqualTo(201));
        }
    }

    [Test]
    public async Task Create_ForNull_ShouldReturnBadRequest()
    {
        entryService.Create(entryCreate).Returns(entryModificationDetail);

        var result = await entryController.Create(null!);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Create_WithForbiddenSubLevelItem_ShouldReturnBadRequest()
    {
        entryService.Create(entryCreate).Throws<ForbiddenException>();

        var result = await entryController.Create(entryCreate);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_ForValidRequest_ShouldCallEntryService()
    {
        entryService.Update(entryUpdate).Returns(entryModificationDetail);

        var result = await entryController.Update(entryUpdate.Id, entryUpdate);

        await entryService.Received().Update(entryUpdate);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(entryModificationDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task Update_ForNull_ShouldReturnBadRequest()
    {
        var result = await entryController.Update(1, null!);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_ForRequestWithWrongId_ShouldReturnBadRequest()
    {
        var result = await entryController.Update(entryUpdate.Id + 1, entryUpdate);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task Update_WithForbiddenSubLevelItem_ShouldReturnBadRequest()
    {
        entryService.Update(entryUpdate).Throws<ForbiddenException>();

        var result = await entryController.Update(entryUpdate.Id, entryUpdate);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task UpdateMultipleGlossaries_ForValidRequest_ShouldCallEntryHeaderUpdateService()
    {
        var dto = new EntryChipFieldUpdate
        {
            Codes = null!,
            Ids = new List<int> { 1 }
        };
        var result = await entryController.UpdateMultipleGlossaries(dto);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        await entryHeaderUpdateService.Received(1)
            .UpdateGlossaries(Arg.Is<EntryChipFieldUpdate>(arg => arg.Equals(dto)));
    }

    [Test]
    public async Task UpdateMultipleGlossaries_ForRequestWithoutIds_ShouldReturnBadRequest()
    {
        var dto = new EntryChipFieldUpdate
        {
            Codes = null!,
            Ids = new List<int>()
        };
        var result = await entryController.UpdateMultipleGlossaries(dto);

        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
        await entryHeaderUpdateService.DidNotReceive().UpdateGlossaries(Arg.Any<EntryChipFieldUpdate>());
    }

    [Test]
    public async Task UpdateMultipleRelatedCollections_ForValidRequest_ShouldCallEntryHeaderUpdateService()
    {
        var dto = new EntryChipFieldUpdate
        {
            Codes = null!,
            Ids = new List<int> { 1 }
        };
        var result = await entryController.UpdateMultipleRelatedCollections(dto);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        await entryHeaderUpdateService.Received(1)
            .UpdateRelatedCollections(Arg.Is<EntryChipFieldUpdate>(arg => arg.Equals(dto)));
    }

    [Test]
    public async Task UpdateMultipleRelatedCollections_ForRequestWithoutIds_ShouldReturnBadRequest()
    {
        var dto = new EntryChipFieldUpdate
        {
            Codes = null!,
            Ids = new List<int>()
        };
        var result = await entryController.UpdateMultipleRelatedCollections(dto);

        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
        await entryHeaderUpdateService.DidNotReceive().UpdateRelatedCollections(Arg.Any<EntryChipFieldUpdate>());
    }

    [Test]
    public async Task UpdateMultipleAdminInfos_ForValidRequest_ShouldCallEntryHeaderUpdateService()
    {
        var dto = new EntryChipFieldInputUpdate
        {
            Codes = null!,
            Ids = new List<int> { 1 }
        };
        var result = await entryController.UpdateMultipleAdminInfos(dto);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        await entryHeaderUpdateService.Received(1)
            .UpdateAdminInfos(Arg.Is<EntryChipFieldInputUpdate>(arg => arg.Equals(dto)));
    }

    [Test]
    public async Task UpdateMultipleAdminInfos_ForRequestWithoutIds_ShouldReturnBadRequest()
    {
        var dto = new EntryChipFieldInputUpdate
        {
            Codes = null!,
            Ids = new List<int>()
        };
        var result = await entryController.UpdateMultipleAdminInfos(dto);

        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
        await entryHeaderUpdateService.DidNotReceive().UpdateAdminInfos(Arg.Any<EntryChipFieldInputUpdate>());
    }

    private static readonly TestCaseData[] softFlagCases =
    [
        new TestCaseData(null, true).SetArgDisplayNames("Default", "SoftDelete"),
        new TestCaseData(true, true).SetArgDisplayNames("Soft", "SoftDelete"),
        new TestCaseData(false, false).SetArgDisplayNames("Hard", "HardDelete"),
    ];

    [TestCaseSource(nameof(softFlagCases))]
    public async Task Delete_ForValidRequest_CallsEntryServiceWithSoftFlag(bool? soft, bool expectedSoft)
    {
        var result = soft is null
            ? await entryController.Delete(1)
            : await entryController.Delete(1, soft.Value);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await entryService.Received(1).DeleteMultiple(Arg.Is<int[]>(arr => arr.SequenceEqual(new[] { 1 })), Arg.Is(expectedSoft));
    }

    [TestCaseSource(nameof(softFlagCases))]
    public async Task DeleteMultiple_ForValidRequest_CallsEntryServiceWithSoftFlag(bool? soft, bool expectedSoft)
    {
        var entryIds = new[] { 1, 2 };

        var result = soft is null
            ? await entryController.DeleteMultiple(entryIds)
            : await entryController.DeleteMultiple(entryIds, soft.Value);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await entryService.Received(1).DeleteMultiple(Arg.Is(entryIds), Arg.Is(expectedSoft));
    }

    [Test]
    public async Task Restore_ForValidRequest_ShouldCallEntryServiceAndReturn()
    {
        var result = await entryController.Restore(1);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await entryService.Received(1).RestoreMultiple(Arg.Is<int[]>(a => a.Length == 1));
    }

    [Test]
    public async Task RestoreMultiple_ForValidRequest_ShouldCallEntryServiceAndReturn()
    {
        var ids = new[] { 1, 2 };
        var result = await entryController.RestoreMultiple(ids);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await entryService.Received(1).RestoreMultiple(Arg.Is(ids));
    }

    [Test]
    public async Task GetReferenceDetail_ForValidRequest_ShouldReturnReferenceDetail()
    {
        var referenceDetail = new EntryReferenceDetail();

        entryService.GetReferenceDetail(1).Returns(referenceDetail);

        var result = await entryController.GetReferenceDetail(1);

        await entryService.Received(1).GetReferenceDetail(1);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(referenceDetail));
            Assert.That(response.StatusCode, Is.EqualTo(200));
        }
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_ForValidRequest_ShouldCallEntryService()
    {
        var result = await entryController.UpdateMandatoryHeaderFields(entryHeaderUpdate);

        await entryHeaderUpdateService.Received().UpdateMandatoryHeaderFields(entryHeaderUpdate);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(200));
    }

    private static readonly TestCaseData[] invalidEntryHeaderUpdates =
    [
        new TestCaseData((EntryHeaderUpdate?)null).SetArgDisplayNames("Null"),
        new TestCaseData(new EntryHeaderUpdate { Ids = null! }).SetArgDisplayNames("NullIdList"),
        new TestCaseData(new EntryHeaderUpdate { Ids = new List<int>() }).SetArgDisplayNames("EmptyIdList"),
    ];

    [TestCaseSource(nameof(invalidEntryHeaderUpdates))]
    public async Task UpdateMandatoryHeaderFields_ForInvalidRequest_ShouldReturnBadRequest(EntryHeaderUpdate? request)
    {
        var result = await entryController.UpdateMandatoryHeaderFields(request!);

        Assert.That(result, Is.Not.Null);
        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task UpdateMultipleComment_ForValidRequest_ShouldCallEntryService()
    {
        var result = await entryController.UpdateMultipleComment(entryCommentUpdate);

        await entryHeaderUpdateService.Received().UpdateComment(entryCommentUpdate);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task UpdateMultipleConceptSystemPosition_ForValidRequest_ShouldCallEntryService()
    {
        var result = await entryController.UpdateMultipleConceptSystemPosition(entryConceptSystemPositionUpdate);

        await entryHeaderUpdateService.Received().UpdateConceptSystemPosition(entryConceptSystemPositionUpdate);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task UpdateMultipleConceptSystemPosition_WhenServiceValidationFails_ShouldReturnBadRequest()
    {
        entryHeaderUpdateService.UpdateConceptSystemPosition(entryConceptSystemPositionUpdate).Throws(new BusinessValidationException("key", "MUST BE CAUGHT"));

        var result = await entryController.UpdateMultipleConceptSystemPosition(entryConceptSystemPositionUpdate);

        var response = result as BadRequestObjectResult;

        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(400));
            Assert.That(response.Value, Is.EqualTo("MUST BE CAUGHT"));
        }
    }

    [Test]
    public async Task UpdateMultipleConceptSystemPosition_ForInvalidRequest_ShouldReturnBadRequest()
    {
        var invalidDto = new EntryConceptSystemPositionUpdate
        {
            Ids = new List<int> { },
            ConceptSystemPositionId = 1,
            Action = MultiEditAction.Set
        };

        var result = await entryController.UpdateMultipleConceptSystemPosition(invalidDto);

        var response = result as BadRequestResult;

        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task UpdateSource_ForValidRequest_ShouldCallEntryService()
    {
        var result = await entryController.UpdateSource(entrySourceUpdate);

        await entryHeaderUpdateService.Received().UpdateSource(entrySourceUpdate);
        Assert.That(result, Is.Not.Null);
        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task UpdateSource_WhenServiceValidationFails_ShouldReturnBadRequest()
    {
        entryHeaderUpdateService.UpdateSource(entrySourceUpdate).Throws(new BusinessValidationException("key", "MUST BE CAUGHT"));

        var result = await entryController.UpdateSource(entrySourceUpdate);

        var response = result as BadRequestObjectResult;

        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(400));
            Assert.That(response.Value, Is.EqualTo("MUST BE CAUGHT"));
        }
    }

    [Test]
    public async Task UpdateSource_ForInvalidRequest_ShouldReturnBadRequest()
    {
        var invalidDto = new EntrySourceUpdate
        {
            Ids = new List<int> { },
            UpdateValue = "newSource",
            Action = MultiEditAction.Set,
            TargetFields = ["terminusSource"],
            LanguageIds = [1]
        };

        var result = await entryController.UpdateSource(invalidDto);

        var response = result as BadRequestResult;

        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task MultipleSearchAndReplace_ForValidRequest_ShouldCallEntryHeaderUpdateService()
    {
        var dto = CreateValidSearchAndReplaceRequest();
        var result = await entryController.MultipleSearchAndReplace(dto);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        await entryService.Received(1)
            .MultipleSearchAndReplace(Arg.Is(dto));
    }

    private static readonly TestCaseData[] invalidSearchAndReplaceRequests =
    [
        SearchAndReplaceCase("WithoutIds", dto => dto.Ids = new List<int>()),
        SearchAndReplaceCase("WithoutSearchField", dto => dto.SearchField = null!),
        SearchAndReplaceCase("WithoutSearchValue", dto => dto.SearchValue = null!),
        SearchAndReplaceCase("WithoutLanguage", dto => dto.LanguageIds = new List<int>()),
    ];

    private static EntrySearchAndReplaceUpdate CreateValidSearchAndReplaceRequest()
    {
        return new EntrySearchAndReplaceUpdate
        {
            Ids = new List<int> { 1, 2 },
            LanguageIds = new List<int> { 1, 2 },
            SearchValue = "value1",
            ReplaceValue = "value2",
            SearchField = "note"
        };
    }

    private static TestCaseData SearchAndReplaceCase(string name, Action<EntrySearchAndReplaceUpdate> mutate)
    {
        var dto = CreateValidSearchAndReplaceRequest();
        mutate(dto);
        return new TestCaseData(dto).SetArgDisplayNames(name);
    }

    [TestCaseSource(nameof(invalidSearchAndReplaceRequests))]
    public async Task MultipleSearchAndReplace_ForInvalidRequest_ShouldReturnBadRequest(EntrySearchAndReplaceUpdate dto)
    {
        var result = await entryController.MultipleSearchAndReplace(dto);

        var response = result as BadRequestResult;
        Assert.That(response, Is.Not.Null);
        Assert.That(response.StatusCode, Is.EqualTo(400));
        await entryService.DidNotReceive().MultipleSearchAndReplace(Arg.Any<EntrySearchAndReplaceUpdate>());
    }

    [Test]
    public async Task Lock_WhenCalled_ShouldCallEntryService()
    {
        entryService.Lock(1).Returns((uint)10);
        var result = await entryController.Lock(1);

        await entryService.Received(1).Lock(1);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);

        var lockResult = response.Value as LockResult;
        Assert.That(lockResult, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(200));
            Assert.That(lockResult.IsLocked, Is.EqualTo(true));
            Assert.That(lockResult.ConcurrencyToken, Is.EqualTo(10));
        }
    }

    [Test]
    public async Task Unlock_WhenCalled_ShouldCallEntryService()
    {
        entryService.Unlock(1).Returns((uint)10);
        var result = await entryController.Unlock(1);

        await entryService.Received(1).Unlock(1);

        var response = result as OkObjectResult;
        Assert.That(response, Is.Not.Null);

        var lockResult = response.Value as LockResult;
        Assert.That(lockResult, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(200));
            Assert.That(lockResult.IsLocked, Is.EqualTo(false));
            Assert.That(lockResult.ConcurrencyToken, Is.EqualTo(10));
        }
    }
}
