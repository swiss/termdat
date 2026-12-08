using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExportEntry
{
    public string? Value { get; set; }
    public int PositionIndex { get; set; }
    public int EntryId { get; set; }
    public required string CreatedKey { get; set; }
    public required string Created { get; set; }
    public required string CreatedBy { get; set; }
    public required string ModifiedKey { get; set; }
    public required string Modified { get; set; }
    public required string ModifiedBy { get; set; }
    public required string Office { get; set; }
    public required string Picture { get; set; }
    public required string Collection { get; set; }
    public required string RelatedCollectionsKey { get; set; }
    public required string RelatedCollections { get; set; }
    public required string GlossariesKey { get; set; }
    public required string Glossaries { get; set; }
    public required string AdminInfosKey { get; set; }
    public required string AdminInfos { get; set; }
    public required string ConceptPositionKey { get; set; }
    public string? ConceptPosition { get; set; }
    public required string CommentKey { get; set; }
    public string? Comment { get; set; }
    public int StatusId { get; set; }
    public required string Status { get; set; }
    public required string Reliability { get; set; }
    public required IList<WatchlistExportTermdatClassification> TermdatClassifications { get; set; }
    public IList<WatchlistExportEntryLanguageItem> LanguageItems { get; set; } = [];
}
