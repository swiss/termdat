using System;

namespace Bk.Termdat.Business.Resource.Models;

public class CollectionUpdate : ICollectionModification
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public int? ClassificationId { get; set; }
    public ConceptSystemSummary? ConceptSystem { get; set; }
    public bool IsObsolete { get; set; }
    public string? Description { get; set; }
    public string? Documentation { get; set; }
    public bool Active { get; set; }
    public bool ActiveApi { get; set; }
    public bool ExportLindas { get; set; }
    public string DescriptionEn { get; set; } = null!;
    public string DescriptionDe { get; set; } = null!;
    public string DescriptionFr { get; set; } = null!;
    public string DescriptionIt { get; set; } = null!;
    public string DescriptionRm { get; set; } = null!;
    public DateTime Created { get; set; }
    public string CreatedBy { get; set; } = null!;
    public DateTime Modified { get; set; }
    public string ModifiedBy { get; set; } = null!;
}
