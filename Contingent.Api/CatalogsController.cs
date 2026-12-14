using Contingent.Domain;
using Contingent.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Contingent.Api;

[ApiController]
[Route("api/catalogs")]
public sealed class CatalogsController(RegistryCatalog catalogs) : ControllerBase
{
    [HttpGet]
    public Task<CatalogSnapshot> List(CancellationToken ct) => catalogs.ListAsync(ct);

    [HttpPost("options")]
    public async Task<IActionResult> AddOption(CatalogOptionInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(List), await catalogs.AddOptionAsync(input, ct));

    [HttpPost("groups")]
    public async Task<IActionResult> AddGroup(GroupInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(List), await catalogs.AddGroupAsync(input, ct));

    [HttpPost("programs")]
    public async Task<IActionResult> AddProgram(ProgramInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(List), await catalogs.AddProgramAsync(input, ct));
}
