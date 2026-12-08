namespace Bk.Termdat.Business.Resource.Models;

public class NewsItemDetail : NewsItemSummary
{
    public required string TitleDe { get; set; }
    public required string TitleFr { get; set; }
    public required string TitleIt { get; set; }
    public required string TitleRm { get; set; }
    public required string TitleEn { get; set; }
    public required string TextDe { get; set; }
    public required string TextFr { get; set; }
    public required string TextIt { get; set; }
    public required string TextRm { get; set; }
    public required string TextEn { get; set; }
}
