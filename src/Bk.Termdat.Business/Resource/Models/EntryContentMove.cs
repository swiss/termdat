using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryContentMove
{
    public IEnumerable<int> Ids { get; set; } = null!;
    public IEnumerable<int> LanguageIds { get; set; } = null!;
    public string SourceField { get; set; } = null!;
    public string DestinationField { get; set; } = null!;
    public bool ForAllSynonyms { get; set; }
}

