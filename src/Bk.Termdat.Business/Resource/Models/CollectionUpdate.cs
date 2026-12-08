using System;

namespace Bk.Termdat.Business.Resource.Models;

public class CollectionUpdate : ICollectionModification
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public int? ClassificationId { get; set; }
    public ConceptSystemSummary? ConceptSystem { get; set; }
    public bool IsObsolete { get; set; }
    public string? Description { get; set; }
    public string? Documentation { get; set; }
    public bool Active { get; set; }
    public bool ActiveApi { get; set; }
    public bool ExportLindas { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionDe { get; set; }
    public required string DescriptionFr { get; set; }
    public required string DescriptionIt { get; set; }
    public required string DescriptionRm { get; set; }
    public DateTime Created { get; set; }
    public required string CreatedBy { get; set; }
    public DateTime Modified { get; set; }
    public required string ModifiedBy { get; set; }
}
