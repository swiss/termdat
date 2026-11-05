using System;
using System.Collections.Generic;

namespace Bk.Termdat.Business.Domain.Models;

public class UserAccount : EntityChangeTracking
{
    public string Email { get; set; } = null!;

    public string? LastName { get; set; }

    public string? FirstName { get; set; }

    public string? Role { get; set; }

    public DateTime? LastAction { get; set; }

    public DateTime? LastLogin { get; set; }

    public string? Information { get; set; }

    public ICollection<Glossary> AuthorizedGlossaries { get; set; } = null!;

    public ICollection<Collection> AuthorizedCollections { get; set; } = null!;
}
