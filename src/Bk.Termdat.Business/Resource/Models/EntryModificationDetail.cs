using System;
using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryModificationDetail : IEntryDetail<EntryModificationLanguageDetail>
{
    public int Id { get; set; }
    public Status Status { get; set; }
    public Reliability Reliability { get; set; }
    public string? Comment { get; set; }
    public int? Identification { get; set; }

    public required OfficeSummary Office { get; set; }
    public required CollectionSummary Collection { get; set; }
    public ConceptSystemPositionSummary? ConceptSystemPosition { get; set; }
    public required PictureDetail Picture { get; set; }

    public required IList<EntryModificationLanguageDetail> LanguageDetails { get; set; }
    public required IList<LenochClassificationSummary> LenochClassifications { get; set; }
    public required IList<SubjectSummary> Subjects { get; set; }
    public required IList<DomainSummary> Domains { get; set; }
    public required IList<CollectionSummary> RelatedCollections { get; set; }
    public required IList<GlossarySummary> Glossaries { get; set; }
    public required IList<EntryReferenceDetail> References { get; set; }
    public required IList<ExternalLinkDetail> ExternalLinks { get; set; }
    public required IList<AdminInfoSummary> AdminInfos { get; set; }
    public required IList<EntryExternalLinkSummary> ExternalLinkSummary { get; set; }

    public bool Deleted { get; set; }
    public uint ConcurrencyToken { get; set; }
    public bool CanEdit { get; set; }
    public bool CanEditCollection { get; set; }
    public bool CanDelete { get; set; }
    public bool CanRestore { get; set; }

    public DateTime? Locked { get; set; }
    public string? LockedBy { get; set; }
}
