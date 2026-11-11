using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryChipFieldUpdate
{
    public required IEnumerable<int> Ids { get; set; }
    public required IEnumerable<string> Codes { get; set; }
    public MultiEditAction Action { get; set; }
}
