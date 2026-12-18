using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.Business.Services.Interfaces;
using Bk.Termdat.CrossCutting.Exceptions;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ReturnsExtensions;
using NUnit.Framework;
using DomainModel = Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
[SetUICulture("de")]
internal class EntryValidationServiceTests
{
    private EntryValidationService service;

    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private readonly ICollectionRepository collectionRepository = Substitute.For<ICollectionRepository>();
    private readonly IOfficeRepository officeRepository = Substitute.For<IOfficeRepository>();
    private readonly ILenochClassificationRepository lenochClassificationRepository = Substitute.For<ILenochClassificationRepository>();
    private readonly IConceptSystemPositionRepository conceptSystemPositionRepository = Substitute.For<IConceptSystemPositionRepository>();
    private readonly ILanguageRepository languageRepository = Substitute.For<ILanguageRepository>();
    private readonly IEntryNotePatternService entryNotePatternService = Substitute.For<IEntryNotePatternService>();
    private readonly IGlossaryRepository glossaryRepository = Substitute.For<IGlossaryRepository>();
    private readonly IEntryRepository entryRepository = Substitute.For<IEntryRepository>();
    private readonly ISubjectRepository subjectRepository = Substitute.For<ISubjectRepository>();
    private readonly IDomainRepository domainRepository = Substitute.For<IDomainRepository>();
    private readonly IAdminInfoRepository adminInfoRepository = Substitute.For<IAdminInfoRepository>();

    private DomainModel.Entry entry;
    private DomainModel.Collection collection;
    private DomainModel.Office office;
    private DomainModel.ConceptSystemPosition conceptSystemPosition;
    private EntryCreate entryModification;
    private IList<DomainModel.Language> languages;
    private DomainModel.Picture picture;
    private List<DomainModel.Domain> domains;
    private List<DomainModel.Subject> subjects;
    private List<DomainModel.AdminInfo> adminInfos;
    private List<AdminInfoSummary> adminInfoSummaries;

