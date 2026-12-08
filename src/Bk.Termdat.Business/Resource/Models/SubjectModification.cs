using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class SubjectModification : ILanguageDescription
{
    public int? Id { get; set; }
    public required string DescriptionDe { get; set; }
    public required string DescriptionFr { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionRm { get; set; }
    public required string DescriptionIt { get; set; }
    public required IList<DomainModification> Domains { get; set; }
}
