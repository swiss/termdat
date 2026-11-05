using System;

namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoDetail : AdminInfoSummary
{
    public DateTime Created { get; set; }
    public string CreatedBy { get; set; } = null!;
    public DateTime Modified { get; set; }
    public string ModifiedBy { get; set; } = null!;
    public int EntryCount { get; set; }
}
