using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class PublicApiOptions
{
    public const string SectionKey = "PublicApi";

    [Required]
    public int[] DefaultOfficeIds { get; set; } = null!;
    [Required]
    public string DefaultVariaClassification { get; set; } = null!;
    [Required]
    public int MaximumEntryIds { get; set; }
}
