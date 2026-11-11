namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExportEntryLanguageDetail
{
    public required string TerminusKey { get; set; }
    public string? Terminus { get; set; }
    public string? TerminusSource { get; set; }
    public required string NameKey { get; set; }
    public string? Name { get; set; }
    public string? NameSource { get; set; }
    public required string AbbreviationKey { get; init; }
    public string? Abbreviation { get; init; }
    public string? AbbreviationSource { get; init; }
    public required string PhraseologyKey { get; set; }
    public string? Phraseology { get; set; }
    public string? PhraseologySource { get; set; }
    public required string DefinitionKey { get; set; }
    public string? Definition { get; set; }
    public string? DefinitionSource { get; set; }
    public required string NoteKey { get; set; }
    public string? Note { get; set; }
    public string? NoteSource { get; set; }
    public required string ContextKey { get; set; }
    public string? Context { get; set; }
    public string? ContextSource { get; set; }
    public required string CountryKey { get; set; }
    public string? Country { get; set; }
    public required string MetadataKey { get; set; }
    public string? Metadata { get; set; }
    public required string ReferencesKey { get; set; }
    public required string References { get; set; }
}
