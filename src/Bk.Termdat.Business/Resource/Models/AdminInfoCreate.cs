namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoCreate : IAdminInfoModification
{
    public required string Code { get; set; }
    public required string Description { get; set; }
}
