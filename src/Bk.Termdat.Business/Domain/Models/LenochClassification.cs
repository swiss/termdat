using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class LenochClassification : EntityChangeTracking, IMultiLingualEntity<LenochClassificationTranslation>
{
    public string Code { get; set; } = null!;
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<LenochClassificationTranslation> Translations { get; set; } = null!;
    public ICollection<LenochClassificationSubjectDomainMapping> LenochClassificationSubjectDomainMappings { get; set; } = null!;
}
