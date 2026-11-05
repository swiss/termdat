namespace Bk.Termdat.Business.Resource.Models;

public class ConceptSystemPositionUpdate : IConceptSystemPositionModification
{
    public int? Id { get; set; }
    public string Value { get; set; } = null!;
}
