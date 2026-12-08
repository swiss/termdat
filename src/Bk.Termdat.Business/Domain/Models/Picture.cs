using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class Picture
{
    public string FileExtension { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    public string EntityTag { get; set; } = null!;

    public int EntryId { get; set; }

    public PictureFile File { get; set; } = null!;

    public Entry Entry { get; set; } = null!;

    public ICollection<PictureTranslation> Translations { get; set; } = null!;
}
