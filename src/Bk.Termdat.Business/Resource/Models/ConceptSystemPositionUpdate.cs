namespace Bk.Termdat.Business.Resource.Models;

public class ConceptSystemPositionUpdate : IConceptSystemPositionModification
{
    public int? Id { get; set; }
    public required string Value { get; set; }
}
