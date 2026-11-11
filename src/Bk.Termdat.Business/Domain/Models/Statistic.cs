using System;

namespace Bk.Termdat.Business.Domain.Models;

// Statistiken
public class Statistic : EntityChangeTracking
{
    public required string SearchText { get; set; }

    public int NumberOfSearches { get; set; }

    public required string Languages { get; set; }

    public required string SearchFields { get; set; }

    public DateTime DateLastSearch { get; set; }
}
