using Contingent.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Contingent.Api;

[ApiController]
[Route("api/students")]
public sealed class StudentsController(IStudentRepository repository) : ControllerBase
{
    [HttpGet]
    public Task<RegistryPage> List([FromQuery] RegistryFilter filter, CancellationToken ct) =>
        repository.ListAsync(filter, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentCard>> Find(Guid id, CancellationToken ct)
    {
        var card = await repository.FindAsync(id, ct);
        return card is null ? NotFound() : Ok(card);
    }

    [HttpPost]
    public async Task<ActionResult<StudentCard>> Create(StudentInput input, CancellationToken ct)
    {
        foreach (var error in input.ValidateEnrollmentOrder())
            ModelState.AddModelError(error.MemberNames.Single(), error.ErrorMessage!);
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var card = await repository.AddAsync(input, ct);
        return CreatedAtAction(nameof(Find), new { card.Id }, card);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<StudentCard>> Update(Guid id, StudentInput input, CancellationToken ct)
    {
        var card = await repository.UpdateAsync(id, input, ct);
        return card is null ? NotFound() : Ok(card);
    }

    [HttpPost("{id:guid}/movements")]
    public async Task<ActionResult<StudentCard>> Move(Guid id, MovementInput input, CancellationToken ct)
    {
        var card = await repository.MoveAsync(id, input, ct);
        return card is null ? NotFound() : Ok(card);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await repository.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
