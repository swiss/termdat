using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class AuthorizationOptions
{
    public const string SectionKey = "Authorization";

    [Required]
    public string Allow { get; set; } = null!;
    [Required]
    public string Writer { get; set; } = null!;
    [Required]
    public string SuperUser { get; set; } = null!;
    [Required]
    public string SuperReader { get; set; } = null!;
    [Required]
    public string Admin { get; set; } = null!;
}
