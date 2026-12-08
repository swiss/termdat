using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExport
{
    public required string TitlePrefix { get; set; }
    public required string TitleSuffix { get; set; }
    public required string Date { get; set; }
    public int EntryCount { get; set; }
    public IList<WatchlistExportEntry> Entries { get; set; } = [];
}
