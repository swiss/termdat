using System;

namespace Bk.Termdat.Business.Resource.Models;

public class GlossaryUpdate : IGlossaryModification
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public string? Description { get; set; }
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
