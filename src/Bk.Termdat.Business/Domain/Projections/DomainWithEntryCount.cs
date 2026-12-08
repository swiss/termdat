namespace Bk.Termdat.Business.Domain.Projections;

public class DomainWithEntryCount
{
    public required Models.Domain Domain { get; set; }
    public int EntryCount { get; set; }
}
