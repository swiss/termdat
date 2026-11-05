namespace Bk.Termdat.Business.Resource.Models;

public class EntryReferenceSummary
{
    public ReferenceType Type { get; set; }
    public string Text { get; set; } = null!;
    public int EntryId { get; set; }
}
