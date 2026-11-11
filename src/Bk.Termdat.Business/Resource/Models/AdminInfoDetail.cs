using System;

namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoDetail : AdminInfoSummary
{
    public DateTime Created { get; set; }
    public required string CreatedBy { get; set; }
    public DateTime Modified { get; set; }
    public required string ModifiedBy { get; set; }
    public int EntryCount { get; set; }
}
