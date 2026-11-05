namespace Bk.Termdat.Business.Resource.Models;

public class AdminInfoCreate : IAdminInfoModification
{
    public string Code { get; set; } = null!;
    public string Description { get; set; } = null!;
}
