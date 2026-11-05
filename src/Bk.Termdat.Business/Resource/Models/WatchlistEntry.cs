namespace Bk.Termdat.Business.Resource.Models;

public class WatchlistEntry
{
    public int EntryId { get; set; }
    public int? Identification { get; set; }
    public ConceptSystemPositionSummary ConceptSystemPosition { get; set; } = null!;
    public string Value { get; set; } = null!;
    public Status Status { get; set; }
    public bool Deleted { get; set; }
    public bool Locked { get; set; }
    public CollectionSummary Collection { get; set; } = null!;
    public bool IsMainOffice { get; set; }
    public string Glossaries { get; set; } = null!;
    public string AdminInfos { get; set; } = null!;
}
