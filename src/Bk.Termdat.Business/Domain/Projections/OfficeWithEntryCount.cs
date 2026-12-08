using Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Domain.Projections;

public class OfficeWithEntryCount
{
    public required Office Office { get; set; }
    public int EntryCount { get; set; }
}
