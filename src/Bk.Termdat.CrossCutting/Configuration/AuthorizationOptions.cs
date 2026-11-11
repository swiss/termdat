using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class AuthorizationOptions
{
    public const string SectionKey = "Authorization";

    [Required]
    public required string Allow { get; set; }
    [Required]
    public required string Writer { get; set; }
    [Required]
    public required string SuperUser { get; set; }
    [Required]
    public required string SuperReader { get; set; }
    [Required]
    public required string Admin { get; set; }
}
