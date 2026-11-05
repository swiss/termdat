using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryChipFieldUpdate
{
    public IEnumerable<int> Ids { get; set; } = null!;
    public IEnumerable<string> Codes { get; set; } = null!;
    public MultiEditAction Action { get; set; }
}
