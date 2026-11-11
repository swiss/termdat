namespace Bk.Termdat.Business.Domain.Models;

public class EntryTemplate : EntityChangeTracking
{
    public required string Name { get; set; }
    public required string Template { get; set; }
    public int UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;
}
