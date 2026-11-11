namespace Bk.Termdat.Business.Resource.Models;

public class LanguageUpdate : ILanguageModification
{
    public int Id { get; set; }
    public required string IsoCode { get; set; }
    public bool IsUiLanguage { get; set; }
    public int SortIndex { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionDe { get; set; }
    public required string DescriptionFr { get; set; }
    public required string DescriptionIt { get; set; }
    public required string DescriptionRm { get; set; }
}
