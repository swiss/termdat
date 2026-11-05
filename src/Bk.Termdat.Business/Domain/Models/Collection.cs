using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

#pragma warning disable CA1711 // Collection is a domain entity name.
public class Collection : EntityChangeTracking, IMultiLingualEntity<CollectionTranslation>
{
#pragma warning restore CA1711
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
    public string? Documentation { get; set; }
    public bool IsObsolete { get; set; }
    public bool Active { get; set; }
    public bool ActiveApi { get; set; }
    public bool Deleted { get; set; }
    public bool ExportLindas { get; set; }

    public int? ClassificationId { get; set; }

    public ConceptSystem ConceptSystem { get; set; } = null!;
    public Classification? Classification { get; set; }
    public ICollection<CollectionTranslation> Translations { get; set; } = null!;
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<Entry> RelatedEntries { get; set; } = null!;
    public ICollection<UserAccount> UserAccounts { get; set; } = null!;
}
