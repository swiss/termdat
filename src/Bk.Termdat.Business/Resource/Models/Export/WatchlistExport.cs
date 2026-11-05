using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExport
{
    public string TitlePrefix { get; set; } = null!;
    public string TitleSuffix { get; set; } = null!;
    public string Date { get; set; } = null!;
    public int EntryCount { get; set; }
    public IList<WatchlistExportEntry> Entries { get; set; } = [];
}
