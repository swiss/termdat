using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntrySourceUpdate
{
    public IEnumerable<int> Ids { get; set; } = null!;
    public IEnumerable<int> LanguageIds { get; set; } = null!;
    public IEnumerable<string> TargetFields { get; set; } = null!;
    public string UpdateValue { get; set; } = null!;
    public MultiEditAction Action { get; set; }
}
