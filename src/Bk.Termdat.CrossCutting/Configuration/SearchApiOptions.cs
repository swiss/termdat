using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class SearchApiOptions
{
    public const string SectionKey = "SearchApi";

    public const string HttpClientName = "search.api";

    [Required]
    public string BaseUrl { get; set; } = null!;
    [Required]
    public string UrnSearch { get; set; } = null!;
    [Required]
    public string UrnRecommend { get; set; } = null!;
}