    [SetUp]
    public void SetUp()
    {
        authorizationService.ClearSubstitute();
        collectionRepository.ClearSubstitute();
        officeRepository.ClearSubstitute();
        lenochClassificationRepository.ClearSubstitute();
        conceptSystemPositionRepository.ClearSubstitute();
        languageRepository.ClearSubstitute();
        entryNotePatternService.ClearSubstitute();
        glossaryRepository.ClearSubstitute();
        entryRepository.ClearSubstitute();
        subjectRepository.ClearSubstitute();
        domainRepository.ClearSubstitute();
        adminInfoRepository.ClearSubstitute();

        adminInfoSummaries = new List<AdminInfoSummary>
        {
            new() { Id = 33, Code = "Test1" },
            new() { Id = 34, Code = "Test2" },
        };

        entry = new DomainModel.Entry
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            OfficeId = 1,
            CollectionId = 1,
            ConceptSystemPositionId = 1,
            Translations = new List<DomainModel.EntryLanguage>(),
            Collection = new()
            {
                Code = null,
                CreatedBy = null,
                ModifiedBy = null,
                Translations = new List<DomainModel.CollectionTranslation>()
            },
            Office = new() { CreatedBy = null, ModifiedBy = null, Code = null },
            ConceptSystemPosition = new(),
            References = new List<DomainModel.EntryReference>()
            {
                new() { ReferencedEntryId = 2, Type = DomainModel.ReferenceType.Antonym },
                new() { ReferencedEntryId = 3, Type = DomainModel.ReferenceType.None },
            }
        };
        entryModification = new EntryCreate
        {
            OfficeId = 1,
            CollectionId = 1,
            ConceptSystemPositionId = 1,
            LanguageDetails = new List<EntryModificationLanguageDetail> { new() { LanguageId = 1, Sequence = 1 } },
            References = new List<EntryModificationReference>
            {
                new() { EntryId = 2, Type = ReferenceType.Antonym },
                new() { EntryId = 3, Type = ReferenceType.None },
            },
            DomainIds = new List<int> { 1, 2 },
            SubjectIds = new List<int> { 1, 2 },
            AdminInfos = adminInfoSummaries,
        };
        picture = new()
        {
            EntryId = 1,
            Translations = new List<DomainModel.PictureTranslation>()
            {
                new() { EntryId = 1, LanguageId = 1, Description = "Description DE" },
                new() { EntryId = 1, LanguageId = 2, Description = "Description ES" },
            }
        };
        var foundEntries = new List<DomainModel.Entry>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 2 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3 },
        };
        entryRepository.GetByIds(Arg.Any<IEnumerable<int>>()).Returns(foundEntries);

        collection = new() { Code = null, CreatedBy = null, ModifiedBy = null, Id = 1 };
        collectionRepository.GetById(1).Returns(collection);

        office = new() { CreatedBy = null, ModifiedBy = null, Code = null, Id = 1 };
        officeRepository.GetById(1).Returns(office);

        conceptSystemPosition = new() { Id = 1, Value = "1.1 Wichtiges" };
        conceptSystemPositionRepository.GetById(1).Returns(conceptSystemPosition);

        languages = new List<DomainModel.Language>()
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, IsoCode = "DE" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, IsoCode = "ES" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 3, IsoCode = "FR" },
        };
        languageRepository.GetAll().Returns(languages);

        subjects = new List<DomainModel.Subject>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2 },
        };
        subjectRepository.GetByIds(Arg.Any<IList<int>>()).Returns(subjects);
        domains = new List<DomainModel.Domain>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, SubjectId = 1 },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, SubjectId = 2 },
        };
        domainRepository.GetByIds(Arg.Any<IList<int>>()).Returns(domains);

        adminInfos = new List<DomainModel.AdminInfo>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, Code = "Info1" },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, Code = "Info2" },
        };

        adminInfoRepository.GetByCodes(Arg.Any<IList<string>>()).Returns(adminInfos);

        service = new EntryValidationService(
            authorizationService,
            collectionRepository,
            officeRepository,
            conceptSystemPositionRepository,
            lenochClassificationRepository,
            languageRepository,
            adminInfoRepository,
            entryRepository,
            entryNotePatternService,
            glossaryRepository,
            subjectRepository,
            domainRepository
        );
    }

    [TearDown]
    public void TearDown()
    {
        collectionRepository.ClearReceivedCalls();
        officeRepository.ClearReceivedCalls();
        lenochClassificationRepository.ClearReceivedCalls();
        conceptSystemPositionRepository.ClearReceivedCalls();
        entryNotePatternService.ClearSubstitute();
    }

    [TestCase("First broken link without outer brackets [text](http://test.ch&1=e((1)&b=3) Second Link [text](http://test.ch&1=e(4)&b=5)",
        "First broken link without outer brackets [text](http://test.ch&1=e((1)&b=3) Second Link [text](http://test.ch&1=e%284%29&b=5)")]
    [TestCase("First broken link ([text](http://test.ch&1=e((1)&b=3) Second Link [text](http://test.ch&1=e(4)&b=5)",
        "First broken link ([text](http://test.ch&1=e((1)&b=3) Second Link [text](http://test.ch&1=e%284%29&b=5)")]
    [TestCase("Link in migrated format ([Linktext, Datum](www.test.ch/test/))", "Link in migrated format ([Linktext, Datum](www.test.ch/test/))")]
    [TestCase("Link with brackets ([Linktext, Datum][Linktext, Datum](https://eur-lex.europa.eu/legal-content/DE/TXT/PDF/?uri=CELEX:32018H0604(01)&from=SV))",
        "Link with brackets ([Linktext, Datum][Linktext, Datum](https://eur-lex.europa.eu/legal-content/DE/TXT/PDF/?uri=CELEX:32018H0604%2801%29&from=SV))")]
    [TestCase("First link ([text](http://test.ch&1=e(1)&b=3)) Second Link ([text](http://test.ch&1=e(4)&b=5))",
        "First link ([text](http://test.ch&1=e%281%29&b=3)) Second Link ([text](http://test.ch&1=e%284%29&b=5))")]
    [TestCase("no link here", "no link here")]
    [TestCase("link alone is ignored: www.test.ch", "link alone is ignored: www.test.ch")]
    [TestCase("Link without outer round brackets [Linktext, Datum](www.test.ch/test/)", "Link without outer round brackets [Linktext, Datum](www.test.ch/test/)")]
    [TestCase("Just link without text, Datum](www.test.ch/test/)", "Just link without text, Datum](www.test.ch/test/)")]
    [TestCase("[{}]", "[{}]")]
    [TestCase("", null)]
    public void EscapeBracketsInHyperlinksInSources_ShouldEscapeBrackets_WhenInnerBrackets(string input, string expected)
    {
        var detail = new EntryModificationLanguageDetail { AbbreviationSource = input };

        service.EscapeBracketsInHyperlinksInSources(detail);

        Assert.That(detail.AbbreviationSource, Is.EqualTo(expected));
    }

    [TestCase(new[] { 1, 3, 4 })]
    [TestCase(new[] { 0, 1, 2, 3 })]
    [TestCase(new[] { 1, 3, 4 })]
    public void ValidateLanguageDetailsThrowsOnInvalidSequence(int[] sequence)
    {
        var languageList = Enumerable.Range(1, 4);
        entryModification.LanguageDetails = languageList
                .Select(l => sequence.Select(s => new EntryModificationLanguageDetail { LanguageId = l, Sequence = s }))
                .SelectMany(l => l)
                .ToList();

        Assert.That(() => service.ValidateLanguageDetails(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public void ValidateLanguageDetails_ValidSequence_DeterminesEntryNotePatterns()
    {
        var languageList = Enumerable.Range(1, 4);
        var sequence = Enumerable.Range(1, 6);
        entryModification.LanguageDetails = languageList
                .Select(l => sequence.Select(s => new EntryModificationLanguageDetail { LanguageId = l, Sequence = s }))
                .SelectMany(l => l)
                .ToList();

        service.ValidateLanguageDetails(entryModification);
        entryNotePatternService.Received(entryModification.LanguageDetails.Count).DetermineEntryNotePatterns(Arg.Any<string>());
    }

    [Test]
    public async Task ValidateCollectionReturnsCollection()
    {
        var actual = await service.ValidateCollection(entryModification);

        Assert.That(actual, Is.EqualTo(collection));
    }

    [Test]
    public void ValidateCollection_CollectionNotExisting_ThrowsBusinessValidationException()
    {
        collectionRepository.GetById(1).ReturnsNull();
        Assert.That(() => service.ValidateCollection(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateOfficeReturnsOffice()
    {
        var actual = await service.ValidateOffice(entryModification);

        Assert.That(actual, Is.EqualTo(office));
    }

    [Test]
    public void ValidateOffice_OfficeNotExisting_ThrowsBusinessValidationException()
    {
        officeRepository.GetById(1).ReturnsNull();
        Assert.That(() => service.ValidateOffice(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateConceptSystemReturnsConceptSystem()
    {
        var actual = await service.ValidateConceptSystemPosition(entryModification);
        Assert.That(actual, Is.EqualTo(conceptSystemPosition));
    }

    [Test]
    public void ValidateConceptSystemPosition_ConceptSystemPositionNotExisting_ThrowsBusinessValidationException()
    {
        conceptSystemPositionRepository.GetById(1).ReturnsNull();
        Assert.That(() => service.ValidateConceptSystemPosition(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public void ValidateConceptSystemPosition_ConceptSystemPositionNotMatching_ThrowsBusinessValidationException()
    {
        entryModification.ConceptSystemPositionId = 3;
        conceptSystemPositionRepository.GetById(1).Returns(new DomainModel.ConceptSystemPosition { Id = 2, Value = "1.2 Unwichtiges" });
        Assert.That(() => service.ValidateConceptSystemPosition(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public void ValidateRelatedCollections_InvalidRelatedCollections_ThrowsBusinessValidationException()
    {
        var collectionIds = Enumerable.Range(1, 3).ToList();
        entryModification.RelatedCollectionIds = collectionIds;
        var relatedCollections = collectionIds.Select(id => new DomainModel.Collection
        {
            Code = null,
            CreatedBy = null,
            ModifiedBy = null,
            Id = id + 5
        }).ToList();
        entry.RelatedCollections = relatedCollections;

        collectionRepository.GetByIds(collectionIds).Returns(relatedCollections);

        Assert.That(() => service.ValidateRelatedCollections(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateRelatedCollections_ValidRelatedCollections_LoadsRelatedCollections()
    {
        var collectionIds = Enumerable.Range(1, 3).ToList();
        entryModification.RelatedCollectionIds = collectionIds;
        var relatedCollections = collectionIds.Select(id => new DomainModel.Collection
        {
            Code = null,
            CreatedBy = null,
            ModifiedBy = null,
            Id = id
        }).ToList();
        entry.RelatedCollections = relatedCollections;

        collectionRepository.GetByIds(collectionIds).Returns(relatedCollections);

        var actual = await service.ValidateRelatedCollections(entryModification);

        Assert.That(actual, Is.EqualTo(relatedCollections));
        await collectionRepository.Received()
            .GetByIds(Arg.Is<IEnumerable<int>>(arg => arg.SequenceEqual(collectionIds)));
    }

    [Test]
    public async Task ValidateRelatedCollectionsReturnsEmpty()
    {
        entryModification.RelatedCollectionIds = null;

        var result = await service.ValidateRelatedCollections(entryModification);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [Test]
    public void ValidateLenochClassification_InvalidLenochClassifications_ThrowsBusinessValidationException()
    {
        var lenochClassificationIds = Enumerable.Range(3, 5).ToList();
        entryModification.LenochClassificationIds = lenochClassificationIds;
        var lenochClassifications = lenochClassificationIds.Select(id => new DomainModel.LenochClassification
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id + 10
        }).ToList();
        entry.LenochClassifications = lenochClassifications;
        lenochClassificationRepository.GetByIds(lenochClassificationIds).Returns(lenochClassifications);

        Assert.That(() => service.ValidateLenochClassification(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateLenochClassification_ValidLenochClassifications_LoadsLenochClassifications()
    {
        var lenochClassificationIds = Enumerable.Range(3, 5).ToList();
        entryModification.LenochClassificationIds = lenochClassificationIds;
        var lenochClassifications = lenochClassificationIds.Select(id => new DomainModel.LenochClassification
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id
        }).ToList();
        entry.LenochClassifications = lenochClassifications;

        lenochClassificationRepository.GetByIds(lenochClassificationIds).Returns(lenochClassifications);

        var actual = await service.ValidateLenochClassification(entryModification);

        Assert.That(actual, Is.EqualTo(lenochClassifications));
        await lenochClassificationRepository.Received()
            .GetByIds(Arg.Is<IEnumerable<int>>(arg => arg.SequenceEqual(lenochClassificationIds)));
    }

    [Test]
    public async Task ValidateLenochClassificationsReturnsEmpty()
    {
        entryModification.LenochClassificationIds = null;

        var result = await service.ValidateLenochClassification(entryModification);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [Test]
    public void ValidateGlossaries_InvalidGlossaries_ThrowsBusinessValidationException()
    {
        var glossaryIds = Enumerable.Range(3, 5).ToList();
        entryModification.GlossaryIds = glossaryIds;
        var glossaries = glossaryIds.Select(id => new DomainModel.Glossary
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id + 10
        }).ToList();
        entry.Glossaries = glossaries;
        glossaryRepository.GetByIds(glossaryIds).Returns(glossaries);

        Assert.That(() => service.ValidateGlossaries(entryModification), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateGlossaries_ValidGlossaries_LoadsGlossaries()
    {
        var glossaryIds = Enumerable.Range(3, 5).ToList();
        entryModification.GlossaryIds = glossaryIds;
        var glossaries = glossaryIds.Select(id => new DomainModel.Glossary
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id
        }).ToList();
        entry.Glossaries = glossaries;

        glossaryRepository.GetByIds(glossaryIds).Returns(glossaries);

        var actual = await service.ValidateGlossaries(entryModification);

        Assert.That(actual, Is.EqualTo(glossaries));
        await glossaryRepository.Received()
            .GetByIds(Arg.Is<IEnumerable<int>>(arg => arg.SequenceEqual(glossaryIds)));
    }

    [Test]
    public async Task ValidateGlossariesReturnsEmpty()
    {
        entryModification.GlossaryIds = null;

        var result = await service.ValidateGlossaries(entryModification);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [Test]
    public void ValidatePictureFileThrowsExceptionForEmptyPicture()
    {
        var formFile = Substitute.For<IFormFile>();
        formFile.Length.ReturnsForAnyArgs(100000);

        var exception = Assert.Throws<BusinessValidationException>(() => service.ValidatePictureFile(null, formFile));
        Assert.That(exception, Is.Not.Null);
        Assert.That(exception.ModelKey, Is.EqualTo("picture"));
        Assert.That(exception.Message, Is.EqualTo("Es muss mindestens eine Bildbeschreibung vorhanden sein."));
    }

    [Test]
    [SetCulture("de-CH")]
    public void ValidatePictureFile_PictureTooBig_ThrowsBusinessValidationException()
    {
        var formFile = Substitute.For<IFormFile>();
        formFile.Length.ReturnsForAnyArgs((int)(2.1 * 1024 * 1024));
        var pictureDto = new PictureDetail
        {
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            EntityTag = null,
            SourceDe = null,
            SourceEn = null,
            SourceFr = null,
            SourceIt = null,
            SourceRm = null
        };

        var exception = Assert.Throws<BusinessValidationException>(() => service.ValidatePictureFile(pictureDto, formFile));
        Assert.That(exception, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception.ModelKey, Is.EqualTo("pictureFile"));
            Assert.That(exception.Message, Is.EqualTo("Die Abbildung überschreitet die maximale Dateigrösse von 2048.00 KB."));
        }
    }

    [Test]
    public void ValidatePictureFile_PictureFileNull_DoesNotThrow()
    {
        var pictureDto = new PictureDetail
        {
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            EntityTag = null,
            SourceDe = null,
            SourceEn = null,
            SourceFr = null,
            SourceIt = null,
            SourceRm = null
        };

        Assert.That(() => service.ValidatePictureFile(pictureDto, null), Throws.Nothing);
    }

    [Test]
    public async Task CanValidatePictureWithNull()
    {
        var result = await service.ValidatePicture(null);
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task CanValidatePicture()
    {
        var result = await service.ValidatePicture(picture);
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Translations.Count, Is.EqualTo(picture.Translations.Count));
        Assert.That(result.Translations.All(t => t.LanguageId == t.Language.Id));
    }

    [Test]
    public async Task ValidatePicture_WithUnknownLanguage_ThrowsBusinessValidationException()
    {
        picture.Translations.Add(new() { EntryId = 1, Description = "SHOULD THROW ERROR", LanguageId = 10 });

        var exception = await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidatePicture(picture));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception, Is.Not.Null);
            Assert.That(exception.ModelKey, Is.EqualTo("Language"));
            Assert.That(exception.Message, Is.EqualTo("Die Sprache mit der ID='10' wurde nicht gefunden."));
        }
    }

    [TestCase(0, Description = "Only new references")]
    [TestCase(1, Description = "New and updated references")]
    public async Task ValidateReferences_WithNewOrUpdatedReferences_ReturnsReferencesWithEntryId(int secondReferenceId)
    {
        entryModification.References[1].Id = secondReferenceId;
        entry.References.ToList()[1].Id = secondReferenceId;

        var result = await service.ValidateReferences(entryModification, entry);

        Assert.That(result, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(entry.References));
            Assert.That(result, Is.Not.Empty.And.All.Property(nameof(DomainModel.EntryReference.EntryId)).EqualTo(entry.Id));
        }
        await entryRepository.Received(1).GetByIds(Arg.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 2, 3 })));
    }

    [Test]
    public async Task ShouldValidateReferencesForEmptyReferences()
    {
        entryModification.References = null;
        var result = await service.ValidateReferences(entryModification, entry);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Count, Is.EqualTo(0));

        entryModification.References = new List<EntryModificationReference>();
        var result2 = await service.ValidateReferences(entryModification, entry);

        Assert.That(result2, Is.Not.Null);
        Assert.That(result2.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task ValidateReferences_ReferencedEntriesNotExisting_ThrowsBusinessValidationException()
    {
        entryRepository.GetByIds(Arg.Any<IEnumerable<int>>()).Returns(new List<DomainModel.Entry>());

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidateReferences(entryModification, entry));
    }

    [Test]
    public void ValidateExternalLinks_IfDataIsValid_SetsEntryId()
    {
        var update = new DomainModel.Entry
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 99,
            ExternalLinks =
            [
                new DomainModel.EntryExternalLink
                {
                    Id = 1,
                    Type = DomainModel.ExternalLinkType.Fedlex,
                    Url = "https://example.com"
                }
            ]
        };

        var result = service.ValidateExternalLinks(new EntryUpdate { ExternalLinks = [new EntryModificationExternalLink { Url = null }] }, update);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result.Single().EntryId, Is.EqualTo(99));
    }

    [Test]
    public void ValidateExternalLinks_IfDataIsInvalid_ThrowsBusinessValidationException()
    {
        var update = new DomainModel.Entry
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 99,
            ExternalLinks =
            [
                new DomainModel.EntryExternalLink
                {
                    Id = 1,
                    Type = DomainModel.ExternalLinkType.Fedlex,
                    Url = "thisisaninvalidlink"
                }
            ]
        };

        var ex = Assert.Throws<BusinessValidationException>(() => service.ValidateExternalLinks(new EntryUpdate { ExternalLinks = [new EntryModificationExternalLink { Url = null }] }, update));

        Assert.That(ex, Is.Not.Null);
        Assert.That(ex.Message, Is.EqualTo("URL des externen Verweises 'thisisaninvalidlink' ist invalid"));
    }

    [Test]
    public async Task ValidateSubjects_NoSubjectIds_ReturnsEmptyList()
    {
        var empty = new EntryCreate();
        var result = await service.ValidateSubjects(empty);

        Assert.That(result, Is.EqualTo(new List<DomainModel.Subject>()));

        await subjectRepository.DidNotReceive().GetByIds(Arg.Any<IEnumerable<int>>());
    }

    [Test]
    public async Task ValidateSubjects_WithDuplicateSubjectIds_ThrowsBusinessValidationException()
    {
        entryModification.SubjectIds = new List<int> { 1, 1 };
        await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidateSubjects(entryModification));
    }

    [Test]
    public async Task ValidateSubjects_ValidSubjectIds_ReturnsSubjects()
    {
        var result = await service.ValidateSubjects(entryModification);

        Assert.That(result, Is.EqualTo(subjects));

        await subjectRepository.Received(1).GetByIds(entryModification.SubjectIds);
    }

    [Test]
    public async Task ValidateSubjects_SubjectsNotFound_ThrowsBusinessValidationException()
    {
        subjectRepository.GetByIds(Arg.Any<IList<int>>()).Returns(new List<DomainModel.Subject> { subjects[0] });

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidateSubjects(entryModification));
    }

    [Test]
    public async Task ValidateDomains_NoDomainIds_ReturnsEmptyList()
    {
        var empty = new EntryCreate();
        var result = await service.ValidateDomains(empty);

        Assert.That(result, Is.EqualTo(new List<DomainModel.Domain>()));

        await domainRepository.DidNotReceive().GetByIds(Arg.Any<IEnumerable<int>>());
    }

    [Test]
    public async Task ValidateDomains_ValidDomainIds_ReturnsDomains()
    {
        var result = await service.ValidateDomains(entryModification);

        Assert.That(result, Is.EqualTo(domains));

        await domainRepository.Received(1).GetByIds(entryModification.DomainIds);
    }

    [Test]
    public async Task ValidateDomains_DomainsNotFound_ThrowsBusinessValidationException()
    {
        domainRepository.GetByIds(Arg.Any<IList<int>>()).Returns(new List<DomainModel.Domain> { domains[0] });

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidateDomains(entryModification));
    }

    [Test]
    public async Task ValidateDomains_WithNonMatchingSubjectDomains_ThrowsBusinessValidationException()
    {
        entryModification.SubjectIds = new List<int> { 1 };

        await Assert.ThrowsAsync<BusinessValidationException>(async () => await service.ValidateDomains(entryModification));
    }

    [Test]
    public async Task ValidateAdminInfos_ExistingCodes_LoadsAdminInfos()
    {
        entryModification.AdminInfos = adminInfoSummaries;

        var codes = new List<string> { "Test1", "Test2" };

        entry.AdminInfos = adminInfos;

        adminInfoRepository.GetByCodes(codes).Returns(adminInfos);

        var actual = await service.ValidateAdminInfos(entryModification);

        Assert.That(actual, Is.EqualTo(adminInfos));
    }

    [TestCaseSource(nameof(authorizedGlossariesCases))]
    public void AuthorizeGlossaries_WithAuthorizedRole_DoesNotThrowForAuthorized(
        IEnumerable<int> glossaryIds,
        bool isAdmin,
        bool isSuperUser,
        bool isWriter,
        IEnumerable<int> authorizedGlossaries,
        IEnumerable<DomainModel.Glossary> existingGlossaries)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        authorizationService.IsSuperUser().Returns(isSuperUser);
        authorizationService.IsWriter().Returns(isWriter);
        authorizationService.GetAuthorizedGlossaryIds().Returns(authorizedGlossaries);

        Assert.DoesNotThrow(() => service.AuthorizeGlossaries(glossaryIds, existingGlossaries));
    }

    [TestCaseSource(nameof(unauthorizedGlossariesCases))]
    public void AuthorizeGlossaries_WithUnauthorizedRole_ThrowsForbiddenException(
        IEnumerable<int> glossaryIds,
        bool isAdmin,
        bool isSuperUser,
        bool isWriter,
        IEnumerable<int> authorizedGlossaries,
        IEnumerable<DomainModel.Glossary> existingGlossaries)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        authorizationService.IsSuperUser().Returns(isSuperUser);
        authorizationService.IsWriter().Returns(isWriter);
        authorizationService.GetAuthorizedGlossaryIds().Returns(authorizedGlossaries);

        Assert.Throws<ForbiddenException>(() => service.AuthorizeGlossaries(glossaryIds, existingGlossaries));
    }

    [TestCaseSource(nameof(authorizedCollectionCases))]
    public void AuthorizeCollection_WithAuthorizedRole_DoesNotThrowForAuthorized(
        int collectionId,
        bool isAdmin,
        bool isSuperUser,
        bool isWriter,
        IEnumerable<int> authorizedCollections,
        int? existingCollection)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        authorizationService.IsSuperUser().Returns(isSuperUser);
        authorizationService.IsWriter().Returns(isWriter);
        authorizationService.GetAuthorizedCollectionIds().Returns(authorizedCollections);

        Assert.DoesNotThrow(() => service.AuthorizeCollection(collectionId, existingCollection));
    }

    [TestCaseSource(nameof(unauthorizedCollectionCases))]
    public void AuthorizeCollection_WithUnauthorizedRole_ThrowsForbiddenException(
        int collectionId,
        bool isAdmin,
        bool isSuperUser,
        bool isWriter,
        IEnumerable<int> authorizedCollections,
        int? existingCollection)
    {
        authorizationService.IsAdmin().Returns(isAdmin);
        authorizationService.IsSuperUser().Returns(isSuperUser);
        authorizationService.IsWriter().Returns(isWriter);
        authorizationService.GetAuthorizedCollectionIds().Returns(authorizedCollections);

        Assert.Throws<ForbiddenException>(() => service.AuthorizeCollection(collectionId, existingCollection));
    }

    private static readonly object[] authorizedGlossariesCases =
    {
        new object[] { null, false, false, false, Array.Empty<int>(), null },
        new object[] { new[] { 1 }, true, false, false, Array.Empty<int>(), null },
        new object[] { new[] { 1, 2, 3 }, true, false, false, Array.Empty<int>(), null },
        new object[] { new[] { 1 }, false, true, false, Array.Empty<int>(), null },
        new object[] { new[] { 1, 2, 3 }, false, true, false, Array.Empty<int>(), null },
        new object[] { new[] { 1 }, false, false, true, new[] { 1 }, null },
        new object[] { new[] { 1 }, false, false, true, new[] { 3, 4, 1 }, null },
        new object[] { new[] { 1, 2, 3 }, false, false, true, new[] { 1, 3 }, new[] { CreateGlossary(2) } },
        new object[] { new[] { 1 }, false, false, true, Array.Empty<int>(), new[] { CreateGlossary(1) } },
        new object[] { new[] { 1, 2, 3, 4 }, false, false, true, new[] { 1, 3 }, new[] { CreateGlossary(2), CreateGlossary(4) } },
    };

    private static readonly object[] unauthorizedGlossariesCases =
    {
        new object[] { new[] { 1 }, false, false, false, Array.Empty<int>(), null },
        new object[] { new[] { 1 }, false, false, true, Array.Empty<int>(), null },
        new object[] { new[] { 2 }, false, false, true, new[] { 1 }, null },
        new object[] { new[] { 1, 2 }, false, false, true, new[] { 1, 3, 4 }, null },
        new object[] { new[] { 1, 2 }, false, false, true, Array.Empty<int>(), new[] { CreateGlossary(1) } },
        new object[] { new[] { 1, 2, 3 }, false, false, true, new[] { 2 }, new[] { CreateGlossary(1) } },
        new object[] { new[] { 1, 2, 3, 4 }, false, false, true, new[] { 1 }, new[] { CreateGlossary(2), CreateGlossary(4) } },
    };

    private static readonly object[] authorizedCollectionCases =
    {
        new object[] { 1, true, false, false, Array.Empty<int>(), null },
        new object[] { 1, false, true, false, Array.Empty<int>(), null },
        new object[] { 1, false, false, true, new[] { 1 }, null },
        new object[] { 1, false, false, true, Array.Empty<int>(), 1 },
    };

    private static readonly object[] unauthorizedCollectionCases =
    {
        new object[] { 1, false, false, false, Array.Empty<int>(), null },
        new object[] { 1, false, false, true, Array.Empty<int>(), null },
        new object[] { 2, false, false, true, new[] { 1 }, null },
        new object[] { 2, false, false, true, Array.Empty<int>(), 1 },
        new object[] { 2, false, false, true, new[] { 3 }, 1 },
        new object[] { 2, false, false, true, new[] { 3, 4, 5 }, 1 },
    };

    private static DomainModel.Glossary CreateGlossary(int id)
    {
        return new DomainModel.Glossary
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id
        };
    }
}
