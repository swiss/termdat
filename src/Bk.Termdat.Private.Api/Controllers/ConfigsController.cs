using System;
using System.Threading.Tasks;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.CrossCutting;
using Bk.Termdat.CrossCutting.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Bk.Termdat.Private.Api.Controllers;

[ApiController]
[Route("api/configs")]
public class ConfigsController : ControllerBase
{
    [HttpGet("frontend")]
    [AllowAnonymous]
    public Task<ActionResult> GetFrontendOptions([FromServices] IOptions<FrontendOptions> frontendOptions)
    {
        ArgumentNullException.ThrowIfNull(frontendOptions);

        return Task.FromResult<ActionResult>(Ok(frontendOptions.Value));
    }

    [HttpGet("froala")]
    [Authorize(Policy = AuthorizationPolicies.RequireAdminPolicy)]
    public ActionResult<FroalaConfig> GetFroalaConfig([FromServices] IOptions<FroalaOptions> froalaOptions)
    {
        ArgumentNullException.ThrowIfNull(froalaOptions);

        return Ok(new FroalaConfig { Key = froalaOptions.Value.FroalaKey });
    }
}
