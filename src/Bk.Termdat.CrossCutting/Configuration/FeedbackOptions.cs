using System.ComponentModel.DataAnnotations;

namespace Bk.Termdat.CrossCutting.Configuration;

public class FeedbackOptions
{
    public const string SectionKey = "Feedback";

    [Required]
    public required string Email { get; set; }
}
