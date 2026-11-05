namespace Bk.Termdat.Business.Domain.Models;

public class LenochClassificationSubjectDomainMapping
{
    public int Id { get; set; }
    public int LenochClassificationId { get; set; }
    public int SubjectId { get; set; }
    public int? DomainId { get; set; }

    public LenochClassification LenochClassification { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Domain? Domain { get; set; }
}
