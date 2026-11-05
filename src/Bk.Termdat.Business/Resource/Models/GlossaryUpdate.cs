using System;

namespace Bk.Termdat.Business.Resource.Models;

public class GlossaryUpdate : IGlossaryModification
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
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
