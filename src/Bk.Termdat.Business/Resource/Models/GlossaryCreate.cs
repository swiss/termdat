namespace Bk.Termdat.Business.Resource.Models;

public class GlossaryCreate : IGlossaryModification
{
    public required string Code { get; set; }
    public string? Description { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionDe { get; set; }
    public required string DescriptionFr { get; set; }
    public required string DescriptionIt { get; set; }
    public required string DescriptionRm { get; set; }
}
