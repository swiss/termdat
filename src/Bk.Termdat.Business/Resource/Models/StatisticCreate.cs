using System;

namespace Bk.Termdat.Business.Resource.Models;

public class StatisticCreate : IStatisticModification
{
    public required string SearchText { get; set; }
    public required string Languages { get; set; }
    public required string SearchFields { get; set; }
    public DateTime DateLastSearch { get; set; }
}
