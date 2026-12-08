namespace Bk.Termdat.Business.Resource.Models;

public class EntryReferenceSummary
{
    public ReferenceType Type { get; set; }
    public required string Text { get; set; }
    public int EntryId { get; set; }
}
