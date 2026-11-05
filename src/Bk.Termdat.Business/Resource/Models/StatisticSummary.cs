using System;

namespace Bk.Termdat.Business.Resource.Models;

public class StatisticSummary
{
    public int? Id { get; set; }

    public string SearchText { get; set; } = null!;

    public int NumberOfSearches { get; set; }

    public string Languages { get; set; } = null!;

    public string SearchFields { get; set; } = null!;

    public DateTime DateLastSearch { get; set; }
}
