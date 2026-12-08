using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class ConceptSystem : EntityChangeTracking
{
    public required string Title { get; set; }

    public int CollectionId { get; set; }
    public Collection Collection { get; set; } = null!;
    public ICollection<ConceptSystemPosition> ConceptSystemPositions { get; set; } = null!;
}
