using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryContentMoveResult
{
    public required IEnumerable<int> NonAffectedEntryIds { get; set; }
    public bool DataWasChanged { get; set; }
    public required IList<EntryMultipleUpdateInfo> LockInfos { get; set; }
}
