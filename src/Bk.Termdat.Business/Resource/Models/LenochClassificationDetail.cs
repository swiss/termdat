namespace Bk.Termdat.Business.Resource.Models;

public class LenochClassificationDetail
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int EntryCount { get; set; }
    public string Subject { get; set; } = null!;
    public string Domain { get; set; } = null!;
}
