using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using ResourceModel = Bk.Termdat.Business.Resource.Models;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class EntryHeaderUpdateServiceTests
{
    private EntryHeaderUpdateService service;

    private readonly IEntryValidationService entryValidationService = Substitute.For<IEntryValidationService>();
    private readonly IIdentityService identityService = Substitute.For<IIdentityService>();
    private readonly IUserAccountService userAccountService = Substitute.For<IUserAccountService>();
    private readonly IAdminInfoService adminInfoService = Substitute.For<IAdminInfoService>();
    private readonly IEntryRepository entryRepository = Substitute.For<IEntryRepository>();
    private readonly ISearchQueueClient searchQueueClient = Substitute.For<ISearchQueueClient>();
    private readonly IAuthorizationService authorizationService = Substitute.For<IAuthorizationService>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IMapper mapper = Substitute.For<IMapper>();
    private const string TestEmail = "unit@test.ch";

    // The chip field updates report DataWasChanged only when SaveChangesAsync affects more than Ids.Count() + 1 rows.
    // With Ids = { 1 }, two rows are the entry and the user account; a third row is a changed relation row.
    private static readonly (string Name, int AffectedRows, bool ExpectedDataWasChanged)[] affectedRowCounts =
    [
        ("OnlyEntryRowsSaved", 2, false),
        ("RelationRowsSaved", 3, true)
    ];

    private static readonly TestCaseData[] adminInfoActionCases =
    [
        .. WithAffectedRows("Add", MultiEditAction.Add, new[] { "Code1", "Code2" }),
        .. WithAffectedRows("Set", MultiEditAction.Set, new[] { "Code1", "Code2" }),
        .. WithAffectedRows("Remove", MultiEditAction.Remove, null)
    ];

    private static readonly TestCaseData[] glossaryActionCases =
    [
        .. WithAffectedRows("Add", MultiEditAction.Add, new[] { "1", "2" }, new[] { 1, 2 }),
        .. WithAffectedRows("Set", MultiEditAction.Set, new[] { "2" }, new[] { 2 }),
        .. WithAffectedRows("Remove", MultiEditAction.Remove, null, Array.Empty<int>())
    ];

    private static readonly TestCaseData[] relatedCollectionActionCases =
    [
        .. WithAffectedRows("Add", MultiEditAction.Add, new[] { "3", "4" }, new[] { 1, 2, 3, 4 }),
        .. WithAffectedRows("Set", MultiEditAction.Set, new[] { "3", "4" }, new[] { 3, 4 }),
        .. WithAffectedRows("Remove", MultiEditAction.Remove, null, Array.Empty<int>())
    ];

    private static readonly TestCaseData[] subjectAndDomainCases =
    [
        new TestCaseData(true, new[] { 2 }, new[] { 4 }).SetArgDisplayNames("Replace"),
        new TestCaseData(false, new[] { 1, 2 }, new[] { 11, 4 }).SetArgDisplayNames("Add")
    ];

    private static readonly TestCaseData[] headerUpdateWithoutFieldCases =
    [
        HeaderUpdateCase("WithoutCollection", update => update.CollectionId = null),
        HeaderUpdateCase("WithoutStatus", update => update.Status = null),
        HeaderUpdateCase("WithoutOffice", update => update.OfficeId = null),
        HeaderUpdateCase("WithoutReliability", update => update.Reliability = null)
    ];

    private static readonly TestCaseData[] commentChangeCases =
    [
        new TestCaseData(MultiEditAction.Add, "Add comment", "comment" + Environment.NewLine + "Add comment").SetArgDisplayNames("Add"),
        new TestCaseData(MultiEditAction.Set, "Test comment", "Test comment").SetArgDisplayNames("Set")
    ];

    private static readonly TestCaseData[] commentWithoutChangeCases =
    [
        new TestCaseData(MultiEditAction.Remove, string.Empty, null, null).SetArgDisplayNames("RemoveEmptyComment"),
        new TestCaseData(MultiEditAction.Set, "Set comment", "Set comment", "Set comment").SetArgDisplayNames("SetSameComment")
    ];

    private static readonly TestCaseData[] updateSourceInvalidRequestCases =
    [
        new TestCaseData(MultiEditAction.Remove, "newsource").SetArgDisplayNames("RemoveAction"),
        new TestCaseData(MultiEditAction.Set, " ").SetArgDisplayNames("EmptySource")
    ];

    private static readonly string[] allSourceFields =
    [
        EntrySearchAndReplaceUpdate.DefinitionSource,
        EntrySearchAndReplaceUpdate.NoteSource,
        EntrySearchAndReplaceUpdate.ContextSource,
        EntrySearchAndReplaceUpdate.AbbreviationSource,
        EntrySearchAndReplaceUpdate.TerminusSource,
        EntrySearchAndReplaceUpdate.NameSource,
        EntrySearchAndReplaceUpdate.MetadataSource,
        EntrySearchAndReplaceUpdate.PhraseologySource
    ];

    private static readonly TestCaseData[] setTerminusSourceCases =
    [
        new TestCaseData(new[] { 1 }, new[] { 1, 2, 3 }).SetArgDisplayNames("CommonLanguage"),
        // Only entries 2 and 3 have a translation in language 3.
        new TestCaseData(new[] { 3 }, new[] { 2, 3 }).SetArgDisplayNames("RareLanguage")
    ];

    private static readonly TestCaseData[] addSourceWhenAllDestinationValuesAreFilledCases =
    [
        new TestCaseData(new[] { 1, 2, 3 }, allSourceFields, new[] { 2, 3 }).SetArgDisplayNames("AllSourceFields"),
        new TestCaseData(
            new[] { 1, 2 },
            new[] { EntrySearchAndReplaceUpdate.MetadataSource, EntrySearchAndReplaceUpdate.PhraseologySource },
            new[] { 1 }).SetArgDisplayNames("MetadataAndPhraseologySource")
    ];

    private static readonly TestCaseData[] moveContentInvalidRequestCases =
    [
        new TestCaseData(new[] { 1 }, "", "terminus").SetArgDisplayNames("EmptySourceField"),
        new TestCaseData(Array.Empty<int>(), "source", "terminus").SetArgDisplayNames("EmptyLanguageIds"),
        new TestCaseData(new[] { 1 }, "terminus", "").SetArgDisplayNames("EmptyDestinationField"),
        new TestCaseData(new[] { 1 }, "terminus", "terminus").SetArgDisplayNames("SameSourceAndDestinationField")
    ];

    private static readonly TestCaseData[] moveContentPrerequisiteNotMetCases =
    [
        // Entry 1, language 1: every Note is filled.
        new TestCaseData(1, EntrySearchAndReplaceUpdate.Abbreviation, EntrySearchAndReplaceUpdate.Note).SetArgDisplayNames("NotAllDestinationFieldsAreEmpty"),
        // Entry 4, language 1: Name, Abbreviation and Phraseology are empty, so no mandatory field would remain.
        new TestCaseData(4, EntrySearchAndReplaceUpdate.Terminus, EntrySearchAndReplaceUpdate.Note).SetArgDisplayNames("AllBaseFieldsAreEmpty")
    ];

    private static readonly TestCaseData[] moveOnlyFirstSynonymCases =
    [
        // Entries 1 and 2: only entry 1, language 1 has a second synonym, and its Definition is empty.
        new TestCaseData(new[] { 1, 2 }, new[] { 1, 2, 3 }, false).SetArgDisplayNames("OtherSynonymsWithoutDefinition"),
        // Entry 3, language 1: the second and third synonyms already have a Definition.
        new TestCaseData(new[] { 3 }, new[] { 1 }, true).SetArgDisplayNames("OtherSynonymsWithDefinition")
    ];

    private Entry entry;
    private Entry entry1;
    private Entry entry2;
    private Entry[] entriesForSourceUpdate;
    private Entry[] entriesForContentMove;

    private EntryHeaderUpdate entryHeaderUpdate;

    [SetUp]
    public void SetUp()
    {
        entry = CreateTestEntry();
        entryHeaderUpdate = new EntryHeaderUpdate
        {
            Ids = new List<int> { 1 },
            OfficeId = 2,
            CollectionId = 2,
            Status = ResourceModel.Status.InProgress,
            Reliability = ResourceModel.Reliability.Tentative,
            ReplaceSubjects = false
        };

        entryRepository.GetByIds(Arg.Any<IEnumerable<int>>()).Returns(new List<Entry> { entry });
        entryRepository.GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(new List<int> { 1 }))).Returns(new List<Entry> { entry });

        entry1 = CreateTestEntry(1);
        entry1.ConceptSystemPositionId = 1;
        entry2 = CreateTestEntry(2);
        entry2.ConceptSystemPositionId = 1;

        entryRepository.GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(new List<int> { 1, 2 }))).Returns(new List<Entry> { entry1, entry2 });

        identityService.GetCurrentEmail().Returns(TestEmail);
        entryValidationService.ValidateSubjects(Arg.Any<IEntryModification>()).Returns(new List<Subject>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 2 }
        });
        entryValidationService.ValidateDomains(Arg.Any<IEntryModification>()).Returns(new List<Domain.Models.Domain>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 4 }
        });
        entriesForSourceUpdate = [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                OfficeId = 1,
                CollectionId = 1,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 1,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "Definition 1",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "Phraseology 1",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "PhraseologySource 1"
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 1,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "Name 2",
                        Context = "Context 2",
                        Definition = "Definition 2",
                        Note = "Note 2",
                        Metadata = "Metadata 2",
                        Phraseology = "Phraseology 2",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "NameSource 2",
                        ContextSource = "ContextSource 2",
                        DefinitionSource = "DefinitionSource 2",
                        NoteSource = "NoteSource 2",
                        MetadataSource = "MetadataSource 2",
                        PhraseologySource = "PhraseologySource 2"
                    }
                },
                Comment = "Test Replace test comment"
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                OfficeId = 2,
                CollectionId = 3,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 2,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "Definition 1",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "Phraseology 1",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "PhraseologySource 1"
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 2,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "Name 2",
                        Context = "Context 2",
                        Definition = "Definition 2",
                        Note = "Note 2",
                        Metadata = "Metadata 2",
                        Phraseology = "Phraseology 2",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "NameSource 2",
                        ContextSource = "ContextSource 2",
                        DefinitionSource = "DefinitionSource 2",
                        NoteSource = "NoteSource 2",
                        MetadataSource = "MetadataSource 2",
                        PhraseologySource = "PhraseologySource 2"
                    },
                    new()
                    {
                        LanguageId = 3,
                        EntryId = 2,
                        Terminus = "Terminus 3",
                        Abbreviation = "Abbreviation 3",
                        Name = "Name 3",
                        Context = "Context 3",
                        Definition = "Definition 3",
                        Note = "Note 3",
                        Metadata = "Metadata 3",
                        Phraseology = "Phraseology 3",
                        TerminusSource = "TerminusSource 3",
                        AbbreviationSource = "AbbreviationSource 3",
                        NameSource = "NameSource 3",
                        ContextSource = "ContextSource 3",
                        DefinitionSource = "DefinitionSource 3",
                        NoteSource = "NoteSource 3",
                        MetadataSource = "MetadataSource 3",
                        PhraseologySource = "PhraseologySource 3"
                    }
                },
                Comment = "Test Test test comment"
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 3,
                OfficeId = 2,
                CollectionId = 3,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 3,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "Definition 1",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "Phraseology 1",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "",
                        PhraseologySource = ""
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 3,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "Name 2",
                        Context = "Context 2",
                        Definition = "Definition 2",
                        Note = "Note 2",
                        Metadata = "Metadata 2",
                        Phraseology = "Phraseology 2",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "NameSource 2",
                        ContextSource = "ContextSource 2",
                        DefinitionSource = "DefinitionSource 2",
                        NoteSource = "NoteSource 2",
                        MetadataSource = "MetadataSource 2",
                        PhraseologySource = "PhraseologySource 2"
                    },
                    new()
                    {
                        LanguageId = 3,
                        EntryId = 3,
                        Terminus = "Terminus 3",
                        Abbreviation = "Abbreviation 3",
                        Name = "Name 3",
                        Context = "Context 3",
                        Definition = "Definition 3",
                        Note = "Note 3",
                        Metadata = "Metadata 3",
                        Phraseology = "Phraseology 3",
                        TerminusSource = "TerminusSource 3",
                        AbbreviationSource = "AbbreviationSource 3",
                        NameSource = "NameSource 3",
                        ContextSource = "ContextSource 3",
                        DefinitionSource = "DefinitionSource 3",
                        NoteSource = "NoteSource 3",
                        MetadataSource = "MetadataSource 3",
                        PhraseologySource = "PhraseologySource 3"
                    }
                },
                Comment = "comment"
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 4,
                OfficeId = 4,
                CollectionId = 5,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 4,
                        Terminus = "Terminus 1",
                        Abbreviation = "",
                        Name = "",
                        Context = "",
                        Definition = "",
                        Note = "",
                        Metadata = "",
                        Phraseology = "",
                        TerminusSource = "",
                        AbbreviationSource = "",
                        NameSource = "",
                        ContextSource = "",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 4,
                        Terminus = "Terminus 1",
                        Abbreviation = "",
                        Name = "",
                        Context = "",
                        Definition = "",
                        Note = "",
                        Metadata = "",
                        Phraseology = "",
                        TerminusSource = "",
                        AbbreviationSource = "",
                        NameSource = "",
                        ContextSource = "",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 1
                    }
                },
            }];

        entriesForContentMove = [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                OfficeId = 1,
                CollectionId = 1,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 1,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 1,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "",
                        Context = "Context 1",
                        Definition = "",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "",
                        Sequence = 2
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 1,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "Name 2",
                        Context = "Context 2",
                        Definition = "",
                        Note = "Note 2",
                        Metadata = "Metadata 2",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "NameSource 2",
                        ContextSource = "ContextSource 2",
                        DefinitionSource = "",
                        NoteSource = "NoteSource 2",
                        MetadataSource = "MetadataSource 2",
                        PhraseologySource = "",
                        Sequence = 1
                    }
                },
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 2,
                OfficeId = 2,
                CollectionId = 3,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 2,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 2,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "Name 2",
                        Context = "Context 2",
                        Definition = "",
                        Note = "Note 2",
                        Metadata = "Metadata 2",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "NameSource 2",
                        ContextSource = "ContextSource 2",
                        DefinitionSource = "",
                        NoteSource = "NoteSource 2",
                        MetadataSource = "MetadataSource 2",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 3,
                        EntryId = 2,
                        Terminus = "Terminus 3",
                        Abbreviation = "Abbreviation 3",
                        Name = "Name 3",
                        Context = "Context 3",
                        Definition = "",
                        Note = "Note 3",
                        Metadata = "Metadata 3",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 3",
                        AbbreviationSource = "AbbreviationSource 3",
                        NameSource = "NameSource 3",
                        ContextSource = "ContextSource 3",
                        DefinitionSource = "",
                        NoteSource = "NoteSource 3",
                        MetadataSource = "MetadataSource 3",
                        PhraseologySource = "",
                        Sequence = 1
                    }
                },
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 3,
                OfficeId = 2,
                CollectionId = 3,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 3,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 3,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "Definition 1",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "",
                        Sequence = 2
                    },
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 3,
                        Terminus = "Terminus 1",
                        Abbreviation = "Abbreviation 1",
                        Name = "Name 1",
                        Context = "Context 1",
                        Definition = "Definition 1",
                        Note = "Note 1",
                        Metadata = "Metadata 1",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "AbbreviationSource 1",
                        NameSource = "NameSource 1",
                        ContextSource = "ContextSource 1",
                        DefinitionSource = "DefinitionSource 1",
                        NoteSource = "NoteSource 1",
                        MetadataSource = "MetadataSource 1",
                        PhraseologySource = "",
                        Sequence = 3
                    }
                }
            },
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 4,
                OfficeId = 4,
                CollectionId = 5,
                Translations = new List<EntryLanguage>
                {
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 4,
                        Terminus = "Terminus 1",
                        Abbreviation = "",
                        Name = "",
                        Context = "",
                        Definition = "",
                        Note = "",
                        Metadata = "",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "",
                        NameSource = "",
                        ContextSource = "",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 1
                    },
                    new()
                    {
                        LanguageId = 1,
                        EntryId = 4,
                        Terminus = "Terminus 1",
                        Abbreviation = "",
                        Name = "",
                        Context = "",
                        Definition = "",
                        Note = "",
                        Metadata = "",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 1",
                        AbbreviationSource = "",
                        NameSource = "",
                        ContextSource = "",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 2
                    },
                    new()
                    {
                        LanguageId = 2,
                        EntryId = 4,
                        Terminus = "Terminus 2",
                        Abbreviation = "Abbreviation 2",
                        Name = "",
                        Context = "",
                        Definition = "",
                        Note = "",
                        Metadata = "",
                        Phraseology = "",
                        TerminusSource = "TerminusSource 2",
                        AbbreviationSource = "AbbreviationSource 2",
                        NameSource = "",
                        ContextSource = "",
                        DefinitionSource = "",
                        NoteSource = "",
                        MetadataSource = "",
                        PhraseologySource = "",
                        Sequence = 1
                    }
                }
            }];

        authorizationService.CanEdit(Arg.Any<Entry>()).Returns(true);
        authorizationService.IsAdmin().Returns(true);
        service = new EntryHeaderUpdateService(entryValidationService,
            userAccountService,
            identityService,
            adminInfoService,
            unitOfWork,
            entryRepository,
            searchQueueClient,
            authorizationService,
            mapper,
            new NullLogger<EntryHeaderUpdateService>());
    }

    [TearDown]
    public void TearDown()
    {
        entryValidationService.ClearSubstitute();
        identityService.ClearSubstitute();
        unitOfWork.ClearSubstitute();
        searchQueueClient.ClearSubstitute();
        entryRepository.ClearSubstitute();
        mapper.ClearSubstitute();
        userAccountService.ClearSubstitute();
        authorizationService.ClearSubstitute();
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);
        entryRepository.GetByIdsForUpdate(Arg.Is(entryHeaderUpdate.Ids)).Returns(
        [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Deleted = false
            }
        ]);

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(new Entry { CreatedBy = null, ModifiedBy = null });

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateMandatoryHeaderFields(entryHeaderUpdate));
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_ForEntryWithDeletedFlag_ShouldThrowCanNotBeChangedException()
    {
        entryRepository.GetByIdsForUpdate(Arg.Is(entryHeaderUpdate.Ids)).Returns(
        [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Deleted = true
            }
        ]);

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(new Entry { CreatedBy = null, ModifiedBy = null });

        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.UpdateMandatoryHeaderFields(entryHeaderUpdate));
    }

    [TestCaseSource(nameof(subjectAndDomainCases))]
    public async Task UpdateMandatoryHeaderFields_AddOrReplaceSubjectAndDomain_CallsDependencies(
        bool replaceSubjects,
        int[] expectedSubjectIds,
        int[] expectedDomainIds)
    {
        entryHeaderUpdate.SubjectIds = [2];
        entryHeaderUpdate.DomainIds = [4];
        entryHeaderUpdate.ReplaceSubjects = replaceSubjects;

        var mappedUpdateEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = entry.Id,
            Subjects = new List<Subject>() { new() { CreatedBy = null, ModifiedBy = null, Id = 2 } },
            Domains = new List<Domain.Models.Domain>() { new() { CreatedBy = null, ModifiedBy = null, Id = 4 } },
        };
        EntryUpdate mappedEntryUpdate = null;
        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Do<EntryUpdate>(x => mappedEntryUpdate = x)).Returns(mappedUpdateEntry);
        entryRepository.UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateMandatoryHeaderFields(entryHeaderUpdate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedUpdateEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedUpdateEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.True);
            Assert.That(mappedEntryUpdate.SubjectIds, Is.SameAs(entryHeaderUpdate.SubjectIds));
            Assert.That(mappedEntryUpdate.DomainIds, Is.SameAs(entryHeaderUpdate.DomainIds));
            Assert.That(updatedEntry.Subjects.Select(s => s.Id), Is.EqualTo(expectedSubjectIds));
            Assert.That(updatedEntry.Domains.Select(d => d.Id), Is.EqualTo(expectedDomainIds));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(entryHeaderUpdate.Ids)));
        mapper.Received(1).Map<Entry>(Arg.Any<EntryUpdate>());
        entryRepository.Received(1).UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_WithValidData_CallsDependencies()
    {
        entryHeaderUpdate.SubjectIds = [2];
        entryHeaderUpdate.DomainIds = [4];
        entryHeaderUpdate.ReplaceSubjects = true;

        var mappedEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = entry.Id,
            OfficeId = 2,
            CollectionId = 2,
            Reliability = Domain.Models.Reliability.Tentative,
            Status = Domain.Models.Status.InProgress,
            Subjects = new List<Subject>() { new() { CreatedBy = null, ModifiedBy = null, Id = 2 } },
            Domains = new List<Domain.Models.Domain>() { new() { CreatedBy = null, ModifiedBy = null, Id = 4 } },
        };
        EntryUpdate mappedEntryUpdate = null;
        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Do<EntryUpdate>(x => mappedEntryUpdate = x)).Returns(mappedEntry);
        entryRepository.UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateMandatoryHeaderFields(entryHeaderUpdate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.True);
            AssertMappedHeaderFields(mappedEntryUpdate);
            AssertHasOriginalNonHeaderValues(updatedEntry);
            Assert.That(updatedEntry.Status, Is.EqualTo(Domain.Models.Status.InProgress));
            Assert.That(updatedEntry.Reliability, Is.EqualTo(Domain.Models.Reliability.Tentative));
            Assert.That(updatedEntry.CollectionId, Is.EqualTo(2));
            Assert.That(updatedEntry.OfficeId, Is.EqualTo(2));
            Assert.That(updatedEntry.Subjects.First().Id, Is.EqualTo(2));
            Assert.That(updatedEntry.Domains.First().Id, Is.EqualTo(4));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(entryHeaderUpdate.Ids)));
        mapper.Received(1).Map<Entry>(Arg.Any<EntryUpdate>());
        await entryValidationService.Received(1).ValidateCollection(Arg.Is<EntryUpdate>(u => u.CollectionId == entryHeaderUpdate.CollectionId));
        await entryValidationService.Received(1).ValidateOffice(Arg.Is<EntryUpdate>(u => u.OfficeId == entryHeaderUpdate.OfficeId));
        entryRepository.Received(1).UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_WithValidDataButWithoutChange_CallsDependenciesAndReturnsCorrectly()
    {
        entryHeaderUpdate.CollectionId = entry.CollectionId;
        entryHeaderUpdate.OfficeId = entry.OfficeId;
        entryHeaderUpdate.Reliability = ResourceModel.Reliability.Verified;
        entryHeaderUpdate.Status = ResourceModel.Status.Validated;
        entryHeaderUpdate.SubjectIds = [1];
        entryHeaderUpdate.DomainIds = [11];

        var mappedEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = entry.Id,
            OfficeId = entry.OfficeId,
            CollectionId = entry.CollectionId,
            Reliability = Domain.Models.Reliability.Verified,
            Status = Domain.Models.Status.Validated,
            Subjects = new List<Subject>() { new() { CreatedBy = null, ModifiedBy = null, Id = 1 } },
            Domains = new List<Domain.Models.Domain>() { new() { CreatedBy = null, ModifiedBy = null, Id = 11 } },
        };
        EntryUpdate mappedEntryUpdate = null;
        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Do<EntryUpdate>(x => mappedEntryUpdate = x)).Returns(mappedEntry);
        entryRepository.UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateMandatoryHeaderFields(entryHeaderUpdate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.False);
            AssertMappedHeaderFields(mappedEntryUpdate);
            AssertHasOriginalValues(updatedEntry);
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(entryHeaderUpdate.Ids)));
        mapper.Received(1).Map<Entry>(Arg.Any<EntryUpdate>());
        await entryValidationService.Received(1).ValidateCollection(Arg.Is<EntryUpdate>(u => u.CollectionId == entryHeaderUpdate.CollectionId));
        await entryValidationService.Received(1).ValidateOffice(Arg.Is<EntryUpdate>(u => u.OfficeId == entryHeaderUpdate.OfficeId));
        entryRepository.Received(1).UpdateMandatoryHeaderFields(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [TestCaseSource(nameof(headerUpdateWithoutFieldCases))]
    public async Task UpdateMandatoryHeaderFields_WithoutOneHeaderField_ShouldSetModified(Action<EntryHeaderUpdate> removeField)
    {
        removeField(entryHeaderUpdate);

        var mappedEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = entry.Id
        };

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);

        var updateResult = await service.UpdateMandatoryHeaderFields(entryHeaderUpdate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.True);
        }
    }

    [Test]
    public async Task UpdateMandatoryHeaderFields_AsNonAdminWithoutCollectionPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(true);
        authorizationService.IsAdmin().Returns(false);
        entryRepository.GetByIdsForUpdate(Arg.Is(entryHeaderUpdate.Ids)).Returns(
        [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Deleted = false
            }
        ]);
        authorizationService.GetAuthorizedCollectionIds().Returns([4]);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateMandatoryHeaderFields(entryHeaderUpdate));
    }

    [Test]
    public async Task UpdateGlossaries_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);
        var ids = new List<int> { 1 };
        entryRepository.GetByIdsForUpdate(Arg.Is(entryHeaderUpdate.Ids)).Returns(
        [
            new()
            {
                CreatedBy = null,
                ModifiedBy = null,
                Id = 1,
                Deleted = false
            }
        ]);

        var dto = new EntryChipFieldUpdate
        {
            Codes = null,
            Ids = ids
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateGlossaries(dto));
    }

    [Test]
    public async Task UpdateGlossaries_ForEntryWithDeletedFlag_ShouldThrowCanNotBeChangedException()
    {
        var ids = new List<int> { 1 };
        entryRepository.GetByIdsForUpdate(Arg.Is(ids)).Returns([new() { CreatedBy = null, ModifiedBy = null, Id = 1, Deleted = true }]);

        var dto = new EntryChipFieldUpdate
        {
            Codes = null,
            Ids = ids
        };

        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.UpdateGlossaries(dto));
    }

    [Test]
    public async Task UpdateGlossaries_ForUnknownAction_ShouldThrowInvalidEnumArgumentException()
    {
        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "2", "3" },
            Action = (MultiEditAction)5
        };

        await Assert.ThrowsAsync<InvalidEnumArgumentException>(() => service.UpdateGlossaries(dto));
    }

    [Test]
    public async Task UpdateGlossaries_AsNonAdminWithoutGlossaryPermission_ShouldThrowForbiddenException()
    {
        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "2", "3" },
            Action = MultiEditAction.Add
        };

        authorizationService.IsAdmin().Returns(false);
        authorizationService.GetAuthorizedGlossaryIds().Returns([4]);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateGlossaries(dto));
    }

    [Test]
    public async Task UpdateGlossaries_ForInvalidCode_ShouldThrowInvalidEnumArgumentException()
    {
        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "a" },
            Action = (MultiEditAction)5
        };

        await Assert.ThrowsAsync<InvalidEnumArgumentException>(() => service.UpdateGlossaries(dto));
    }

    [TestCaseSource(nameof(glossaryActionCases))]
    public async Task UpdateGlossaries_ForAction_ShouldCallServicesAndReturnDataWasChangedCorrectly(
        MultiEditAction action,
        string[] codes,
        int[] glossaryIds,
        int affectedRows,
        bool expectedDataWasChanged)
    {
        var ids = new List<int> { 1 };
        var dto = new EntryChipFieldUpdate
        {
            Action = action,
            Codes = codes,
            Ids = ids
        };

        unitOfWork.SaveChangesAsync().Returns(affectedRows);

        var mappedEntry = new Entry { CreatedBy = null, ModifiedBy = null };
        var validatedGlossaries = glossaryIds.Select(id => new Glossary
        {
            CreatedBy = null,
            ModifiedBy = null,
            Code = null,
            Id = id
        }).ToList();

        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);
        entryValidationService.ValidateGlossaries(Arg.Any<IEntryModification>()).Returns(validatedGlossaries);
        entryRepository.UpdateGlossaries(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateGlossaries(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.EqualTo(expectedDataWasChanged));
            AssertHasOriginalValues(updatedEntry);
            Assert.That(updatedEntry.Glossaries, Is.SameAs(validatedGlossaries));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Is<EntryUpdate>(arg =>
            arg.GlossaryIds.SequenceEqual(glossaryIds)));
        await entryValidationService.Received(1).ValidateGlossaries(Arg.Is<EntryUpdate>(arg =>
            arg.GlossaryIds.SequenceEqual(glossaryIds)));
        entryRepository.Received(1).UpdateGlossaries(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateAdminInfos_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);

        var dto = new EntryChipFieldInputUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<AdminInfoSummary> {
                new() { Id = 1, Code = "Code1" },
                new() { Id = 2, Code = "Code2" },
            },
            Action = MultiEditAction.Add
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAdminInfos(dto));
    }

    [Test]
    public async Task UpdateAdminInfos_ForUnknownAction_ShouldThrowInvalidEnumArgumentException()
    {
        var dto = new EntryChipFieldInputUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<AdminInfoSummary> {
                new() { Id = 1, Code = "Code1" },
                new() { Id = 2, Code = "Code2" },
            },
            Action = (MultiEditAction)5
        };

        await Assert.ThrowsAsync<InvalidEnumArgumentException>(() => service.UpdateAdminInfos(dto));
    }

    [TestCaseSource(nameof(adminInfoActionCases))]
    public async Task UpdateAdminInfos_ForAction_ShouldCallServicesAndReturnDataWasChangedCorrectly(
        MultiEditAction action,
        string[] expectedAdminInfoCodes,
        int affectedRows,
        bool expectedDataWasChanged)
    {
        var ids = new List<int> { 1 };
        var dto = new EntryChipFieldInputUpdate
        {
            Action = action,
            Ids = ids,
            Codes = new List<AdminInfoSummary> {
                new() { Id = 1, Code = "Code1" },
                new() { Id = 2, Code = "Code2" },
            },
        };

        unitOfWork.SaveChangesAsync().Returns(affectedRows);

        var mappedEntry = new Entry { CreatedBy = null, ModifiedBy = null };
        var validatedAdminInfos = (expectedAdminInfoCodes ?? []).Select(code => new AdminInfo
        {
            Code = code,
            CreatedBy = null,
            ModifiedBy = null
        }).ToList();

        Entry updatedEntry = null;
        EntryUpdate mappedUpdate = null;

        mapper.Map<Entry>(Arg.Do<EntryUpdate>(x => mappedUpdate = x)).Returns(mappedEntry);
        entryValidationService.ValidateAdminInfos(Arg.Any<IEntryModification>()).Returns(validatedAdminInfos);
        entryRepository.UpdateAdminInfos(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateAdminInfos(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.EqualTo(expectedDataWasChanged));
            AssertHasOriginalValues(updatedEntry);
            Assert.That(updatedEntry.AdminInfos, Is.SameAs(validatedAdminInfos));
            Assert.That(mappedUpdate.AdminInfos?.Select(adminInfo => adminInfo.Code), Is.EqualTo(expectedAdminInfoCodes));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Any<EntryUpdate>());
        entryRepository.Received(1).UpdateAdminInfos(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateRelatedCollections_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);

        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "2", "3" },
            Action = MultiEditAction.Set
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateRelatedCollections(dto));
    }

    [Test]
    public async Task UpdateRelatedCollections_ForUnknownAction_ShouldThrowInvalidEnumArgumentException()
    {
        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "2", "3" },
            Action = (MultiEditAction)5
        };

        await Assert.ThrowsAsync<InvalidEnumArgumentException>(() => service.UpdateRelatedCollections(dto));
    }

    [Test]
    public async Task UpdateRelatedCollections_AsNonAdminWithoutCollectionPermission_ShouldThrowForbiddenException()
    {
        var dto = new EntryChipFieldUpdate
        {
            Ids = new List<int> { 1 },
            Codes = new List<string> { "2", "3" },
            Action = MultiEditAction.Set
        };
        authorizationService.IsAdmin().Returns(false);
        authorizationService.GetAuthorizedCollectionIds().Returns([4]);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateRelatedCollections(dto));
    }

    [TestCaseSource(nameof(relatedCollectionActionCases))]
    public async Task UpdateRelatedCollections_ForAction_ShouldCallServicesAndReturnDataWasChangedCorrectly(
        MultiEditAction action,
        string[] codes,
        int[] collectionIds,
        int affectedRows,
        bool expectedDataWasChanged)
    {
        var ids = new List<int> { 1 };
        var dto = new EntryChipFieldUpdate
        {
            Action = action,
            Ids = ids,
            Codes = codes
        };

        unitOfWork.SaveChangesAsync().Returns(affectedRows);

        var mappedEntry = new Entry { CreatedBy = null, ModifiedBy = null };
        var validatedCollections = collectionIds.Select(id => new Collection
        {
            Code = null,
            CreatedBy = null,
            ModifiedBy = null,
            Id = id
        }).ToList();

        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);
        entryValidationService.ValidateRelatedCollections(Arg.Any<IEntryModification>()).Returns(validatedCollections);
        entryRepository.UpdateRelatedCollections(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateRelatedCollections(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.EqualTo(expectedDataWasChanged));
            AssertHasOriginalValues(updatedEntry);
            Assert.That(updatedEntry.RelatedCollections, Is.SameAs(validatedCollections));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Is<EntryUpdate>(arg =>
            arg.RelatedCollectionIds.SequenceEqual(collectionIds)));
        await entryValidationService.Received(1)
            .ValidateRelatedCollections(Arg.Is<EntryUpdate>(arg =>
                arg.RelatedCollectionIds.SequenceEqual(collectionIds)));
        entryRepository.Received(1).UpdateRelatedCollections(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateComment_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);
        var ids = new List<int> { 1 };
        var dto = new EntryCommentUpdate
        {
            Action = MultiEditAction.Add,
            Ids = ids,
            Comment = "Add comment"
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateComment(dto));
    }

    [Test]
    public async Task UpdateComment_ForDeletedEntry_ShouldThrowCanNotBeChangedException()
    {
        var ids = new List<int> { 1 };
        var dto = new EntryCommentUpdate
        {
            Action = MultiEditAction.Add,
            Ids = ids,
            Comment = "Add comment"
        };
        entryRepository.GetByIdsForUpdate(Arg.Is(ids)).Returns([new() { CreatedBy = null, ModifiedBy = null, Id = 1, Deleted = true }]);

        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.UpdateComment(dto));
    }

    [TestCaseSource(nameof(commentChangeCases))]
    public async Task UpdateComment_WithAddOrSet_ShouldCallServicesAndUpdateComment(
        MultiEditAction action,
        string comment,
        string expectedComment)
    {
        var ids = new List<int> { 1 };
        var dto = new EntryCommentUpdate
        {
            Action = action,
            Ids = ids,
            Comment = comment
        };

        var mappedEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Comment = expectedComment
        };

        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);
        entryRepository.UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateComment(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.True);
            AssertHasOriginalValuesAndNavigationsExceptComment(updatedEntry);
            Assert.That(updatedEntry.Comment, Is.EqualTo(expectedComment));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Is<EntryUpdate>(arg => string.Equals(arg.Comment, expectedComment, StringComparison.Ordinal)));
        entryRepository.Received(1).UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateComment_WithRemove_ShouldCallServices()
    {
        var ids = new List<int> { 1 };
        var dto = new EntryCommentUpdate
        {
            Action = MultiEditAction.Remove,
            Ids = ids,
            Comment = string.Empty
        };

        var mappedEntry = new Entry { CreatedBy = null, ModifiedBy = null };

        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);
        entryRepository.UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateComment(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.True);
            AssertHasOriginalValuesAndNavigationsExceptComment(updatedEntry);
            Assert.That(updatedEntry.Comment, Is.Null.Or.Empty);
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Is<EntryUpdate>(arg =>
            string.IsNullOrEmpty(arg.Comment)));
        entryRepository.Received(1).UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [TestCaseSource(nameof(commentWithoutChangeCases))]
    public async Task UpdateComment_RemoveOrSetWithoutChange_ShouldCallServicesAndReturnNoDataChange(
        MultiEditAction action,
        string existingComment,
        string comment,
        string expectedComment)
    {
        var ids = new List<int> { 1 };
        entry.Comment = existingComment;
        var dto = new EntryCommentUpdate
        {
            Comment = comment,
            Action = action,
            Ids = ids,
        };

        var mappedEntry = new Entry()
        {
            CreatedBy = null,
            ModifiedBy = null,
            Comment = existingComment
        };

        Entry updatedEntry = null;

        mapper.Map<Entry>(Arg.Any<EntryUpdate>()).Returns(mappedEntry);
        entryRepository.UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Do<Entry>(x => updatedEntry = x));

        var updateResult = await service.UpdateComment(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mappedEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(mappedEntry.Modified, Is.Not.EqualTo(default(DateTime)));
            Assert.That(updateResult.DataWasChanged, Is.False);
            AssertHasOriginalValues(updatedEntry);
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        mapper.Received(1).Map<Entry>(Arg.Is<EntryUpdate>(arg => string.Equals(arg.Comment, expectedComment, StringComparison.Ordinal)));
        entryRepository.Received(1).UpdateWithoutRelations(Arg.Any<Entry>(), Arg.Any<Entry>());
        await unitOfWork.Received(1).SaveChangesAsync();
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is(dto.Ids));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateConceptSystemPosition_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);

        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            ConceptSystemPositionId = 5
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateConceptSystemPosition(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateConceptSystemPosition_ForDeletedEntry_ShouldThrowCanNotBeChangedException()
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            ConceptSystemPositionId = 5
        };
        entryRepository.GetByIdsForUpdate(Arg.Is(ids)).Returns(new List<Entry>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, Deleted = true },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, Deleted = false }
        });
        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.UpdateConceptSystemPosition(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateConceptSystemPosition_WithAdd_ShouldThrowBusinessValidationException()
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Add,
            Ids = ids,
            ConceptSystemPositionId = 5
        };

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.UpdateConceptSystemPosition(dto));

        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCase(5, true)]
    [TestCase(1, false)]
    public async Task UpdateConceptSystemPosition_WithSet_ShouldCallServices(int conceptSystemPositionId, bool expectedDataWasChanged)
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            ConceptSystemPositionId = conceptSystemPositionId
        };
        List<int> updatedIndexIds = null;

        await entryRepository.GetByIdsForIndex(Arg.Do<IEnumerable<int>>(x =>
        {
            updatedIndexIds = x.ToList();
        }));
        var updateResult = await service.UpdateConceptSystemPosition(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entry1.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(entry1.Modified, Is.GreaterThan(DateTime.UtcNow.AddSeconds(-5)));
            Assert.That(entry1.ConceptSystemPositionId, Is.EqualTo(conceptSystemPositionId));
            Assert.That(entry2.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(entry2.Modified, Is.GreaterThan(DateTime.UtcNow.AddSeconds(-5)));
            Assert.That(entry2.ConceptSystemPositionId, Is.EqualTo(conceptSystemPositionId));
            Assert.That(updateResult.DataWasChanged, Is.EqualTo(expectedDataWasChanged));
            Assert.That(updatedIndexIds, Is.EqualTo(ids));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.Received(1).SaveChangesAsync();

        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateConceptSystemPosition_WithRemove_ShouldCallServices()
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Remove,
            Ids = ids,
            ConceptSystemPositionId = 5
        };

        List<int> updatedIndexIds = null;

        await entryRepository.GetByIdsForIndex(Arg.Do<IEnumerable<int>>(x =>
        {
            updatedIndexIds = x.ToList();
        }));

        var updateResult = await service.UpdateConceptSystemPosition(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entry1.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(entry1.Modified, Is.GreaterThan(DateTime.UtcNow.AddSeconds(-5)));
            Assert.That(entry1.ConceptSystemPositionId, Is.Null);
            Assert.That(entry2.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(entry2.Modified, Is.GreaterThan(DateTime.UtcNow.AddSeconds(-5)));
            Assert.That(entry2.ConceptSystemPositionId, Is.Null);
            Assert.That(updateResult.DataWasChanged, Is.True);
            Assert.That(updatedIndexIds, Is.EqualTo(ids));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.Received(1).SaveChangesAsync();

        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateConceptSystemPosition_WithLockInfos_ShouldCallServicesAndReturnLockInfos()
    {
        var dbEntry = CreateTestEntry(1);
        dbEntry.ConceptSystemPositionId = 1;
        var dbEntryLocked = CreateTestEntry(2);
        dbEntryLocked.ConceptSystemPositionId = 1;
        dbEntryLocked.Modified = new DateTime(2025, 2, 1);
        dbEntryLocked.Locked = DateTime.Now.AddHours(-1);

        entryRepository.GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(new List<int> { 1, 2 }))).Returns(new List<Entry> { dbEntry, dbEntryLocked });

        var ids = new List<int> { 1, 2 };
        var dto = new EntryConceptSystemPositionUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            ConceptSystemPositionId = 5
        };

        List<int> updatedIndexIds = null;

        await entryRepository.GetByIdsForIndex(Arg.Do<IEnumerable<int>>(x =>
        {
            updatedIndexIds = x.ToList();
        }));

        var updateResult = await service.UpdateConceptSystemPosition(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dbEntry.ModifiedBy, Is.EqualTo(TestEmail));
            Assert.That(dbEntry.Modified, Is.GreaterThan(DateTime.UtcNow.AddSeconds(-5)));
            Assert.That(dbEntry.ConceptSystemPositionId, Is.EqualTo(5));
            Assert.That(dbEntryLocked.ModifiedBy, Is.Not.EqualTo(TestEmail));
            Assert.That(dbEntryLocked.Modified, Is.EqualTo(new DateTime(2025, 2, 1)));
            Assert.That(dbEntryLocked.ConceptSystemPositionId, Is.EqualTo(1));
            Assert.That(updatedIndexIds, Is.EqualTo([1]));

            Assert.That(updateResult.DataWasChanged, Is.True);
            Assert.That(updateResult.LockInfos.ToList(), Has.Count.EqualTo(1));
        }

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.Received(1).SaveChangesAsync();
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateSource_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);

        var ids = new List<int> { 1, 2 };
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            UpdateValue = "newsource",
            TargetFields = [EntrySearchAndReplaceUpdate.TerminusSource, EntrySearchAndReplaceUpdate.DefinitionSource],
            LanguageIds = [1]
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateSource(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task UpdateSource_ForDeletedEntry_ShouldThrowCanNotBeChangedException()
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            UpdateValue = "newsource",
            TargetFields = [EntrySearchAndReplaceUpdate.TerminusSource, EntrySearchAndReplaceUpdate.DefinitionSource],
            LanguageIds = [1]
        };
        entryRepository.GetByIdsForUpdate(Arg.Is(ids)).Returns(new List<Entry>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, Deleted = true },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, Deleted = false }
        });
        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.UpdateSource(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCaseSource(nameof(updateSourceInvalidRequestCases))]
    public async Task UpdateSource_WithInvalidRequest_ShouldThrowBusinessValidationException(MultiEditAction action, string updateValue)
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntrySourceUpdate
        {
            Action = action,
            Ids = ids,
            UpdateValue = updateValue,
            TargetFields = [EntrySearchAndReplaceUpdate.TerminusSource, EntrySearchAndReplaceUpdate.DefinitionSource],
            LanguageIds = [1]
        };

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.UpdateSource(dto));

        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCase(EntrySearchAndReplaceUpdate.Abbreviation)]
    [TestCase(EntrySearchAndReplaceUpdate.Context)]
    [TestCase(EntrySearchAndReplaceUpdate.Definition)]
    [TestCase(EntrySearchAndReplaceUpdate.Name)]
    [TestCase(EntrySearchAndReplaceUpdate.Note)]
    [TestCase(EntrySearchAndReplaceUpdate.Phraseology)]
    [TestCase(EntrySearchAndReplaceUpdate.Terminus)]
    public async Task UpdateSource_WithInvalidSourceField_ShouldThrowBusinessValidationException(string sourceField)
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = ids,
            UpdateValue = "newSource",
            TargetFields = [sourceField, EntrySearchAndReplaceUpdate.TerminusSource],
            LanguageIds = [1]
        };

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.UpdateSource(dto));

        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCaseSource(nameof(setTerminusSourceCases))]
    public async Task UpdateSource_SetTerminusSource_ShouldUpdateSource(int[] languageIds, int[] expectedChangedEntryIds)
    {
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = [1, 2, 3],
            UpdateValue = "newTerminusSource",
            TargetFields = [EntrySearchAndReplaceUpdate.TerminusSource],
            LanguageIds = languageIds
        };

        var result = await UpdateSourceOfEntries(dto);
        var updatedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        Assert.That(updatedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, expectedChangedEntryIds);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.Empty);
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == dto.UpdateValue));
        }

        await AssertSourceUpdateCalls(dto, expectedChangedEntryIds);
    }

    [Test]
    public async Task UpdateSource_SetAllSources_ShouldUpdateAllSources()
    {
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = [1, 2, 3],
            UpdateValue = "newSource",
            TargetFields = allSourceFields,
            LanguageIds = [1, 2, 3]
        };

        var result = await UpdateSourceOfEntries(dto);
        var updatedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        Assert.That(updatedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, [1, 2, 3]);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.Empty);
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.MetadataSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.NoteSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.NameSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.PhraseologySource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.AbbreviationSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.ContextSource == dto.UpdateValue));
        }

        await AssertSourceUpdateCalls(dto, [1, 2, 3]);
    }

    [TestCaseSource(nameof(addSourceWhenAllDestinationValuesAreFilledCases))]
    public async Task UpdateSource_AddSourceWhenAllDestinationValuesAreFilled_ShouldNotUpdateSource(
        int[] ids,
        string[] targetFields,
        int[] languageIds)
    {
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Add,
            Ids = ids,
            UpdateValue = "newSource",
            TargetFields = targetFields,
            LanguageIds = languageIds
        };

        var result = await UpdateSourceOfEntries(dto);
        var unchangedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        Assert.That(unchangedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, []);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo(ids));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == "DefinitionSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.NoteSource == "NoteSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.ContextSource == "ContextSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.AbbreviationSource == "AbbreviationSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == "TerminusSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.NameSource == "NameSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.MetadataSource == "MetadataSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.PhraseologySource == "PhraseologySource " + t.LanguageId));
        }

        await AssertSourceUpdateCalls(dto, []);
    }

    [Test]
    public async Task UpdateSource_AddSource_ShouldUpdateEmptyValuesOnly()
    {
        const int expectedChangedEntryId = 3;
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Add,
            Ids = [1, 2, expectedChangedEntryId],
            UpdateValue = "newSource",
            TargetFields = [EntrySearchAndReplaceUpdate.MetadataSource, EntrySearchAndReplaceUpdate.PhraseologySource],
            LanguageIds = [1]
        };

        var result = await UpdateSourceOfEntries(dto);
        var updatedTranslations = SelectSourceUpdateTranslations([expectedChangedEntryId], dto.LanguageIds);
        var unchangedTranslations = SelectSourceUpdateTranslations(dto.Ids.Where(id => id != expectedChangedEntryId), dto.LanguageIds);
        Assert.That(updatedTranslations, Is.Not.Empty);
        Assert.That(unchangedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, [expectedChangedEntryId]);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo([1, 2]));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.MetadataSource == dto.UpdateValue));
            Assert.That(updatedTranslations, Has.All.Matches<EntryLanguage>(t => t.PhraseologySource == dto.UpdateValue));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.MetadataSource == "MetadataSource " + t.LanguageId));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => t.PhraseologySource == "PhraseologySource " + t.LanguageId));
        }

        await AssertSourceUpdateCalls(dto, [expectedChangedEntryId]);
    }

    [Test]
    public async Task UpdateSource_AddSourceWhenThereAreSomeNonEmptyDestinationValues_ShouldIgnoreNonEmptyFields()
    {
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Add,
            Ids = [3],
            UpdateValue = "newSource",
            TargetFields = [EntrySearchAndReplaceUpdate.MetadataSource, EntrySearchAndReplaceUpdate.DefinitionSource],
            LanguageIds = [1]
        };

        var result = await UpdateSourceOfEntries(dto);
        var selectedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        Assert.That(selectedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, [3]);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo([3]));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.MetadataSource == dto.UpdateValue));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == "DefinitionSource " + t.LanguageId));
        }

        await AssertSourceUpdateCalls(dto, [3]);
    }

    [Test]
    public async Task UpdateSource_AddSourceWhenAllBaseFieldsAreMissing_ShouldDoNothing()
    {
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Add,
            Ids = [4],
            UpdateValue = "newSource",
            TargetFields = [EntrySearchAndReplaceUpdate.AbbreviationSource],
            LanguageIds = [1, 2]
        };

        var result = await UpdateSourceOfEntries(dto);
        var unchangedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        Assert.That(unchangedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, []);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo([4]));
            Assert.That(unchangedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.AbbreviationSource)));
        }

        await AssertSourceUpdateCalls(dto, []);
    }

    [Test]
    public async Task UpdateSource_SetSourceWhenSomeBaseFieldsAreMissing_ShouldUpdateOnlySourcesWithBaseField()
    {
        const int expectedChangedEntryId = 4;
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = [expectedChangedEntryId],
            UpdateValue = "newSource",
            TargetFields = [EntrySearchAndReplaceUpdate.TerminusSource, EntrySearchAndReplaceUpdate.AbbreviationSource],
            LanguageIds = [1]
        };

        var result = await UpdateSourceOfEntries(dto);
        var entryTranslations = entriesForSourceUpdate.Single(e => e.Id == expectedChangedEntryId).Translations.ToList();
        var selectedTranslations = SelectSourceUpdateTranslations(dto.Ids, dto.LanguageIds);
        var otherLanguageTranslations = entryTranslations.Where(t => !dto.LanguageIds.Contains(t.LanguageId)).ToList();
        Assert.That(selectedTranslations, Is.Not.Empty);
        Assert.That(otherLanguageTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, [expectedChangedEntryId]);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo([expectedChangedEntryId]));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == dto.UpdateValue));
            Assert.That(otherLanguageTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.TerminusSource)));
            Assert.That(entryTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.AbbreviationSource)));
        }

        await AssertSourceUpdateCalls(dto, [expectedChangedEntryId]);
    }

    [TestCase(EntrySearchAndReplaceUpdate.AbbreviationSource)]
    [TestCase(EntrySearchAndReplaceUpdate.ContextSource)]
    [TestCase(EntrySearchAndReplaceUpdate.DefinitionSource)]
    [TestCase(EntrySearchAndReplaceUpdate.NameSource)]
    [TestCase(EntrySearchAndReplaceUpdate.NoteSource)]
    [TestCase(EntrySearchAndReplaceUpdate.PhraseologySource)]
    public async Task UpdateSource_SetSourceWhenSomeBaseFieldsAreMissing_ShouldIgnoreSourcesWithoutBaseField(string searchField)
    {
        const int expectedChangedEntryId = 3;
        var dto = new EntrySourceUpdate
        {
            Action = MultiEditAction.Set,
            Ids = [expectedChangedEntryId, 4],
            UpdateValue = "newSource",
            TargetFields = [searchField],
            LanguageIds = [1, 2]
        };

        var result = await UpdateSourceOfEntries(dto);

        using (Assert.EnterMultipleScope())
        {
            AssertSourceUpdateResult(result, [expectedChangedEntryId]);
            Assert.That(result.NotFullyUpdatedEntryIds, Is.EqualTo([4]));
        }

        await AssertSourceUpdateCalls(dto, [expectedChangedEntryId]);
    }

    [Test]
    public async Task MoveContent_ForEntryWithoutPermission_ShouldThrowForbiddenException()
    {
        authorizationService.CanEdit(Arg.Is<Entry>(y => y.Id == 1)).Returns(false);

        var ids = new List<int> { 1, 2 };
        var dto = new EntryContentMove
        {
            LanguageIds = [1],
            Ids = ids,
            SourceField = "note",
            DestinationField = "terminus",
            ForAllSynonyms = true
        };

        await Assert.ThrowsAsync<ForbiddenException>(() => service.MoveContent(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task MoveContent_ForDeletedEntry_ShouldThrowCanNotBeChangedException()
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryContentMove
        {
            LanguageIds = [1],
            Ids = ids,
            SourceField = "note",
            DestinationField = "terminus",
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Is(ids)).Returns(new List<Entry>
        {
            new() { CreatedBy = null, ModifiedBy = null, Id = 1, Deleted = true },
            new() { CreatedBy = null, ModifiedBy = null, Id = 2, Deleted = false }
        });
        await Assert.ThrowsAsync<CanNotBeChangedException>(() => service.MoveContent(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCaseSource(nameof(moveContentInvalidRequestCases))]
    public async Task MoveContent_WithInvalidRequest_ShouldThrowBusinessValidationExceptionWithoutLoadingEntries(
        int[] languageIds,
        string sourceField,
        string destinationField)
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryContentMove
        {
            LanguageIds = languageIds,
            Ids = ids,
            SourceField = sourceField,
            DestinationField = destinationField,
            ForAllSynonyms = true
        };

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.MoveContent(dto));

        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForUpdate(Arg.Any<IEnumerable<int>>());
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [TestCase("terminuss", "note")]
    [TestCase("terminus", "notes")]
    public async Task MoveContent_WithUnknownField_ShouldThrowBusinessValidationException(string sourceField, string destinationField)
    {
        var ids = new List<int> { 1, 2 };
        var dto = new EntryContentMove
        {
            LanguageIds = [1],
            Ids = ids,
            SourceField = sourceField,
            DestinationField = destinationField,
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForContentMove);

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.MoveContent(dto));

        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<List<int>>(arg => arg.SequenceEqual(ids)));
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync();
        await entryRepository.DidNotReceiveWithAnyArgs().GetByIdsForIndex(Arg.Any<IEnumerable<int>>());
        await searchQueueClient.DidNotReceiveWithAnyArgs().QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.DidNotReceiveWithAnyArgs().UpdateLastAction(TestEmail);
    }

    [Test]
    public async Task MoveContent_MoveAllValues_ShouldUpdateAllValues()
    {
        var dto = new EntryContentMove
        {
            Ids = [1, 2, 3],
            SourceField = EntrySearchAndReplaceUpdate.Context,
            DestinationField = EntrySearchAndReplaceUpdate.Phraseology,
            LanguageIds = [1, 2, 3],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForContentMove.Take(3));
        var result = await service.MoveContent(dto);
        var movedTranslations = SelectTranslations(entriesForContentMove.Take(3), dto.LanguageIds);
        Assert.That(movedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.True);
            Assert.That(result.NonAffectedEntryIds, Is.Empty);
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.ContextSource)));
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => t.PhraseologySource == "ContextSource " + t.LanguageId));
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Context)));
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => t.Phraseology == "Context " + t.LanguageId));
        }
    }

    [Test]
    public async Task MoveContent_MoveAllWithLockedEntries_ShouldUpdateAllNonLockedEntries()
    {
        var dbEntryLocked = CreateTestEntry(44);
        dbEntryLocked.Modified = new DateTime(2025, 2, 1);
        dbEntryLocked.Locked = DateTime.Now.AddHours(-1);

        var dto = new EntryContentMove
        {
            Ids = [1, 2, 3],
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Definition,
            LanguageIds = [1, 2, 3],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForContentMove.Take(3).Concat([dbEntryLocked]));
        var result = await service.MoveContent(dto);
        var movedTranslations = SelectTranslations(entriesForContentMove.Take(2), dto.LanguageIds);
        Assert.That(movedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.True);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([3]));
            Assert.That(result.LockInfos.ToList(), Has.Count.EqualTo(1));
            AssertTerminusMovedToDefinition(movedTranslations);
        }
    }

    [Test]
    public async Task MoveContent_MoveAllButOnlyForOneLanguage_ShouldNotUpdateOtherLanguages()
    {
        var dto = new EntryContentMove
        {
            Ids = [1, 2, 3],
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Definition,
            LanguageIds = [1],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForContentMove.Take(3));
        var result = await service.MoveContent(dto);
        var affectedEntries = entriesForContentMove.Take(2).ToList();
        var movedTranslations = SelectTranslations(affectedEntries, dto.LanguageIds);
        var otherLanguageTranslations = affectedEntries
            .SelectMany(e => e.Translations)
            .Where(t => !dto.LanguageIds.Contains(t.LanguageId))
            .ToList();
        Assert.That(movedTranslations, Is.Not.Empty);
        Assert.That(otherLanguageTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.True);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([3]));
            AssertTerminusMovedToDefinition(movedTranslations);
            Assert.That(otherLanguageTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == "TerminusSource " + t.LanguageId));
            Assert.That(otherLanguageTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.DefinitionSource)));
            Assert.That(otherLanguageTranslations, Has.All.Matches<EntryLanguage>(t => t.Terminus == "Terminus " + t.LanguageId));
            Assert.That(otherLanguageTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Definition)));
        }
    }

    [TestCaseSource(nameof(moveContentPrerequisiteNotMetCases))]
    public async Task MoveContent_PrerequisiteNotMet_ShouldNotUpdateEntry(int entryId, string sourceField, string destinationField)
    {
        var databaseEntry = entriesForContentMove.Single(e => e.Id == entryId);
        var dto = new EntryContentMove
        {
            Ids = [entryId],
            SourceField = sourceField,
            DestinationField = destinationField,
            LanguageIds = [1],
            ForAllSynonyms = true
        };
        var relevantTranslations = databaseEntry.Translations.Where(t => dto.LanguageIds.Contains(t.LanguageId)).ToList();
        var originalTextFields = relevantTranslations.Select(GetTextFields).ToList();
        Assert.That(relevantTranslations, Is.Not.Empty);
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns([databaseEntry]);

        var result = await service.MoveContent(dto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.False);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([entryId]));
            Assert.That(relevantTranslations.Select(GetTextFields), Is.EqualTo(originalTextFields));
        }
    }

    [Test]
    public async Task MoveContent_EmptySourceValueExists_ShouldNotUpdateEntries()
    {
        var dto = new EntryContentMove
        {
            Ids = [1],
            SourceField = EntrySearchAndReplaceUpdate.Name,
            DestinationField = EntrySearchAndReplaceUpdate.Phraseology,
            LanguageIds = [1],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForContentMove.Take(1));
        var result = await service.MoveContent(dto);
        var selectedTranslations = SelectTranslations(entriesForContentMove.Take(1), dto.LanguageIds);
        var (firstSynonyms, otherSynonyms) = SplitFirstSynonyms(selectedTranslations);
        Assert.That(firstSynonyms, Is.Not.Empty);
        Assert.That(otherSynonyms, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.False);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([1]));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Phraseology)));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.PhraseologySource)));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Name)));
            Assert.That(firstSynonyms, Has.All.Matches<EntryLanguage>(t => t.Name == "Name " + t.LanguageId));
        }
    }

    [TestCaseSource(nameof(moveOnlyFirstSynonymCases))]
    public async Task MoveContent_MoveOnlyFirstSynonym_ShouldMoveFirstSynonymsOnly(
        int[] entryIds,
        int[] languageIds,
        bool otherSynonymsHaveDefinition)
    {
        var affectedEntries = entriesForContentMove.Where(e => entryIds.Contains(e.Id)).ToList();
        var dto = new EntryContentMove
        {
            Ids = entryIds,
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Definition,
            LanguageIds = languageIds,
            ForAllSynonyms = false
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(affectedEntries);
        var result = await service.MoveContent(dto);
        var (firstSynonyms, otherSynonyms) = SplitFirstSynonyms(SelectTranslations(affectedEntries, languageIds));
        Assert.That(firstSynonyms, Is.Not.Empty);
        Assert.That(otherSynonyms, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.True);
            Assert.That(result.NonAffectedEntryIds, Is.Empty);
            AssertTerminusMovedToDefinition(firstSynonyms);
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == "TerminusSource " + t.LanguageId));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == "DefinitionSource " + t.LanguageId));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => t.Terminus == "Terminus " + t.LanguageId));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => otherSynonymsHaveDefinition
                ? t.Definition == "Definition " + t.LanguageId
                : string.IsNullOrEmpty(t.Definition)));
        }
    }

    [Test]
    public async Task MoveContent_MoveFieldWhenNotSupportedForMandatoryFields_ShouldNotChangeData()
    {
        var dto = new EntryContentMove
        {
            Ids = [4],
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Definition,
            LanguageIds = [1],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns([entriesForContentMove[3]]);
        var result = await service.MoveContent(dto);
        var selectedTranslations = SelectTranslations([entriesForContentMove[3]], dto.LanguageIds);
        Assert.That(selectedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.False);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([4]));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.Terminus == "Terminus " + t.LanguageId));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == "TerminusSource " + t.LanguageId));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.DefinitionSource)));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Definition)));
        }
    }

    [Test]
    public async Task MoveContent_MoveFieldWhenSupportedForMandatoryFields_ShouldChangeData()
    {
        var dto = new EntryContentMove
        {
            Ids = [4],
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Name,
            LanguageIds = [2],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns([entriesForContentMove[3]]);
        var result = await service.MoveContent(dto);
        var movedTranslations = SelectTranslations([entriesForContentMove[3]], dto.LanguageIds);
        Assert.That(movedTranslations, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.True);
            Assert.That(result.NonAffectedEntryIds, Is.Empty);
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.TerminusSource)));
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => t.NameSource == "TerminusSource " + t.LanguageId));
            Assert.That(movedTranslations, Has.All.Matches<EntryLanguage>(t => t.Name == "Terminus " + t.LanguageId));
        }
    }

    [Test]
    public async Task MoveContent_MoveAllButOneFieldIsNotEmpty_ShouldNotChangeData()
    {
        var dto = new EntryContentMove
        {
            Ids = [3],
            SourceField = EntrySearchAndReplaceUpdate.Terminus,
            DestinationField = EntrySearchAndReplaceUpdate.Definition,
            LanguageIds = [1],
            ForAllSynonyms = true
        };
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns([entriesForContentMove[2]]);
        var result = await service.MoveContent(dto);
        var selectedTranslations = SelectTranslations([entriesForContentMove[2]], dto.LanguageIds);
        var (firstSynonyms, otherSynonyms) = SplitFirstSynonyms(selectedTranslations);
        Assert.That(firstSynonyms, Is.Not.Empty);
        Assert.That(otherSynonyms, Is.Not.Empty);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.DataWasChanged, Is.False);
            Assert.That(result.NonAffectedEntryIds, Is.EqualTo([3]));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.Terminus == "Terminus " + t.LanguageId));
            Assert.That(selectedTranslations, Has.All.Matches<EntryLanguage>(t => t.TerminusSource == "TerminusSource " + t.LanguageId));
            Assert.That(firstSynonyms, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.DefinitionSource)));
            Assert.That(firstSynonyms, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Definition)));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == "DefinitionSource " + t.LanguageId));
            Assert.That(otherSynonyms, Has.All.Matches<EntryLanguage>(t => t.Definition == "Definition " + t.LanguageId));
        }
    }

    private Task<EntrySourceUpdateResult> UpdateSourceOfEntries(EntrySourceUpdate dto)
    {
        entryRepository.GetByIdsForUpdate(Arg.Any<IEnumerable<int>>()).Returns(entriesForSourceUpdate.Where(y => dto.Ids.Contains(y.Id)));
        return service.UpdateSource(dto);
    }

    private List<EntryLanguage> SelectSourceUpdateTranslations(IEnumerable<int> entryIds, IEnumerable<int> languageIds) =>
        SelectTranslations(entriesForSourceUpdate.Where(e => entryIds.Contains(e.Id)), languageIds);

    private void AssertSourceUpdateResult(EntrySourceUpdateResult result, IEnumerable<int> expectedChangedEntryIds)
    {
        Assert.That(result.DataWasChanged, Is.EqualTo(expectedChangedEntryIds.Any()));
        Assert.That(entriesForSourceUpdate.Where(e => e.ModifiedBy == TestEmail).Select(e => e.Id), Is.EquivalentTo(expectedChangedEntryIds));
    }

    private async Task AssertSourceUpdateCalls(EntrySourceUpdate dto, IEnumerable<int> expectedChangedEntryIds)
    {
        await entryRepository.Received(1).GetByIdsForUpdate(Arg.Is<IEnumerable<int>>(arg => arg.SequenceEqual(dto.Ids)));
        await entryRepository.Received(1).GetByIdsForIndex(Arg.Is<IEnumerable<int>>(arg => arg.SequenceEqual(expectedChangedEntryIds)));
        await searchQueueClient.Received(1).QueueIndexUpdate(Arg.Any<IEnumerable<IndexEntry>>());
        await userAccountService.Received(1).UpdateLastAction(TestEmail);
        identityService.Received(1).GetCurrentEmail();
        await unitOfWork.Received().SaveChangesAsync();
    }

    private static IEnumerable<TestCaseData> WithAffectedRows(string name, params object[] arguments) =>
        affectedRowCounts.Select(rows =>
            new TestCaseData(args: [.. arguments, rows.AffectedRows, rows.ExpectedDataWasChanged]).SetArgDisplayNames(name, rows.Name));

    private static TestCaseData HeaderUpdateCase(string name, Action<EntryHeaderUpdate> removeField) =>
        new TestCaseData(removeField).SetArgDisplayNames(name);

    private static List<EntryLanguage> SelectTranslations(IEnumerable<Entry> entries, IEnumerable<int> languageIds)
    {
        var languageIdSet = languageIds.ToHashSet();
        return entries.SelectMany(e => e.Translations).Where(t => languageIdSet.Contains(t.LanguageId)).ToList();
    }

    private static (List<EntryLanguage> FirstSynonyms, List<EntryLanguage> OtherSynonyms) SplitFirstSynonyms(List<EntryLanguage> translations) =>
        (translations.Where(t => t.Sequence == 1).ToList(), translations.Where(t => t.Sequence != 1).ToList());

    private static void AssertTerminusMovedToDefinition(List<EntryLanguage> translations)
    {
        Assert.That(translations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.TerminusSource)));
        Assert.That(translations, Has.All.Matches<EntryLanguage>(t => t.DefinitionSource == "TerminusSource " + t.LanguageId));
        Assert.That(translations, Has.All.Matches<EntryLanguage>(t => string.IsNullOrEmpty(t.Terminus)));
        Assert.That(translations, Has.All.Matches<EntryLanguage>(t => t.Definition == "Terminus " + t.LanguageId));
    }

    private static string[] GetTextFields(EntryLanguage translation) =>
    [
        translation.Terminus,
        translation.TerminusSource,
        translation.Abbreviation,
        translation.AbbreviationSource,
        translation.Name,
        translation.NameSource,
        translation.Context,
        translation.ContextSource,
        translation.Definition,
        translation.DefinitionSource,
        translation.Note,
        translation.NoteSource,
        translation.Metadata,
        translation.MetadataSource,
        translation.Phraseology,
        translation.PhraseologySource
    ];

    private void AssertHasOriginalValues(Entry actual)
    {
        AssertHasOriginalNonHeaderValues(actual);
        AssertHasOriginalHeaderValues(actual);
    }

    private void AssertHasOriginalValuesAndNavigationsExceptComment(Entry actual)
    {
        AssertHasOriginalNonHeaderValuesExceptComment(actual);
        AssertHasOriginalHeaderValues(actual);
        Assert.That(actual.Office.Id, Is.EqualTo(entry.Office.Id));
        Assert.That(actual.Collection.Id, Is.EqualTo(entry.Collection.Id));
    }

    private void AssertHasOriginalNonHeaderValues(Entry actual)
    {
        AssertHasOriginalNonHeaderValuesExceptComment(actual);
        Assert.That(actual.Comment, Is.EqualTo(entry.Comment));
    }

    private void AssertHasOriginalNonHeaderValuesExceptComment(Entry actual)
    {
        Assert.That(actual.ConcurrencyToken, Is.EqualTo(entry.ConcurrencyToken));
        Assert.That(actual.Identification, Is.EqualTo(entry.Identification));
        Assert.That(actual.AdminInfo, Is.EqualTo(entry.AdminInfo));
        Assert.That(actual.Deleted, Is.EqualTo(entry.Deleted));
        Assert.That(actual.ConceptSystemPosition.Id, Is.EqualTo(entry.ConceptSystemPosition.Id));
        Assert.That(actual.ConceptSystemPositionId, Is.EqualTo(entry.ConceptSystemPositionId));
    }

    private void AssertHasOriginalHeaderValues(Entry actual)
    {
        Assert.That(actual.Status, Is.EqualTo(entry.Status));
        Assert.That(actual.Reliability, Is.EqualTo(entry.Reliability));
        Assert.That(actual.CollectionId, Is.EqualTo(entry.CollectionId));
        Assert.That(actual.OfficeId, Is.EqualTo(entry.OfficeId));
    }

    private void AssertMappedHeaderFields(EntryUpdate actual)
    {
        Assert.That(actual.Id, Is.EqualTo(entryHeaderUpdate.Ids[0]));
        Assert.That(actual.OfficeId, Is.EqualTo(entryHeaderUpdate.OfficeId));
        Assert.That(actual.CollectionId, Is.EqualTo(entryHeaderUpdate.CollectionId));
        Assert.That(actual.Reliability, Is.EqualTo(entryHeaderUpdate.Reliability));
        Assert.That(actual.Status, Is.EqualTo(entryHeaderUpdate.Status));
        Assert.That(actual.SubjectIds, Is.SameAs(entryHeaderUpdate.SubjectIds));
        Assert.That(actual.DomainIds, Is.SameAs(entryHeaderUpdate.DomainIds));
    }

    private static Entry CreateTestEntry(int id = 1)
    {
        return new Entry
        {
            CreatedBy = null,
            Id = id,
            OfficeId = 1,
            CollectionId = 1,
            ConceptSystemPositionId = 1,
            ModifiedBy = "evil@kanevil.com",
            Translations = new List<EntryLanguage>
            {
                new()
                {
                    Id = 1,
                    Sequence = 1,
                    LanguageId = 1,
                    Language = new Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = null,
                        SortIndex = 1
                    }
                },
                new()
                {
                    Id = 1,
                    Sequence = 1,
                    LanguageId = 2,
                    Language = new Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = null,
                        SortIndex = 1
                    }
                },
                new()
                {
                    Id = 1,
                    Sequence = 1,
                    LanguageId = 3,
                    Language = new Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = null,
                        SortIndex = 1
                    }
                },
                new()
                {
                    Id = 1,
                    Sequence = 1,
                    LanguageId = 4,
                    Language = new Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = null,
                        SortIndex = 1
                    }
                },
            },
            Collection = new Collection
            {
                Code = null,
                CreatedBy = null,
                ModifiedBy = null,
                Translations = new List<CollectionTranslation>
                {
                    new() { LanguageId = 1 },
                    new() { LanguageId = 2 },
                    new() { LanguageId = 3 },
                    new() { LanguageId = 4 }
                }
            },
            Office = new Office { CreatedBy = null, ModifiedBy = null, Code = null },
            ConceptSystemPosition = new ConceptSystemPosition(),
            RelatedCollections = new List<Collection>
            {
                new() { Code = null, CreatedBy = null, ModifiedBy = null, Id = 1 },
                new() { Code = null, CreatedBy = null, ModifiedBy = null, Id = 2 }
            },
            LenochClassifications = new List<LenochClassification>
            {
                new() { CreatedBy = null, ModifiedBy = null, Code = null, Id = 1 },
                new() { CreatedBy = null, ModifiedBy = null, Code = null, Id = 2 }
            },
            Glossaries = new List<Glossary>
            {
                new() { CreatedBy = null, ModifiedBy = null, Code = null, Id = 1 }
            },
            AdminInfo = "info",
            AdminInfos = new List<AdminInfo>
            {
                new() { Code = null, CreatedBy = null, ModifiedBy = null, Id = 1 },
                new() { Code = null, CreatedBy = null, ModifiedBy = null, Id = 2 }
            },
            Comment = "comment",
            ConcurrencyToken = 123,
            Identification = 1,
            Reliability = Domain.Models.Reliability.Verified,
            Status = Domain.Models.Status.Validated,
            Picture = new Picture(),
            Subjects = new List<Subject>
            {
                new() { CreatedBy = null, ModifiedBy = null, Id = 1 }
            },
            Domains = new List<Domain.Models.Domain>
            {
                new() { CreatedBy = null, ModifiedBy = null, Id = 11 }
            },
        };
    }
}
