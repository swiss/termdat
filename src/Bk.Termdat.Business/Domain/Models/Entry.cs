using System;
using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class Entry : EntityChangeTracking, IMultiLingualEntity<EntryLanguage>
{
    public Status Status { get; set; }
    public Reliability Reliability { get; set; }
    public int? Identification { get; set; }
    public string? Comment { get; set; }
    public string? AdminInfo { get; set; }

    public bool Deleted { get; set; }

    public int OfficeId { get; set; }
    public int CollectionId { get; set; }
    public int? ConceptSystemPositionId { get; set; }

    public DateTime? Locked { get; set; }
    public string? LockedBy { get; set; }

    public Collection Collection { get; set; } = null!;
    public Office Office { get; set; } = null!;
    public Picture Picture { get; set; } = null!;
    public ConceptSystemPosition? ConceptSystemPosition { get; set; }
    public ICollection<Subject> Subjects { get; set; } = null!;
    public ICollection<Domain> Domains { get; set; } = null!;
    public ICollection<Collection> RelatedCollections { get; set; } = null!;
    public ICollection<LenochClassification> LenochClassifications { get; set; } = null!;
    public ICollection<Glossary> Glossaries { get; set; } = null!;
    public ICollection<EntryLanguage> Translations { get; set; } = null!;
    public ICollection<EntryReference> ReferencedByEntries { get; set; } = null!;
    public ICollection<EntryReference> References { get; set; } = null!;
    public ICollection<EntryExternalLink> ExternalLinks { get; set; } = null!;
    public ICollection<AdminInfo> AdminInfos { get; set; } = null!;

    //Note: Contains the ID provided by the TBX import and originally generated in the Star software.
    public string? ExternalSystemId { get; set; }
}
