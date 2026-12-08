namespace Bk.Termdat.Business.Domain.Models;

public class LanguageTranslation : Entity, IEntityNameTranslation
{
    public string Name { get; set; } = null!;

    public string IsoCode { get; set; } = null!;

    public int LanguageId { get; set; }

    public Language Language { get; set; } = null!;
}
