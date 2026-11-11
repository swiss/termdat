namespace Bk.Termdat.Business.Resource.Models;

public class LenochClassificationDetail
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public string? Name { get; set; }
    public int EntryCount { get; set; }
    public string? Subject { get; set; }
    public string? Domain { get; set; }
}
