using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class TermdatClientOptions
{
    public const string SectionKey = "TermdatClient";

    [Required]
    public string BaseUrl { get; set; } = null!;
    [Required]
    public string EntryDetailPath { get; set; } = null!;
    [Required]
    public string EntryIdSearchQueryParameter { get; set; } = null!;
}
