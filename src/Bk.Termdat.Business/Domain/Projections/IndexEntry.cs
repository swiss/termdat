using System;
using Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Domain.Projections;

public class IndexEntry
{
    public int EntryId { get; set; }
    public int OfficeId { get; set; }
    public int CollectionId { get; set; }
    public bool CollectionIsActive { get; set; }
    public int[] RelatedCollections { get; set; } = null!;
    public int[] LenochClassifications { get; set; } = null!;
    public int[] Glossaries { get; set; } = null!;
    public int[] References { get; set; } = null!;
    public int[] Subjects { get; set; } = null!;
    public int[] Domains { get; set; } = null!;
    public int[] AdminInfos { get; set; } = null!;
    public Status Status { get; set; }
    public Reliability Reliability { get; set; }

    public int LanguageId { get; set; }
    public int SequenceId { get; set; }
    public string Terminus { get; set; } = null!;
    public string TerminusSource { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string NameSource { get; set; } = null!;
    public string Abbreviation { get; set; } = null!;
    public string AbbreviationSource { get; set; } = null!;
    public string Phraseology { get; set; } = null!;
    public string PhraseologySource { get; set; } = null!;
    public string Definition { get; set; } = null!;
    public string DefinitionSource { get; set; } = null!;
    public string Note { get; set; } = null!;
    public string NoteSource { get; set; } = null!;
    public string Context { get; set; } = null!;
    public string ContextSource { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string Metadata { get; set; } = null!;
    public string MetadataSource { get; set; } = null!;
    public string Comment { get; set; } = null!;

    public string CreatedBy { get; set; } = null!;
    public DateTime Modified { get; set; }
    public string ModifiedBy { get; set; } = null!;
    public bool Deleted { get; set; }
    public int LanguageCount { get; set; }
}
