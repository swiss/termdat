namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoCreate : IAdminInfoModification
{
    public required string Code { get; set; }
    public string? Description { get; set; }
}
