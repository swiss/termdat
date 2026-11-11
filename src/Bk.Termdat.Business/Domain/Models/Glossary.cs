using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class Glossary : EntityChangeTracking, IMultiLingualEntity<GlossaryTranslation>
{
    public required string Code { get; set; }
    public string? Description { get; set; }
    public ICollection<GlossaryTranslation> Translations { get; set; } = null!;
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<UserAccount> UserAccounts { get; set; } = null!;
}
