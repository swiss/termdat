using System;

namespace Bk.Termdat.Business.Resource.Models;

public class StatisticSummary
{
    public int? Id { get; set; }

    public required string SearchText { get; set; }

    public int NumberOfSearches { get; set; }

    public required string Languages { get; set; }

    public required string SearchFields { get; set; }

    public DateTime DateLastSearch { get; set; }
}
