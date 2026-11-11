using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class SearchApiOptions
{
    public const string SectionKey = "SearchApi";

    public const string HttpClientName = "search.api";

    [Required]
    public required string BaseUrl { get; set; }
    [Required]
    public required string UrnSearch { get; set; }
    [Required]
    public required string UrnRecommend { get; set; }
}
