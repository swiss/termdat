using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryCommentUpdate
{
    public required IEnumerable<int> Ids { get; set; }
    public required string Comment { get; set; }
    public MultiEditAction Action { get; set; }
}
