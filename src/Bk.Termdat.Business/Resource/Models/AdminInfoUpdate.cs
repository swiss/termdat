namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoUpdate : IAdminInfoModification
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Description { get; set; }
}
