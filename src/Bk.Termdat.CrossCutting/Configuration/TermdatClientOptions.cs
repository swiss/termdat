using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class TermdatClientOptions
{
    public const string SectionKey = "TermdatClient";

    [Required]
    public required string BaseUrl { get; set; }
    [Required]
    public required string EntryDetailPath { get; set; }
    [Required]
    public required string EntryIdSearchQueryParameter { get; set; }
}
