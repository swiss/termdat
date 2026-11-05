namespace Bk.Termdat.Business.Resource.Models;

public class CollectionCreate : ICollectionModification
{
    public string Code { get; set; } = null!;
    public int? ClassificationId { get; set; }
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
}
