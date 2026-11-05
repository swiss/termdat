using System;
using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryModificationDetail : IEntryDetail<EntryModificationLanguageDetail>
{
    public int Id { get; set; }
    public Status Status { get; set; }
    public Reliability Reliability { get; set; }
    public string Comment { get; set; } = null!;
    public int? Identification { get; set; }

    public OfficeSummary Office { get; set; } = null!;
    public CollectionSummary Collection { get; set; } = null!;
    public ConceptSystemPositionSummary ConceptSystemPosition { get; set; } = null!;
    public PictureDetail Picture { get; set; } = null!;

    public IList<EntryModificationLanguageDetail> LanguageDetails { get; set; } = null!;
    public IList<LenochClassificationSummary> LenochClassifications { get; set; } = null!;
    public IList<SubjectSummary> Subjects { get; set; } = null!;
    public IList<DomainSummary> Domains { get; set; } = null!;
    public IList<CollectionSummary> RelatedCollections { get; set; } = null!;
    public IList<GlossarySummary> Glossaries { get; set; } = null!;
    public IList<EntryReferenceDetail> References { get; set; } = null!;
    public IList<ExternalLinkDetail> ExternalLinks { get; set; } = null!;
    public IList<AdminInfoSummary> AdminInfos { get; set; } = null!;
    public IList<EntryExternalLinkSummary> ExternalLinkSummary { get; set; } = null!;

    public bool Deleted { get; set; }
    public uint ConcurrencyToken { get; set; }
    public bool CanEdit { get; set; }
    public bool CanEditCollection { get; set; }
    public bool CanDelete { get; set; }
    public bool CanRestore { get; set; }

    public DateTime? Locked { get; set; }
    public string LockedBy { get; set; } = null!;
}
