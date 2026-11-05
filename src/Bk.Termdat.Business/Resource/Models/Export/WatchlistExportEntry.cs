using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExportEntry
{
    public string Value { get; set; } = null!;
    public int PositionIndex { get; set; }
    public int EntryId { get; set; }
    public string CreatedKey { get; set; } = null!;
    public string Created { get; set; } = null!;
    public string CreatedBy { get; set; } = null!;
    public string ModifiedKey { get; set; } = null!;
    public string Modified { get; set; } = null!;
    public string ModifiedBy { get; set; } = null!;
    public string Office { get; set; } = null!;
    public string Picture { get; set; } = null!;
    public string Collection { get; set; } = null!;
    public string RelatedCollectionsKey { get; set; } = null!;
    public string RelatedCollections { get; set; } = null!;
    public string GlossariesKey { get; set; } = null!;
    public string Glossaries { get; set; } = null!;
    public string AdminInfosKey { get; set; } = null!;
    public string AdminInfos { get; set; } = null!;
    public string ConceptPositionKey { get; set; } = null!;
    public string ConceptPosition { get; set; } = null!;
    public string CommentKey { get; set; } = null!;
    public string Comment { get; set; } = null!;
    public int StatusId { get; set; }
    public string Status { get; set; } = null!;
    public string Reliability { get; set; } = null!;
    public IList<WatchlistExportTermdatClassification> TermdatClassifications { get; set; } = null!;
    public IList<WatchlistExportEntryLanguageItem> LanguageItems { get; set; } = [];
}
