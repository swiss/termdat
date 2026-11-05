namespace Bk.Termdat.Business.Resource.Models;

public class EntryLanguageSummary
{
    public int LanguageId { get; set; }
    public int Sequence { get; set; }
    public string Terminus { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Phraseology { get; set; } = null!;
    public string Abbreviation { get; set; } = null!;
    public bool IsObsolete { get; set; }
    public bool IsRare { get; set; }
    public bool ShouldAvoid { get; set; }
}
