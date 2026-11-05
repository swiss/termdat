namespace Bk.Termdat.Business.Resource.Models;

public class GlossaryCreate : IGlossaryModification
{
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
    public string DescriptionEn { get; set; } = null!;
    public string DescriptionDe { get; set; } = null!;
    public string DescriptionFr { get; set; } = null!;
    public string DescriptionIt { get; set; } = null!;
    public string DescriptionRm { get; set; } = null!;
}
