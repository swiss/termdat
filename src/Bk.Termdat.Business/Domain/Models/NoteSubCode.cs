using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class NoteSubCode : EntityChangeTracking, IMultiLingualEntity<NoteSubCodeTranslation>
{
    public string Code { get; set; } = null!;
    public ICollection<NoteSubCodeTranslation> Translations { get; set; } = null!;
    public ICollection<Entry> Entries { get; set; } = null!;
    public ICollection<UserAccount> UserAccounts { get; set; } = null!;
}
