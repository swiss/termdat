using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

// Subject - Fachgebiet
public class Subject : EntityChangeTracking, IMultiLingualEntity<SubjectTranslation>
{
    public ICollection<SubjectTranslation> Translations { get; set; } = null!;
    public ICollection<Domain> Domains { get; set; } = null!;
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<LenochClassificationSubjectDomainMapping> LenochClassificationSubjectDomainMappings { get; set; } = null!;
}
