using System.Collections.Generic;

namespace Bk.Termdat.Business.Resource.Models;

public class ConceptSystemCreate : IConceptSystemModification<ConceptSystemPositionCreate>
{
    public string Title { get; set; } = null!;
    public int CollectionId { get; set; }
    public IList<ConceptSystemPositionCreate> Positions { get; set; } = null!;
}
