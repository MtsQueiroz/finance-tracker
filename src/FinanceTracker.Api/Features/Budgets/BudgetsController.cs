using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Features.Budgets;

[ApiController]
[Authorize]
[Route("api/budgets")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(404)]
[ProducesResponseType<ProblemDetails>(409)]
public sealed class BudgetsController(BudgetService budgets) : AuthenticatedController
{
    [HttpGet]
    public async Task<ActionResult<PageResult<BudgetResponse>>> List(
        [FromQuery] BudgetQuery query, CancellationToken cancellationToken) =>
        await budgets.ListAsync(UserId, query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BudgetResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await budgets.GetAsync(UserId, id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<BudgetResponse>(201)]
    public async Task<ActionResult<BudgetResponse>> Create(
        SaveBudgetRequest request, CancellationToken cancellationToken)
    {
        var budget = await budgets.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = budget.Id }, budget);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BudgetResponse>> Update(
        Guid id, SaveBudgetRequest request, CancellationToken cancellationToken) =>
        await budgets.UpdateAsync(UserId, id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await budgets.DeleteAsync(UserId, id, cancellationToken);
        return NoContent();
    }
}
