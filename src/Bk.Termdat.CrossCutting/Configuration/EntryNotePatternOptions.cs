using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class EntryNotePatternOptions
{
    public const string SectionKey = "EntryNotePattern";
    [Required]
    public required string StartingPattern { get; set; }
    [Required]
    public required string ObsoletePattern { get; set; }
    [Required]
    public required string RarePattern { get; set; }
    [Required]
    public required string ShouldAvoidPattern { get; set; }
}
