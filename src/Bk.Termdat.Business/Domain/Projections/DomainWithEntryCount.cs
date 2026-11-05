namespace Bk.Termdat.Business.Domain.Projections;

public class DomainWithEntryCount
{
    public Models.Domain Domain { get; set; } = null!;
    public int EntryCount { get; set; }
}
