using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Bk.Termdat.Business.Resource.Models;

public class FileImportRequest
{
    [Required]
    public IFormFile File { get; init; } = null!;

    [Required]
    public int EntryOffice { get; set; }

    [Required]
    public int EntryCollection { get; set; }

    [Required]
    public IList<int> SubjectIds { get; set; } = null!;

    public IList<int> DomainIds { get; set; } = null!;

    public IList<int> GlossaryIds { get; set; } = null!;

    [Required]
    public Status Status { get; set; }

    [Required]
    public Reliability Reliability { get; set; }

    public string Comment { get; set; } = null!;

    public IList<AdminInfoSummary> AdminInfos { get; set; } = new List<AdminInfoSummary>();
}
