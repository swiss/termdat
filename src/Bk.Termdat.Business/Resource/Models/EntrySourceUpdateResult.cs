using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntrySourceUpdateResult
{
    public bool DataWasChanged { get; set; }
    public required IEnumerable<int> NotFullyUpdatedEntryIds { get; set; }
    public required IList<EntryMultipleUpdateInfo> LockInfos { get; set; }
}
