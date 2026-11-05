namespace Bk.Termdat.Business.Resource.Models;

public class ExternalLinkDetail
{
    public int Id { get; set; }
    public ExternalLinkType Type { get; set; }
    public string Url { get; set; } = null!;
}
