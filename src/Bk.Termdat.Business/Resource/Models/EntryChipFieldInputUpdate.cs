using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryChipFieldInputUpdate
{
    public IEnumerable<int> Ids { get; set; } = null!;
    public IEnumerable<AdminInfoSummary> Codes { get; set; } = null!;
    public MultiEditAction Action { get; set; }
}
