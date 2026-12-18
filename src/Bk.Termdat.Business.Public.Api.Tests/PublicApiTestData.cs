using System.Collections.Generic;
using System.Linq;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Public.Api.Resource.Models;

namespace Bk.Termdat.Business.Public.Api.Tests;

internal static class PublicApiTestData
{
    public static Entry CreateEntry(int seed = 1)
    {
        var subjectId = (seed * 100) + 1;
        var domainId = (seed * 100) + 10;

        var entry = new Entry
        {
            Id = seed,
            Status = Status.Validated,
            Reliability = Reliability.Approved,
            OfficeId = (seed * 10) + 1,
            CollectionId = (seed * 10) + 2,
            Comment = $"Comment{seed}",
            CreatedBy = $"creator{seed}",
            ModifiedBy = $"modifier{seed}",
            Office = new Office
            {
                Id = (seed * 10) + 1,
                Code = $"OFF{seed}",
                CreatedBy = $"creator{seed}",
                ModifiedBy = $"modifier{seed}",
                Translations =
                [
                    new OfficeTranslation { LanguageId = 1, Name = $"Office{seed}-1" },
                    new OfficeTranslation { LanguageId = 2, Name = $"Office{seed}-2" },
                ],
            },
            Collection = new Collection
            {
                Id = (seed * 10) + 2,
                Code = $"COL{seed}",
                ActiveApi = true,
                CreatedBy = $"creator{seed}",
                ModifiedBy = $"modifier{seed}",
                Translations =
                [
                    new CollectionTranslation { LanguageId = 1, Name = $"Collection{seed}-1" },
                    new CollectionTranslation { LanguageId = 2, Name = $"Collection{seed}-2" },
                ],
                Classification = new Classification
                {
                    Id = (seed * 10) + 3,
                    Code = $"CLS{seed}",
                    CreatedBy = $"creator{seed}",
                    ModifiedBy = $"modifier{seed}",
                    Translations =
                    [
                        new ClassificationTranslation { LanguageId = 1, Name = $"Classification{seed}-1" },
                        new ClassificationTranslation { LanguageId = 2, Name = $"Classification{seed}-2" },
                    ],
                },
            },
            Subjects =
            [
                new Subject
                {
                    Id = subjectId,
                    CreatedBy = $"creator{seed}",
                    ModifiedBy = $"modifier{seed}",
                    Translations =
                    [
                        new SubjectTranslation { LanguageId = 1, Name = $"Subject{seed}-1" },
                        new SubjectTranslation { LanguageId = 2, Name = $"Subject{seed}-2" },
                    ],
                },
            ],
            Domains =
            [
                new Domain.Models.Domain
                {
                    Id = domainId,
                    SubjectId = subjectId,
                    CreatedBy = $"creator{seed}",
                    ModifiedBy = $"modifier{seed}",
                    Translations =
                    [
                        new DomainTranslation { LanguageId = 1, Name = $"Domain{seed}-1" },
                        new DomainTranslation { LanguageId = 2, Name = $"Domain{seed}-2" },
                    ],
                },
            ],
            Translations = Enumerable.Range(1, 3).Select(i => new EntryLanguage
            {
                Id = (seed * 100) + i,
                EntryId = seed,
                Sequence = i,
                LanguageId = i,
                Language = new Language
                {
                    Id = i,
                    IsoCode = $"l{i}",
                    CreatedBy = $"creator{seed}",
                    ModifiedBy = $"modifier{seed}",
                },
                Terminus = $"Terminus{seed}-{i}",
                TerminusSource = $"TerminusSource{seed}-{i}",
                Name = $"Name{seed}-{i}",
                NameSource = $"NameSource{seed}-{i}",
                Abbreviation = $"Abbreviation{seed}-{i}",
                AbbreviationSource = $"AbbreviationSource{seed}-{i}",
                Phraseology = $"Phraseology{seed}-{i}",
                PhraseologySource = $"PhraseologySource{seed}-{i}",
                Definition = $"Definition{seed}-{i}",
                DefinitionSource = $"DefinitionSource{seed}-{i}",
                Note = $"Note{seed}-{i}",
                NoteSource = $"NoteSource{seed}-{i}",
                Context = $"Context{seed}-{i}",
                ContextSource = $"ContextSource{seed}-{i}",
                Country = $"Country{seed}-{i}",
                Metadata = $"Metadata{seed}-{i}",
                MetadataSource = $"MetadataSource{seed}-{i}",
            }).ToList(),
        };

        return entry;
    }

    public static List<Entry> CreateEntries(int count = 3)
    {
        return Enumerable.Range(1, count).Select(CreateEntry).ToList();
    }

    public static List<EntryDetail> CreateEntryDetails(int count = 3)
    {
        return Enumerable.Range(1, count).Select(seed => new EntryDetail
        {
            Id = seed,
            Url = $"https://example.test/{seed}",
            Status = new CodeAndText { Code = "1", Text = $"Status{seed}" },
            Reliability = new CodeAndText { Code = "4", Text = $"Reliability{seed}" },
            Office = new OfficeSummary { Id = seed, Code = $"OFF{seed}", Text = $"Office{seed}" },
            Collection = new CollectionSummary { Id = seed, Code = $"COL{seed}", Text = $"Collection{seed}" },
            LanguageDetails =
            [
                new EntryLanguageDetail
                {
                    Id = (seed * 10) + 1,
                    LanguageIsoCode = "de",
                    Sequence = 1,
                    Terminus = $"Terminus{seed}",
                    TerminusSource = $"TerminusSource{seed}",
                    Name = $"Name{seed}",
                    NameSource = $"NameSource{seed}",
                    Abbreviation = $"Abbreviation{seed}",
                    AbbreviationSource = $"AbbreviationSource{seed}",
                    Phraseology = $"Phraseology{seed}",
                    PhraseologySource = $"PhraseologySource{seed}",
                    Definition = $"Definition{seed}",
                    DefinitionSource = $"DefinitionSource{seed}",
                    Note = $"Note{seed}",
                    NoteSource = $"NoteSource{seed}",
                    Context = $"Context{seed}",
                    ContextSource = $"ContextSource{seed}",
                    Country = $"Country{seed}",
                    Metadata = $"Metadata{seed}",
                    MetadataSource = $"MetadataSource{seed}",
                },
            ],
        }).ToList();
    }
}
