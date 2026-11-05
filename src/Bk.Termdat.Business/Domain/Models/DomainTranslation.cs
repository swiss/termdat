namespace Bk.Termdat.Business.Domain.Models;

// Domain - Sachgebiet
public class DomainTranslation : Entity, IEntityNameTranslation
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Name { get; set; } = null!;
    public Domain Domain { get; set; } = null!;
    public int DomainId { get; set; }
}
