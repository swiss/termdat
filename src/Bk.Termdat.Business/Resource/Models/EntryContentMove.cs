using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class EntryContentMove
{
    public required IEnumerable<int> Ids { get; set; }
    public required IEnumerable<int> LanguageIds { get; set; }
    public required string SourceField { get; set; }
    public required string DestinationField { get; set; }
    public bool ForAllSynonyms { get; set; }
}

