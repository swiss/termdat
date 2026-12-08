using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class LenochClassification : EntityChangeTracking, IMultiLingualEntity<LenochClassificationTranslation>
{
    public required string Code { get; set; }
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<LenochClassificationTranslation> Translations { get; set; } = null!;
    public ICollection<LenochClassificationSubjectDomainMapping> LenochClassificationSubjectDomainMappings { get; set; } = null!;
}
