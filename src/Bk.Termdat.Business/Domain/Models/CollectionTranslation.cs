namespace Bk.Termdat.Business.Domain.Models;

public class CollectionTranslation : Entity, IEntityNameTranslation
{
    public string Name { get; set; } = null!;

    public int LanguageId { get; set; }

    public int CollectionId { get; set; }

    public Language Language { get; set; } = null!;

    public Collection Collection { get; set; } = null!;
}
