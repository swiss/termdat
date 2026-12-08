namespace Bk.Termdat.Business.Resource.Models;

public class LanguageSummary
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int SortIndex { get; set; }
    public bool IsUiLanguage { get; set; }
    public required string IsoCode { get; set; }
}
