namespace Bk.Termdat.Business.Resource.Models;

public class DomainCreate
{
    public int SubjectId { get; set; }
    public required string NameEn { get; set; }
    public required string NameDe { get; set; }
    public required string NameFr { get; set; }
    public required string NameIt { get; set; }
    public required string NameRm { get; set; }
}
