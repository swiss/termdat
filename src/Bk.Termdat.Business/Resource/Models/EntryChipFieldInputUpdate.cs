using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryChipFieldInputUpdate
{
    public required IEnumerable<int> Ids { get; set; }
    public required IEnumerable<AdminInfoSummary> Codes { get; set; }
    public MultiEditAction Action { get; set; }
}
