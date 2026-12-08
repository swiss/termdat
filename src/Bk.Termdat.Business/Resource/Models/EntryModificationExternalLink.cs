namespace Bk.Termdat.Business.Resource.Models;

public class EntryModificationExternalLink
{
    public int Id { get; set; }
    public required string Url { get; set; }
    public ExternalLinkType Type { get; set; }
}
