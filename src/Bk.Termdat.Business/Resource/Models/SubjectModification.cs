using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class SubjectModification : ILanguageDescription
{
    public int? Id { get; set; }
    public string DescriptionDe { get; set; } = null!;
    public string DescriptionFr { get; set; } = null!;
    public string DescriptionEn { get; set; } = null!;
    public string DescriptionRm { get; set; } = null!;
    public string DescriptionIt { get; set; } = null!;
    public IList<DomainModification> Domains { get; set; } = null!;
}
