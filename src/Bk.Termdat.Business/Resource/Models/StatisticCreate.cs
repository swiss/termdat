using System;

namespace Bk.Termdat.Business.Resource.Models;

public class StatisticCreate : IStatisticModification
{
    public string SearchText { get; set; } = null!;
    public string Languages { get; set; } = null!;
    public string SearchFields { get; set; } = null!;
    public DateTime DateLastSearch { get; set; }
}
