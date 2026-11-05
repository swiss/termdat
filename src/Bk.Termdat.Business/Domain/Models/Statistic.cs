using System;

namespace Bk.Termdat.Business.Domain.Models;

// Statistiken
public class Statistic : EntityChangeTracking
{
    public string SearchText { get; set; } = null!;

    public int NumberOfSearches { get; set; }

    public string Languages { get; set; } = null!;

    public string SearchFields { get; set; } = null!;

    public DateTime DateLastSearch { get; set; }
}
