namespace Bk.Termdat.Business.Resource.Models.Export;

public class WatchlistExportEntryLanguageDetail
{
    public string TerminusKey { get; set; } = null!;
    public string Terminus { get; set; } = null!;
    public string TerminusSource { get; set; } = null!;
    public string NameKey { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string NameSource { get; set; } = null!;
    public string AbbreviationKey { get; init; } = null!;
    public string Abbreviation { get; init; } = null!;
    public string AbbreviationSource { get; init; } = null!;
    public string PhraseologyKey { get; set; } = null!;
    public string Phraseology { get; set; } = null!;
    public string PhraseologySource { get; set; } = null!;
    public string DefinitionKey { get; set; } = null!;
    public string Definition { get; set; } = null!;
    public string DefinitionSource { get; set; } = null!;
    public string NoteKey { get; set; } = null!;
    public string Note { get; set; } = null!;
    public string NoteSource { get; set; } = null!;
    public string ContextKey { get; set; } = null!;
    public string Context { get; set; } = null!;
    public string ContextSource { get; set; } = null!;
    public string CountryKey { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string MetadataKey { get; set; } = null!;
    public string Metadata { get; set; } = null!;
    public string ReferencesKey { get; set; } = null!;
    public string References { get; set; } = null!;
}
