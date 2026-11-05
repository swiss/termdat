namespace Bk.Termdat.Business.Resource.Models;

public class OfficeUpdate : IOfficeModification
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string DescriptionEn { get; set; } = null!;
    public string DescriptionDe { get; set; } = null!;
    public string DescriptionFr { get; set; } = null!;
    public string DescriptionIt { get; set; } = null!;
    public string DescriptionRm { get; set; } = null!;
}
