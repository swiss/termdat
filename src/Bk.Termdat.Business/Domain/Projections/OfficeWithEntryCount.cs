using Bk.Termdat.Business.Domain.Models;

namespace Bk.Termdat.Business.Domain.Projections;

public class OfficeWithEntryCount
{
    public Office Office { get; set; } = null!;
    public int EntryCount { get; set; }
}
