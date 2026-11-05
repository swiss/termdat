namespace Bk.Termdat.Business.Resource.Models;

public class LanguageUpdate : ILanguageModification
{
    public int Id { get; set; }
    public string IsoCode { get; set; } = null!;
    public bool IsUiLanguage { get; set; }
    public int SortIndex { get; set; }
    public string DescriptionEn { get; set; } = null!;
    public string DescriptionDe { get; set; } = null!;
    public string DescriptionFr { get; set; } = null!;
    public string DescriptionIt { get; set; } = null!;
    public string DescriptionRm { get; set; } = null!;
}
