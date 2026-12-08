namespace Bk.Termdat.Business.Domain.Models;

public class GlossaryTranslation : Entity, IEntityNameTranslation
{
    public string Name { get; set; } = null!;

    public int LanguageId { get; set; }

    public int GlossaryId { get; set; }

    public Language Language { get; set; } = null!;

    public Glossary Glossary { get; set; } = null!;

}
