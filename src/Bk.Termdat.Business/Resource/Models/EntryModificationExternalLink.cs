namespace Bk.Termdat.Business.Resource.Models;

public class EntryModificationExternalLink
{
    public int Id { get; set; }
    public string Url { get; set; } = null!;
    public ExternalLinkType Type { get; set; }
}
