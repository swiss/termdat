namespace Bk.Termdat.Business.Domain.Models;

// Subject - Fachgebiet
public class SubjectTranslation : Entity, IEntityNameTranslation
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Name { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public int SubjectId { get; set; }
}
