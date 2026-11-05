using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryCommentUpdate
{
    public IEnumerable<int> Ids { get; set; } = null!;
    public string Comment { get; set; } = null!;
    public MultiEditAction Action { get; set; }
}
