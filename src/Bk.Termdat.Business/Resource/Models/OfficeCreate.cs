namespace Bk.Termdat.Business.Resource.Models;

public class OfficeCreate : IOfficeModification
{
    public required string Code { get; set; }
    public required string DescriptionDe { get; set; }
    public required string DescriptionFr { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionRm { get; set; }
    public required string DescriptionIt { get; set; }
}
