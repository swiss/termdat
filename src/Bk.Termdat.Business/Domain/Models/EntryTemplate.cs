namespace Bk.Termdat.Business.Domain.Models;

public class EntryTemplate : EntityChangeTracking
{
    public string Name { get; set; } = null!;
    public string Template { get; set; } = null!;
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;
}
