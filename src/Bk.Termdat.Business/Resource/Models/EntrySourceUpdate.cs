using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntrySourceUpdate
{
    public required IEnumerable<int> Ids { get; set; }
    public required IEnumerable<int> LanguageIds { get; set; }
    public required IEnumerable<string> TargetFields { get; set; }
    public required string UpdateValue { get; set; }
    public MultiEditAction Action { get; set; }
}
