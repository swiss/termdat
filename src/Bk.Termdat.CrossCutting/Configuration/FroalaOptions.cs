using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

// Separate from FrontendOptions, which is served to anonymous users; the license key is only served to admins.
public class FroalaOptions
{
    public const string SectionKey = FrontendOptions.SectionKey;

    [Required]
    public required string FroalaKey { get; init; }
}
